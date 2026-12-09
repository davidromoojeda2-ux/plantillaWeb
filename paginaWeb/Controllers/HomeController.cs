using Application.Configuration;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Services;
using Infrastructure.Storage;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Models;
using paginaWeb.Models.Home;
using System.Diagnostics;

namespace paginaWeb.Controllers;

public class HomeController : Controller
{
    private readonly IArticleService _articleService;
    private readonly ICategoryService _categoryService;
    private readonly ICommentService _commentService;
    private readonly IPageService _pageService;
    private readonly ImageService _imageService;
    private readonly IDocumentService _documentService;

    public HomeController(
        IArticleService articleService,
        ICategoryService categoryService,
        ICommentService commentService,
        IPageService pageService,
        ImageService imageService,
        IDocumentService documentService)
    {
        _articleService = articleService;
        _categoryService = categoryService;
        _commentService = commentService;
        _pageService = pageService;
        _imageService = imageService;
        _documentService = documentService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var featured = await _articleService.GetFeaturedAsync(ArticleDisplayLimits.HeroFeaturedLimit);
        var mostRead = await _articleService.GetMostReadAsync(5);
        var (recent, totalPublished) = await _articleService.GetPublishedAsync(1, 50);
        var categories = await _categoryService.GetAllAsync();
        var images = await _imageService.GetVariantsDictAsync(
            recent.Concat(featured).Concat(mostRead).Select(a => a.CoverImageId).Where(id => !string.IsNullOrEmpty(id))!);

        var model = HomePageViewModelFactory.Create(
            recent,
            featured,
            categories,
            images,
            slug => Url.Action(nameof(Articulo), "Home", new { slug }) ?? "#",
            Url.Action("Index", "Publicaciones"),
            mostRead: mostRead,
            totalArticleCount: totalPublished);

        return View(model);
    }


