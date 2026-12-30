using Application.DTOs;
using Domain.Content;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.Mappers;

/// <summary>Si un material sirve para redactar el caso. <see cref="Missing"/> dice qué falta, o es <c>null</c> si está listo.</summary>
public sealed record ExperienceMaterialState(string? Missing)
{
    /// <summary><c>null</c> si el material está vacío.</summary>
    public static ExperienceMaterialState? Of(ExperienceMaterialDto? dto)
    {
        try
        {
            return ExperienceMapper.ToEntity(dto) is { } material ? new(material.UnusableReason) : null;
        }
        catch (DomainValidationException ex)
        {
            return new(ex.Message);
        }
    }
}

/// <summary>Convierte el material de experiencia entre el dominio y su DTO.</summary>
public static class ExperienceMapper
{
    /// <summary>Etiquetas del caso, en el orden en que se cuenta.</summary>
    private static readonly (string Label, Func<ExperienceMaterial, string> Read)[] Sections =
    [
        ("Situación", e => e.Situation), ("Problema", e => e.Problem), ("Diagnóstico", e => e.Diagnosis),
        ("Solución", e => e.Solution), ("Resultado", e => e.Outcome), ("Lección", e => e.Lesson)
    ];

    public static ExperienceMaterialDto? ToDto(ExperienceMaterial? material) => material is null ? null : new()
    {
        Situation = material.Situation,
        Problem = material.Problem,
        Diagnosis = material.Diagnosis,
        Solution = material.Solution,
        Outcome = material.Outcome,
        Lesson = material.Lesson,
        Origin = material.Origin.ToString().ToLowerInvariant(),
        Attribution = material.Attribution,
        PermissionConfirmed = material.PermissionConfirmed,
        CaseDate = material.CaseDate
    };

    /// <summary>El material del DTO, o <c>null</c> si está vacío. Si dice lo mismo que <paramref name="stored"/>, se conserva ese.</summary>
    public static ExperienceMaterial? ToEntity(ExperienceMaterialDto? dto, ExperienceMaterial? stored = null, DateTime? now = null)
    {
        if (dto is null) return null;
        if (!Enum.TryParse<ExperienceOrigin>(dto.Origin?.Trim(), ignoreCase: true, out var origin) || !Enum.IsDefined(origin))
        {
            throw new DomainValidationException(
                $"El origen de la experiencia no es válido. Usa uno de: {string.Join(", ", Enum.GetNames<ExperienceOrigin>()).ToLowerInvariant()}.",
                nameof(Article.Experience));
        }

        var material = ExperienceMaterial.Create(
            dto.Situation, dto.Problem, dto.Diagnosis, dto.Solution, dto.Outcome, dto.Lesson,
            origin, dto.Attribution, dto.PermissionConfirmed, dto.CaseDate, now ?? DateTime.UtcNow);
        return material is not null && material.HasSameContent(stored) ? stored : material;
    }

    /// <summary>El material, solo si la IA puede redactar con él.</summary>
    public static ExperienceMaterial? Usable(ExperienceMaterialDto? dto) =>
        ExperienceMaterialState.Of(dto) is { Missing: null } ? ToEntity(dto) : null;

    /// <summary>El caso como texto, un apartado por línea. No incluye la atribución ni el permiso.</summary>
    public static string Story(ExperienceMaterial material) =>
        string.Join("\n", Sections
            .Select(s => (s.Label, Text: s.Read(material)))
            .Where(s => s.Text.Length > 0)
            .Select(s => $"{s.Label}: {s.Text}"));

    /// <summary>Todo el material como texto, para compararlo en el historial.</summary>
    public static string Describe(ExperienceMaterial? material) => material is null ? string.Empty : string.Join("\n",
        new[]
        {
            Story(material),
            $"Origen: {material.Origin.ToString().ToLowerInvariant()}",
            material.Attribution.Length == 0 ? null : $"Atribución: {material.Attribution}",
            $"Permiso confirmado: {(material.PermissionConfirmed ? "sí" : "no")}",
            material.CaseDate is { } date ? $"Fecha del caso: {date:dd/MM/yyyy}" : null
        }.Where(line => !string.IsNullOrEmpty(line)));
}
