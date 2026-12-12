using Application.Common;
using Application.Security;
using Application.Interfaces;
using Application.Serialization;
using Application.Services;

namespace Application.Articles;

/// <summary>Cuerpo del editor tras aplicar cambios de enlaces, listo para devolver al formulario.</summary>
public sealed record LinkEditResult(string BlocksJson, int Applied, int Skipped);

/// <summary>Quita del cuerpo los enlaces indicados que estén caídos (404/410) en este momento.</summary>
[NoPermissionRequired("Transforma el texto del editor; no guarda nada.")]
public sealed record RemoveBrokenLinksCommand(string? BlocksJson, IReadOnlyList<string>? Urls, bool Confirmed, Uri BaseUri)
    : ICommand<LinkEditResult>;

public sealed record LinkActionInput(string Type, string Url, string? Replacement);

/// <summary>Aplica las sustituciones y eliminaciones de enlaces confirmadas que se puedan verificar.</summary>
[NoPermissionRequired("Transforma el texto del editor; no guarda nada.")]
public sealed record ApplyLinkActionsCommand(string? BlocksJson, IReadOnlyList<LinkActionInput> Actions, bool Confirmed, Uri BaseUri)
    : ICommand<LinkEditResult>;

internal sealed class RemoveBrokenLinksHandler(IArticleLinkChecker checker)
    : ICommandHandler<RemoveBrokenLinksCommand, LinkEditResult>
{
    public async Task<Result<LinkEditResult>> HandleAsync(RemoveBrokenLinksCommand command, CancellationToken ct = default)
    {
        if (!command.Confirmed)
            return Error.Validation("La eliminación de enlaces requiere confirmación explícita del usuario.");

        if (!ArticleLinkTools.TryReadBlocks(command.BlocksJson, out var blocks, out var blocksError))
            return Error.Validation(blocksError!);

        var urls = (command.Urls ?? [])
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Select(url => url.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (urls.Count == 0)
            return new LinkEditResult(ContentBlockJson.Serialize(blocks), 0, 0);

        var checkedLinks = await checker.CheckAsync(urls, command.BaseUri, ct);

        // Solo se quitan los 404/410 externos confirmados en este momento. Los internos se conservan
        // aunque la comprobación no los resuelva.
        var broken = checkedLinks
            .Where(link => link.Status == ArticleLinkTools.BrokenStatus)
            .Where(link => !ArticleFormValidator.IsInternalLink(link.Url, command.BaseUri))
            .Select(link => link.Url)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (broken.Count > 0)
            ArticleFormValidator.RemoveLinks(blocks, broken, command.BaseUri);

        return new LinkEditResult(ContentBlockJson.Serialize(blocks), broken.Count, 0);
    }
}

internal sealed class ApplyLinkActionsHandler(IArticleLinkChecker checker)
    : ICommandHandler<ApplyLinkActionsCommand, LinkEditResult>
{
    public async Task<Result<LinkEditResult>> HandleAsync(ApplyLinkActionsCommand command, CancellationToken ct = default)
    {
        if (!command.Confirmed)
            return Error.Validation("Los cambios de enlaces requieren confirmación explícita del usuario.");

        if (!ArticleLinkTools.TryReadBlocks(command.BlocksJson, out var blocks, out var blocksError))
            return Error.Validation(blocksError!);

        var baseUri = command.BaseUri;

        // Los enlaces internos no se modifican nunca desde este flujo.
        var actions = command.Actions
            .Where(action => !ArticleFormValidator.IsInternalLink(action.Url, baseUri))
            .ToList();
        if (actions.Count == 0)
            return new LinkEditResult(ContentBlockJson.Serialize(blocks), 0, 0);

        var checks = await ArticleLinkTools.CheckLinkMapAsync(
            checker, actions.SelectMany(action => new[] { action.Url, action.Replacement }), baseUri, ct);

        var replacements = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var removals = new List<string>();
        var applied = 0;
        var skipped = 0;

        foreach (var action in actions)
        {
            // Solo se cambian enlaces externos que estén realmente caídos.
            if (ArticleLinkTools.Find(checks, action.Url, baseUri)?.IsBroken != true)
            {
                skipped++;
                continue;
            }

            if (action.Type == "replace")
            {
                var check = ArticleLinkTools.Find(checks, action.Replacement, baseUri);
                if (!string.IsNullOrWhiteSpace(action.Replacement) && check is not null && !check.IsBroken)
                {
                    replacements[action.Url] = action.Replacement!;
                    applied++;
                }
                else
                {
                    skipped++;
                }
            }
            else if (action.Type == "remove"
                     && ArticleLinkTools.Find(checks, action.Url, baseUri)?.Status == ArticleLinkTools.BrokenStatus)
            {
                removals.Add(action.Url);
                applied++;
            }
            else
            {
                skipped++;
            }
        }

        if (replacements.Count > 0)
            ArticleFormValidator.ReplaceLinks(blocks, replacements, baseUri);

        if (removals.Count > 0)
            ArticleFormValidator.RemoveLinks(blocks, removals, baseUri);

        return new LinkEditResult(ContentBlockJson.Serialize(blocks), applied, skipped);
    }
}
