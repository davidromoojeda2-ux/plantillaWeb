using Application.Articles;
using Application.Authors;
using Application.Common;
using Application.Content;
using Application.DTOs;
using Application.Interfaces;
using Application.Mappers;
using Application.Security;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Helpers;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

/// <summary>
/// Alta, edición, borrado, Hero y aprobación de artículos. Las herramientas del editor viven en
/// <see cref="ArticulosIaController"/>, <see cref="ArticulosEnlacesController"/> y
/// <see cref="ArticulosMediosController"/>, con el mismo prefijo de ruta.
/// </summary>
[Area("Admin")]
[Authorize]
[Route("admin/articulos")]
public class ArticulosController : Controller
{
    private readonly IArticleService _articleService;
    private readonly ICategoryService _categoryService;
    private readonly IImageService _imageService;
    private readonly IDocumentService _documentService;
    private readonly ISiteSettingsService _siteSettingsService;
    private readonly IQueryHandler<GetAuthorOptionsQuery, IReadOnlyList<AuthorOption>> _authorOptions;

    public ArticulosController(
        IArticleService articleService,
        ICategoryService categoryService,
        IImageService imageService,
        IDocumentService documentService,
        ISiteSettingsService siteSettingsService,
        IQueryHandler<GetAuthorOptionsQuery, IReadOnlyList<AuthorOption>> authorOptions)
    {
        _authorOptions = authorOptions;
        _articleService = articleService;
        _categoryService = categoryService;
        _imageService = imageService;
        _documentService = documentService;
        _siteSettingsService = siteSettingsService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1)
    {
        var articles = await _articleService.GetAllAdminAsync(page, 50);
        var categories = await _categoryService.GetAllAsync();
        ViewBag.Categories = categories.ToDictionary(c => c.Id, c => c.Name);
        ViewBag.Page = page;

        var coverIds = articles
            .Select(a => !string.IsNullOrEmpty(a.CoverImageId)
                ? a.CoverImageId
                : ContentImageResolver.FindFirstImage(a.Blocks)?.ImageId)
            .Where(id => !string.IsNullOrEmpty(id))
            .Select(id => id!)
            .Distinct()
            .ToList();
        var images = await _imageService.GetVariantsDictAsync(coverIds);
        ViewBag.CoverImages = ImageMapper.ToThumbnailDictionary(images);

        return View(articles);
    }

