using Application.Interfaces;
using Application.Mappers;
using Application.Security;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
public class DashboardController : Controller
{
    private readonly IArticleService _articleService;
    private readonly ICategoryService _categoryService;
    private readonly ICommentService _commentService;
    private readonly IImageService _imageService;
    private readonly ISiteSettingsService _siteSettingsService;

    public DashboardController(
        IArticleService articleService,
        ICategoryService categoryService,
        ICommentService commentService,
        IImageService imageService,
        ISiteSettingsService siteSettingsService)
    {
        _articleService = articleService;
        _categoryService = categoryService;
        _commentService = commentService;
        _imageService = imageService;
        _siteSettingsService = siteSettingsService;
    }

    [Route("admin")]
    [Route("admin/dashboard")]
    public async Task<IActionResult> Index()
    {
        var articles = await _articleService.GetAllAdminAsync(1, 10);
        var (_, totalArticles) = await _articleService.GetPublishedAsync(1, 1);
        var categories = await _categoryService.GetAllAsync();
        // Los comentarios llevan datos de quien los escribe: solo los ve quien modera.
        var pendingComments = User.Can(Permission.CommentsModerate) ? await _commentService.GetPendingAsync() : [];

        ViewBag.TotalArticles = totalArticles;
        ViewBag.TotalCategories = categories.Count;
        ViewBag.PendingCommentsCount = pendingComments.Count;
        ViewBag.PendingComments = pendingComments.Take(5).ToList();
        ViewBag.RecentArticles = articles.Take(5).ToList();

        var siteSettings = await _siteSettingsService.GetAsync();
        ViewBag.WhatsAppGroups = siteSettings.WhatsAppGroups;
        ViewBag.SocialProfiles = siteSettings.SocialProfiles;

        var coverIds = articles.Where(a => !string.IsNullOrEmpty(a.CoverImageId)).Select(a => a.CoverImageId!).Distinct().ToList();
        var images = await _imageService.GetVariantsDictAsync(coverIds);
        ViewBag.CoverImages = ImageMapper.ToThumbnailDictionary(images);

        return View();
    }
}
