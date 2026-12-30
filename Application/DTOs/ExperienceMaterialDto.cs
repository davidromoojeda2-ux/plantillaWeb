using System.ComponentModel;
using Domain.Content;

namespace Application.DTOs;

/// <summary>
/// Caso real que aporta una persona (<see cref="ExperienceMaterial"/>). Es privado: no lo añadas a <see cref="ArticleResponseDto"/>,
/// que también leen las páginas públicas.
/// </summary>
public sealed record ExperienceMaterialDto
{
    [Description("Punto de partida: qué instalación o caso es, sin datos personales.")]
    public string? Situation { get; init; }

    [Description("Qué fallaba o qué se quería resolver.")]
    public string? Problem { get; init; }

    [Description("Cómo se encontró la causa.")]
    public string? Diagnosis { get; init; }

    [Description("Qué se hizo.")]
    public string? Solution { get; init; }

    [Description("Qué cambió, con cifras si las hay.")]
    public string? Outcome { get; init; }

    [Description("Qué se aprende del caso.")]
    public string? Lesson { get; init; }

    [Description("propia, lector, instalador, documento o calculadora.")]
    public string Origin { get; init; } = "propia";

    [Description("Cómo nombrar a quien aporta el caso, tal como se puede publicar. Es lo único del material que se cita con nombre.")]
    public string? Attribution { get; init; }

    [Description("Permiso de quien aporta el caso. Lo confirma una persona en el admin: lo que envíes aquí no lo cambia.")]
    public bool PermissionConfirmed { get; init; }

    [Description("Día del caso, como aaaa-mm-dd.")]
    public DateOnly? CaseDate { get; init; }
}