    [HttpGet("articulos/{slug}")]
    public async Task<IActionResult> Articulo(string slug)
    {
        var article = await _articleService.GetBySlugAsync(slug);
        if (article is null || !string.Equals(article.Status, "Publicado", StringComparison.OrdinalIgnoreCase))
            return NotFound();

        await _articleService.IncrementViewCountAsync(article.Id);

        var comments = await _commentService.GetApprovedByArticleAsync(article.Id);
        var category = !string.IsNullOrEmpty(article.CategoryId)
            ? await _categoryService.GetByIdAsync(article.CategoryId)
            : null;

        var subcategory = !string.IsNullOrEmpty(article.SubcategoryId)
            ? await _categoryService.GetByIdAsync(article.SubcategoryId)
            : null;

        ImageMetadataResponseDto? coverImage = null;
        if (!string.IsNullOrEmpty(article.CoverImageId))
        {
            coverImage = await _imageService.GetByIdAsync(article.CoverImageId);
        }

        // Artículos recomendados
        var recommended = await _articleService.GetRecommendedAsync(article.Id, article.CategoryId, 3);

        // Artículos adyacentes (Anterior / Siguiente) para la navegabilidad
        var (prevArticle, nextArticle) = await _articleService.GetAdjacentArticlesAsync(article.Id, article.PublishedAt);

        // Obtener variantes de imágenes para recomendados y artículos adyacentes en una sola llamada
        var bodyImageIds = article.Blocks
            .OfType<ContentImageBlockDto>()
            .Select(b => b.ImageId)
            .Where(id => !string.IsNullOrEmpty(id))!;

        var imageIdsToFetch = recommended
            .Select(a => a.CoverImageId)
            .Concat(new[] { prevArticle?.CoverImageId, nextArticle?.CoverImageId })
            .Concat(bodyImageIds)
            .Where(id => !string.IsNullOrEmpty(id))
            .Distinct()
            .ToList();

        var imagesDict = imageIdsToFetch.Count > 0
            ? await _imageService.GetVariantsDictAsync(imageIdsToFetch!)
            : new Dictionary<string, ImageMetadataResponseDto>();

        var blockDocumentIds = article.Blocks
            .OfType<ContentDocumentBlockDto>()
            .Select(block => block.DocumentId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var documentIdsToFetch = article.DocumentIds
            .Concat(blockDocumentIds)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var articleDocuments = documentIdsToFetch.Count > 0
            ? await _documentService.GetByIdsAsync(documentIdsToFetch)
            : [];
        var documentsById = articleDocuments.ToDictionary(document => document.Id, StringComparer.OrdinalIgnoreCase);
        var blockDocumentIdSet = blockDocumentIds.ToHashSet(StringComparer.OrdinalIgnoreCase);

        ViewBag.Documents = article.DocumentIds
            .Where(documentId => !blockDocumentIdSet.Contains(documentId))
            .Select(documentId => documentsById.TryGetValue(documentId, out var document) ? document : null)
            .Where(document => document is not null)
            .Select(document => document!)
            .ToList();
        ViewBag.BodyDocuments = documentsById;

        ViewBag.Comments = comments;
        ViewBag.Category = category;
        ViewBag.Subcategory = subcategory;
        ViewBag.CoverImage = coverImage;
        ViewBag.ReadingMinutes = article.ReadingTimeMinutes;
        ViewBag.RecommendedArticles = recommended;
        ViewBag.RecommendedImages = imagesDict;
        ViewBag.BodyImages = imagesDict;
        ViewBag.PreviousArticle = prevArticle;
        ViewBag.NextArticle = nextArticle;
        ViewBag.AdjacentImages = imagesDict;
        ViewBag.RecommendedCategories = category is not null
            ? new Dictionary<string, string> { { category.Id, category.Name } }
            : new Dictionary<string, string>();

        return View(article);
    }

    [HttpPost("articulos/comentar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Comentar(CommentSubmissionDto model, string articleSlug)
    {
        if (!ModelState.IsValid)
        {
            TempData["CommentError"] = "Por favor verifica los campos del comentario.";
            return RedirectToAction(nameof(Articulo), new { slug = articleSlug });
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        await _commentService.SubmitAsync(model, ip);

        TempData["CommentSuccess"] = "¡Gracias por tu comentario! Se ha recibido con éxito y será visible tan pronto sea aprobado por nuestro equipo de moderación.";
        return RedirectToAction(nameof(Articulo), new { slug = articleSlug });
    }

    [HttpGet("buscar")]
    public IActionResult Buscar(string? q, int page = 1)
        => RedirectToAction("Index", "Publicaciones", new { q, page });

    [HttpGet("info/{slug}")]
    public async Task<IActionResult> Info(string slug)
    {
        var page = await _pageService.GetBySlugAsync(slug);
        if (page is null) return NotFound();

        var allPages = await _pageService.GetFooterPagesAsync();
        ViewBag.OtherPages = allPages;

        var bodyImageIds = page.Blocks
            .OfType<ContentImageBlockDto>()
            .Select(b => b.ImageId)
            .Where(id => !string.IsNullOrEmpty(id))
            .ToList();

        ViewBag.BodyImages = bodyImageIds.Count > 0
            ? await _imageService.GetVariantsDictAsync(bodyImageIds!)
            : new Dictionary<string, ImageMetadataResponseDto>();

        ViewBag.ShowGoogleAdsDisclosure = GoogleAdsDisclosure.ShouldShow(page);

        return View(page);
    }

    /// <summary>Página «Quiénes somos»: propósito del portal, equipo editorial y financiación.</summary>
    [HttpGet("quienes-somos")]
    public IActionResult QuienesSomos() => View();

    /// <summary>Página de contacto con el correo del titular.</summary>
    [HttpGet("contacto")]
    public IActionResult Contacto() => View();

    /// <summary>
    /// Página de error usada por <c>UseExceptionHandler("/Home/Error")</c>.
    /// Sin esta acción el manejador respondía 404 y ocultaba la excepción original.
    /// </summary>
    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
