using Application.ApiKeys;

namespace paginaWeb.Areas.Admin.Models;

/// <summary>Formulario para crear una clave de API.</summary>
public sealed class ApiKeyForm
{
    public string? Name { get; set; }
    public List<string> Scopes { get; set; } = [];

    /// <summary>Días hasta la caducidad; sin valor, no caduca.</summary>
    public int? ExpiresInDays { get; set; } = 90;
}

/// <param name="Created">Clave recién creada: su secreto solo se pinta en esta respuesta.</param>
public sealed record ApiKeysViewModel(ApiKeysOverview Overview, ApiKeyForm Form, CreatedApiKey? Created, string McpUrl);
