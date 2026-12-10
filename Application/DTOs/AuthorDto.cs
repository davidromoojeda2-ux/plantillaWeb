using Domain.Entities;

namespace Application.DTOs;

/// <summary>Autor editorial tal como lo ven el panel y el sitio público.</summary>
public sealed record AuthorDto
{
    public string? Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public AuthorKind Kind { get; init; }
    public string? Role { get; init; }
    public string? Bio { get; init; }
    public string? PhotoUrl { get; init; }
    public IReadOnlyList<string> Credentials { get; init; } = [];
    public IReadOnlyList<string> ProfileUrls { get; init; } = [];
    public bool IsActive { get; init; } = true;
    public DateTime UpdatedAt { get; init; }

    /// <summary>Ruta de su página pública, o <c>null</c> si no tiene.</summary>
    public string? PublicPath { get; init; }
}
