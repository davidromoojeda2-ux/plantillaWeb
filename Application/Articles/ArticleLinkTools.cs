using System.Text.Json;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Serialization;
using Application.Services;

namespace Application.Articles;

/// <summary>Utilidades comunes a los casos de uso que leen bloques del editor y comprueban enlaces.</summary>
internal static class ArticleLinkTools
{
    public const string BrokenStatus = "caido";

    /// <summary>Lee el JSON del editor; devuelve el mensaje de error si el formato no es válido.</summary>
    public static bool TryReadBlocks(string? json, out List<ContentBlockDto> blocks, out string? error)
    {
        try
        {
            blocks = ContentBlockJson.Deserialize(json);
            error = null;
            return true;
        }
        catch (JsonException ex)
        {
            blocks = [];
            error = ex.Message;
            return false;
        }
    }

    /// <summary>Comprueba las URL y las indexa por su forma canónica.</summary>
    public static async Task<IReadOnlyDictionary<string, ArticleLinkCheckResult>> CheckLinkMapAsync(
        IArticleLinkChecker checker, IEnumerable<string?> urls, Uri baseUri, CancellationToken ct)
    {
        var distinct = urls
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Select(url => url!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (distinct.Count == 0)
            return new Dictionary<string, ArticleLinkCheckResult>(StringComparer.OrdinalIgnoreCase);

        var checkedLinks = await checker.CheckAsync(distinct, baseUri, ct);

        return checkedLinks
            .Select(link => (Canonical: ArticleFormValidator.CanonicalizeLink(link.Url, baseUri), Link: link))
            .Where(item => item.Canonical is not null)
            .GroupBy(item => item.Canonical!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Link, StringComparer.OrdinalIgnoreCase);
    }

    public static ArticleLinkCheckResult? Find(
        IReadOnlyDictionary<string, ArticleLinkCheckResult> checks, string? url, Uri baseUri)
    {
        var canonical = ArticleFormValidator.CanonicalizeLink(url, baseUri);
        return canonical is not null && checks.TryGetValue(canonical, out var check) ? check : null;
    }
}