    [HttpPost("toggle-destacado/{id}")]
    [HasPermission(Permission.ArticlesPublish)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFeatured(
        string id,
        [FromServices] ICommandHandler<ToggleFeaturedArticleCommand, bool> toggle)
    {
        var result = await toggle.HandleAsync(new ToggleFeaturedArticleCommand(id), HttpContext.RequestAborted);
        var wantsJson = Request.Headers["X-Requested-With"] == "XMLHttpRequest"
                        || Request.Headers.Accept.ToString().Contains("application/json");

        if (result.IsFailure)
        {
            if (result.Error!.Type == ErrorType.NotFound) return NotFound();
            if (wantsJson) return Json(new { success = false, message = result.Error.Message });
            TempData["Error"] = result.Error.Message;
            return RedirectToAction(nameof(Index));
        }

        if (wantsJson)
        {
            var allUpdated = await _articleService.GetAllAdminAsync(1, 100);
            var totalFeatured = allUpdated.Count(a => a.Featured);
            var activeFeatured = allUpdated.Count(a => a.Featured && string.Equals(a.Status, "Publicado", StringComparison.OrdinalIgnoreCase));
            return Json(new { success = true, featured = result.Value, totalFeatured, activeFeatured });
        }

        TempData["Success"] = result.Value
            ? "Artículo fijado como destacado en el Hero principal."
            : "Artículo removido de los destacados del Hero.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet("nuevo")]
    [HasPermission(Permission.ArticlesWrite)]
    public async Task<IActionResult> Create()
    {
        var model = new ArticleFormViewModel
        {
            // Quien no puede publicar empieza por un borrador y lo envía a revisión.
            Status = User.Can(Permission.ArticlesPublish) ? "Publicado" : "Borrador"
        };
        await PopulateCollectionsAsync(model);
        // Si quien escribe tiene autor con su nombre, se propone; si no, lo elige.
        model.AuthorId = model.Authors.FirstOrDefault(a => string.Equals(a.Name, User.DisplayName(), StringComparison.OrdinalIgnoreCase))?.Id;
        return View(model);
    }

    [HttpPost("nuevo")]
    [HasPermission(Permission.ArticlesWrite)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ArticleFormViewModel model,
        [FromServices] ICommandHandler<CreateArticleCommand, ArticleResponseDto> create)
    {
        ContentBlockFormHelper.TryParse(model.BlocksJson, ModelState, out var blocks);

        if (ModelState.IsValid)
        {
            var result = await create.HandleAsync(new CreateArticleCommand(model.ToDto(blocks)), HttpContext.RequestAborted);
            if (result.IsSuccess)
            {
                TempData["Success"] = SavedMessage(result.Value, "guardado");
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddError(result.Error!);
        }

        await PopulateCollectionsAsync(model);
        return View(model);
    }

    [HttpGet("editar/{id}")]
    public async Task<IActionResult> Edit(string id)
    {
        var article = await _articleService.GetByIdAsync(id);
        if (article is null) return NotFound();
        if (!ArticleAccess.CanEdit(User.ToActor(), article.Status, article.CreatedById, article.PublishedAt))
            return Forbid();

        var coverUrl = await ResolveCoverImageUrlAsync(article);

        var model = ArticleFormViewModel.FromDto(article, coverUrl);
        await PopulateCollectionsAsync(model, id);

        return View(model);
    }

    [HttpPost("editar/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        string id,
        ArticleFormViewModel model,
        [FromServices] ICommandHandler<UpdateArticleCommand, ArticleResponseDto> update)
    {
        model.Id = id;
        ContentBlockFormHelper.TryParse(model.BlocksJson, ModelState, out var blocks);

        if (ModelState.IsValid)
        {
            var result = await update.HandleAsync(new UpdateArticleCommand(id, model.ToDto(blocks)), HttpContext.RequestAborted);
            if (result.IsSuccess)
            {
                TempData["Success"] = SavedMessage(result.Value, "actualizado");
                return RedirectToAction(nameof(Index));
            }

            if (result.Error!.Type == ErrorType.NotFound) return NotFound();
            ModelState.AddError(result.Error);
        }

        await RestoreReviewStateAsync(model, id);
        await PopulateCollectionsAsync(model, id);
        return View(model);
    }

    /// <summary>
    /// Aprobación humana de un artículo generado con IA: publicarlo ya, programarlo o dejarlo como borrador revisado.
    /// </summary>
    [HttpPost("aprobar/{id}")]
    [HasPermission(Permission.ArticlesApprove)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(
        string id,
        ApprovalDecision decision,
        DateTime? scheduledAtLocal,
        [FromServices] ICommandHandler<ApproveArticleCommand, ArticleResponseDto> approve)
    {
        var reviewer = User.Identity?.Name ?? "admin";
        var scheduledAt = scheduledAtLocal is DateTime local ? PortalTime.ToUtc(local) : (DateTime?)null;

        var result = await approve.HandleAsync(
            new ApproveArticleCommand(id, reviewer, decision, scheduledAt), HttpContext.RequestAborted);

        if (result.IsFailure)
        {
            if (result.Error!.Type == ErrorType.NotFound) return NotFound();
            TempData["Error"] = result.Error.Message;
            return RedirectToAction(nameof(Edit), new { id });
        }

        TempData["Success"] = decision switch
        {
            ApprovalDecision.Publish => "Artículo aprobado y publicado.",
            ApprovalDecision.Schedule when result.Value.ScheduledAt is DateTime s =>
                $"Artículo aprobado y programado para el {PortalTime.ToPortal(s):dd/MM/yyyy HH:mm}.",
            _ => "Artículo aprobado. Queda como borrador revisado."
        };

        return decision == ApprovalDecision.KeepDraft
            ? RedirectToAction(nameof(Edit), new { id })
            : RedirectToAction(nameof(Index));
    }

    [HttpPost("eliminar/{id}")]
    [HasPermission(Permission.ArticlesDelete)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        string id,
        [FromServices] ICommandHandler<DeleteArticleCommand, Unit> delete)
    {
        var result = await delete.HandleAsync(new DeleteArticleCommand(id), HttpContext.RequestAborted);
        if (result.IsFailure)
        {
            if (result.Error!.Type == ErrorType.NotFound) return NotFound();
            TempData["Error"] = result.Error.Message;
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Artículo eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private static string SavedMessage(ArticleResponseDto article, string verb) => article.Status switch
    {
        "Publicado" => $"Artículo {verb} y publicado.",
        "Programado" when article.ScheduledAt is DateTime s =>
            $"Artículo {verb} y programado para el {PortalTime.ToPortal(s):dd/MM/yyyy HH:mm}.",
        "EnRevision" => $"Artículo {verb}. Queda en revisión: se publicará cuando alguien lo apruebe.",
        _ => $"Artículo {verb} como borrador."
    };

    /// <summary>Los datos de revisión no viajan en el formulario; se recargan para volver a pintar la vista.</summary>
    private async Task RestoreReviewStateAsync(ArticleFormViewModel model, string id)
    {
        var article = await _articleService.GetByIdAsync(id);
        if (article is null) return;

        var stored = ArticleFormViewModel.FromDto(article);
        model.RequiresReview = stored.RequiresReview;
        model.GeneratedByAi = stored.GeneratedByAi;
        model.ProposedPublishAtLocal = stored.ProposedPublishAtLocal;
        model.PublishOnApproval = stored.PublishOnApproval;
        model.ReviewedBy = stored.ReviewedBy;
        model.ReviewedAtLocal = stored.ReviewedAtLocal;
    }

    private async Task<List<ImageMetadataResponseDto>> GetImagesWithArticleUsageAsync()
    {
        var images = await _imageService.GetAllAsync(0, 100);
        var allArticles = await _articleService.GetAllAdminAsync(1, 200);

        ImageCatalogHelper.ApplyArticleUsage(images, allArticles);

        return images;
    }

    private async Task PopulateCollectionsAsync(ArticleFormViewModel model, string? id = null)
    {
        var allCategories = await _categoryService.GetAllAsync();
        model.ParentCategories = allCategories.Where(c => c.ParentId is null).OrderBy(c => c.Order).ToList();
        model.SubCategories = allCategories.Where(c => c.ParentId is not null).OrderBy(c => c.Order).ToList();
        var authors = await _authorOptions.HandleAsync(new GetAuthorOptionsQuery(model.AuthorId), HttpContext.RequestAborted);
        model.Authors = authors.IsSuccess ? authors.Value : [];
        model.LinkedImages = !string.IsNullOrEmpty(id) ? await _imageService.GetByArticleIdAsync(id) : [];
        model.AvailableImages = await GetImagesWithArticleUsageAsync();

        var allDocuments = await _documentService.GetAllAsync(0, 500);
        var documentsById = allDocuments.ToDictionary(document => document.Id);
        model.AvailableDocuments = allDocuments;
        model.LinkedDocuments = model.DocumentIds
            .Select(documentId => documentsById.TryGetValue(documentId, out var document) ? document : null)
            .Where(document => document is not null)
            .Select(document => document!)
            .ToList();

        var siteSettings = await _siteSettingsService.GetAsync();
        ViewBag.EnabledShareNetworks = siteSettings.EnabledShareNetworks;
    }

    private async Task<string?> ResolveCoverImageUrlAsync(ArticleResponseDto article)
    {
        if (!string.IsNullOrEmpty(article.CoverImageUrl)) return article.CoverImageUrl;

        if (!string.IsNullOrEmpty(article.CoverImageId))
        {
            var coverImg = await _imageService.GetByIdAsync(article.CoverImageId);
            var bestUrl = ImageMapper.GetBestUrl(coverImg);
            if (!string.IsNullOrEmpty(bestUrl)) return bestUrl;
        }

        if (article.ImageIds.Count > 0)
        {
            var firstImg = await _imageService.GetByIdAsync(article.ImageIds.First());
            if (firstImg != null)
            {
                var bestUrl = ImageMapper.GetBestUrl(firstImg);
                if (!string.IsNullOrEmpty(bestUrl)) return bestUrl;
            }
        }

        var firstBodyImage = ContentImageResolver.FindFirstImage(article.Blocks);
        if (firstBodyImage is not null)
        {
            if (!string.IsNullOrWhiteSpace(firstBodyImage.ImageId))
            {
                var bodyImg = await _imageService.GetByIdAsync(firstBodyImage.ImageId);
                var bodyUrl = ImageMapper.GetBestUrl(bodyImg);
                if (!string.IsNullOrEmpty(bodyUrl)) return bodyUrl;
            }

            if (!string.IsNullOrWhiteSpace(firstBodyImage.Url))
                return firstBodyImage.Url;
        }

        return null;
    }
}
