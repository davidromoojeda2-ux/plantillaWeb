using Application.Articles;
using Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Helpers;

namespace paginaWeb.Areas.Admin.Controllers;

/// <summary>Validación editorial y ayudas de IA del editor de artículos.</summary>
[Area("Admin")]
[Authorize]
[Route("admin/articulos")]
public class ArticulosIaController : Controller
{
    [HttpPost("validar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Validar(
        [FromBody] ArticleValidationRequest request,
        [FromServices] IQueryHandler<ValidateArticleQuery, ArticleValidationReport> validate)
    {
        if (request is null)
            return BadRequest(new { message = "Solicitud de validación no válida." });

        var result = await validate.HandleAsync(new ValidateArticleQuery(
            request.Title, request.Summary, request.Slug, request.Author, request.CategoryId,
            request.CoverImageUrl, request.Status, request.BlocksJson, BaseUri()), HttpContext.RequestAborted);

        if (result.IsFailure)
            return this.ToJsonError(result.Error!);

        var report = result.Value;
        return Json(new
        {
            isValid = report.Errors.Count == 0,
            errors = report.Errors,
            warnings = report.Warnings,
            issues = report.Issues.Select(issue => new
            {
                severity = issue.Severity,
                code = issue.Code,
                message = issue.Message,
                field = issue.Field,
                blockIndexes = issue.BlockIndexes,
                url = issue.Url,
                isInternal = issue.Url is not null && report.InternalLinkUrls.Contains(issue.Url)
            }),
            blockIssues = report.BlockIssues.Select(issue => new
            {
                severity = issue.Severity,
                code = issue.Code,
                message = issue.Message,
                blockIndexes = issue.BlockIndexes,
                url = issue.Url,
                isInternal = issue.Url is not null && report.InternalLinkUrls.Contains(issue.Url)
            }),
            links = report.Links.Select(link => new
            {
                link.Url,
                link.StatusCode,
                link.Status,
                link.Detail,
                link.IsBroken,
                isInternal = report.InternalLinkUrls.Contains(link.Url)
            }),
            checkedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
        });
    }

    [HttpPost("corregir")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Corregir(
        [FromBody] ArticleCorrectionInput request,
        [FromServices] ICommandHandler<CorrectArticleWithAiCommand, ArticleCorrectionProposal> correct)
    {
        if (request is null)
            return BadRequest(new { message = "Solicitud de corrección no válida." });

        var issues = (request.Issues ?? [])
            .Select(issue => new ArticleCorrectionIssue(issue.Code, issue.Message, issue.Severity, issue.Url))
            .ToList();
        var result = await correct.HandleAsync(
            new CorrectArticleWithAiCommand(request.Title, request.Summary, request.BlocksJson, issues, BaseUri()),
            HttpContext.RequestAborted);

        if (result.IsFailure)
            return this.ToJsonError(result.Error!);

        var proposal = result.Value;
        return Json(new
        {
            title = proposal.Title,
            summary = proposal.Summary,
            metaDescription = proposal.MetaDescription,
            tags = proposal.Tags,
            blocksJson = proposal.BlocksJson,
            linkActions = proposal.LinkActions.Select(action => new
            {
                type = action.Type,
                url = action.Url,
                replacement = action.Replacement,
                reason = action.Reason,
                verified = action.Verified,
                validation = action.Validation
            }),
            remainingStyleIssues = proposal.RemainingStyleIssues,
            attempts = proposal.Attempts
        });
    }

    [HttpPost("reescribir/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reescribir(
        string id,
        [FromServices] ICommandHandler<RewriteArticleWithAiCommand, ArticleRewriteResult> rewrite)
    {
        var result = await rewrite.HandleAsync(new RewriteArticleWithAiCommand(id), HttpContext.RequestAborted);

        if (result.IsFailure)
        {
            if (result.Error!.Type == ErrorType.NotFound) return NotFound();
            TempData["Error"] = result.Error.Message;
        }
        else
        {
            // El estilo de párrafo nunca impide guardar: se informa como aviso en el toast.
            var styleNotes = result.Value.StyleNotes;
            TempData["Success"] = "Artículo reescrito y enviado a revisión. Revísalo y apruébalo antes de publicar."
                + (styleNotes.Count > 0 ? " " + string.Join(" ", styleNotes) : string.Empty);
        }

        return RedirectToAction(nameof(ArticulosController.Index), "Articulos");
    }

    private Uri BaseUri() => new($"{Request.Scheme}://{Request.Host}");
}
