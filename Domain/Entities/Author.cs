using Domain.Common;
using Domain.Exceptions;
using Domain.ValueObjects;

namespace Domain.Entities;

public enum AuthorKind
{
    Persona,
    Equipo
}

/// <summary>Datos editables de un autor, tal como llegan del formulario.</summary>
public sealed record AuthorProfile(
    string? Name,
    string? Slug,
    AuthorKind Kind = AuthorKind.Persona,
    string? Role = null,
    string? Bio = null,
    string? PhotoUrl = null,
    IReadOnlyList<string>? Credentials = null,
    IReadOnlyList<string>? ProfileUrls = null);

/// <summary>Firma pública de los artículos: una persona o un equipo. No es una cuenta del panel.</summary>
public class Author
{
    public const int MaxNameLength = 100;
    public const int MaxSlugLength = 100;
    public const int MaxRoleLength = 100;
    public const int MaxBioLength = 2_000;
    public const int MaxCredentials = 10;
    public const int MaxCredentialLength = 200;
    public const int MaxProfileUrls = 6;

    public string Id { get; private set; } = EntityId.New();
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public AuthorKind Kind { get; private set; }
    public string? Role { get; private set; }
    public string? Bio { get; private set; }
    public string? PhotoUrl { get; private set; }

    /// <summary>Formación, experiencia o títulos, uno por línea.</summary>
    public List<string> Credentials { get; private set; } = [];

    /// <summary>Perfiles en redes o web propia (<c>sameAs</c>).</summary>
    public List<string> ProfileUrls { get; private set; } = [];

    /// <summary>Desactivado conserva sus artículos y su página, pero no se ofrece para artículos nuevos.</summary>
    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    /// <summary>Sin biografía no hay página pública: sería contenido pobre.</summary>
    public bool HasPublicPage => !string.IsNullOrWhiteSpace(Bio);

    public static Author Create(AuthorProfile profile, DateTime now, string? id = null)
    {
        var author = new Author { CreatedAt = now };
        if (id is not null) author.Id = id;
        author.Update(profile, now);
        return author;
    }

    public void Update(AuthorProfile profile, DateTime now)
    {
        // Se valida todo antes de asignar: un error no deja la entidad a medias.
        var name = Text(profile.Name, MaxNameLength, "El nombre", nameof(Name))
            ?? throw new DomainValidationException("El nombre del autor es obligatorio.", nameof(Name));
        var slug = Text(profile.Slug, MaxSlugLength, "La dirección", nameof(Slug))?.ToLowerInvariant();
        if (slug is null || slug.Any(c => !char.IsAsciiLetterLower(c) && !char.IsAsciiDigit(c) && c != '-') || slug.Trim('-') != slug)
            throw new DomainValidationException("La dirección solo admite letras sin tilde, números y guiones.", nameof(Slug));
        var role = Text(profile.Role, MaxRoleLength, "El cargo", nameof(Role));
        var bio = Text(profile.Bio, MaxBioLength, "La biografía", nameof(Bio));
        var photo = string.IsNullOrWhiteSpace(profile.PhotoUrl) ? null : Photo(profile.PhotoUrl);
        var credentials = Lines(profile.Credentials, MaxCredentials, "credenciales", nameof(Credentials))
            .Select(line => Text(line, MaxCredentialLength, "Cada credencial", nameof(Credentials))!).ToList();
        var urls = Lines(profile.ProfileUrls, MaxProfileUrls, "perfiles", nameof(ProfileUrls)).Select(ProfileUrl).Distinct().ToList();

        (Name, Slug, Kind, Role, Bio, PhotoUrl, Credentials, ProfileUrls, UpdatedAt) =
            (name, slug, profile.Kind, role, bio, photo, credentials, urls, now);
    }

    public void SetActive(bool active, DateTime now) => (IsActive, UpdatedAt) = (active, now);

    private static string? Text(string? value, int max, string label, string field)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        return text.Length <= max
            ? text
            : throw new DomainValidationException($"{label} no puede superar los {max} caracteres.", field);
    }

    private static List<string> Lines(IReadOnlyList<string>? values, int max, string label, string field)
    {
        var lines = (values ?? []).Select(v => v.Trim()).Where(v => v.Length > 0).ToList();
        return lines.Count <= max
            ? lines
            : throw new DomainValidationException($"No puede haber más de {max} {label}.", field);
    }

    private static string Photo(string value)
    {
        try
        {
            return SafeUrl.CreateImageUrl(value).Value;
        }
        catch (ArgumentException)
        {
            throw new DomainValidationException("La foto debe ser una imagen de la biblioteca o una dirección https.", nameof(PhotoUrl));
        }
    }

    private static string ProfileUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
        && uri.Host.Contains('.') && uri.UserInfo.Length == 0 && value.Length <= 300
            ? uri.ToString()
            : throw new DomainValidationException($"«{(value.Length > 80 ? value[..80] + "…" : value)}» no es una dirección https válida.", nameof(ProfileUrls));
}
