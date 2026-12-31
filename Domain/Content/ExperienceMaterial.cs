using Domain.Entities;
using Domain.Exceptions;

namespace Domain.Content;

/// <summary>De dónde sale el caso.</summary>
public enum ExperienceOrigin
{
    Propia,
    Lector,
    Instalador,
    Documento,
    Calculadora
}

/// <summary>
/// Caso real que aporta una persona para que la IA lo redacte. Es privado: no sale en la web, ni en la búsqueda, ni en los
/// datos estructurados. Lo único que se puede citar en el texto es <see cref="Attribution"/>.
/// </summary>
public sealed record ExperienceMaterial
{
    public string Situation { get; private init; } = string.Empty;
    public string Problem { get; private init; } = string.Empty;
    public string Diagnosis { get; private init; } = string.Empty;
    public string Solution { get; private init; } = string.Empty;
    public string Outcome { get; private init; } = string.Empty;
    public string Lesson { get; private init; } = string.Empty;
    public ExperienceOrigin Origin { get; private init; }

    /// <summary>Cómo se nombra a quien aporta el caso, tal como se puede publicar («Marta, lectora de Getafe»).</summary>
    public string Attribution { get; private init; } = string.Empty;

    /// <summary>Quien aporta el caso ha dado permiso para publicarlo.</summary>
    public bool PermissionConfirmed { get; private init; }

    public DateOnly? CaseDate { get; private init; }

    /// <summary>Última vez que cambió el material, no el artículo.</summary>
    public DateTime UpdatedAt { get; private init; }

    private ExperienceMaterial()
    {
    }

    /// <summary>Crea el material o devuelve <c>null</c> si no tiene ningún texto.</summary>
    public static ExperienceMaterial? Create(
        string? situation, string? problem, string? diagnosis, string? solution, string? outcome, string? lesson,
        ExperienceOrigin origin, string? attribution, bool permissionConfirmed, DateOnly? caseDate, DateTime now)
    {
        var material = new ExperienceMaterial
        {
            Situation = Text(situation, "La situación"),
            Problem = Text(problem, "El problema"),
            Diagnosis = Text(diagnosis, "El diagnóstico"),
            Solution = Text(solution, "La solución"),
            Outcome = Text(outcome, "El resultado"),
            Lesson = Text(lesson, "La lección"),
            Origin = origin,
            // En una sola línea: es un nombre, no un texto.
            Attribution = Text(
                string.Join(' ', (attribution ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)),
                "La atribución", ContentLimits.ExperienceAttributionMax),
            PermissionConfirmed = permissionConfirmed,
            CaseDate = caseDate,
            UpdatedAt = now
        };

        return string.Concat(
            material.Situation, material.Problem, material.Diagnosis, material.Solution, material.Outcome, material.Lesson,
            material.Attribution).Length == 0 ? null : material;
    }

    /// <summary>La IA puede redactar a partir de él.</summary>
    public bool IsUsable => UnusableReason is null;

    /// <summary>Qué falta para poder usarlo, o <c>null</c> si está listo.</summary>
    public string? UnusableReason =>
        Origin is ExperienceOrigin.Lector or ExperienceOrigin.Instalador && !PermissionConfirmed
            ? $"Falta confirmar el permiso del {(Origin == ExperienceOrigin.Lector ? "lector" : "instalador")} para publicar su caso."
        : PersonalData.KindsIn(string.Join("\n|\n", Situation, Problem, Diagnosis, Solution, Outcome, Lesson, Attribution)) is { Count: > 0 } kinds
            ? $"Quita del caso los datos personales: hay {string.Join(" y ", kinds)}."
        : Situation.Length == 0 ? "Falta la situación del caso."
        : Solution.Length == 0 && Outcome.Length == 0 ? "Falta la solución o el resultado del caso."
        : null;

    /// <summary>Dice lo mismo, sin contar cuándo se editó.</summary>
    public bool HasSameContent(ExperienceMaterial? other) =>
        other is not null && this with { UpdatedAt = other.UpdatedAt } == other;

    private static string Text(string? value, string label, int max = ContentLimits.ExperienceTextMax)
    {
        var text = value?.Trim() ?? string.Empty;
        return text.Length <= max
            ? text
            : throw new DomainValidationException(
                $"{label} de la experiencia propia no puede superar los {max} caracteres.", nameof(Article.Experience));
    }
}
