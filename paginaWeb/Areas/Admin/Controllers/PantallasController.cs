using Application.Articles;
using Application.Common;
using Application.History;
using Application.Pages;
using Application.Security;
using Domain.Common;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Components.Admin;
using paginaWeb.Components.Admin.Articles;
using paginaWeb.Components.Admin.Media;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

/// <summary>Pantallas hechas enteras en Blazor (ADR-006): la vista solo pone el marco y el componente.</summary>
[Area("Admin")]
[Authorize]
public sealed class PantallasController : Controller
{
    [HttpGet("admin")]
    [HttpGet("admin/dashboard")]
    public IActionResult Inicio() =>
        Screen("Inicio", typeof(DashboardHome), action: new("Nuevo artículo", "/admin/articulos/nuevo", Permission.ArticlesWrite));

    [HttpGet("admin/articulos")]
    public IActionResult Articulos(string? estado) =>
        Screen("Artículos", typeof(ArticleList), new() { [nameof(ArticleList.Estado)] = estado }, action: new("Nuevo artículo", "/admin/articulos/nuevo", Permission.ArticlesWrite),
            subtitle: "Escritos a mano o por la automatización");

    [HttpGet("admin/articulos/nuevo")]
    [HasPermission(Permission.ArticlesWrite)]
    public IActionResult NuevoArticulo() => Screen("Nuevo artículo", typeof(ArticleForm), live: false, focus: true);

    [HttpGet("admin/articulos/editar/{id}")]
    public async Task<IActionResult> EditarArticulo(
        string id, bool creada, [FromServices] IQueryHandler<GetArticleForEditQuery, ArticleForEdit> article)
    {
        // Quien puede editarlo lo decide la consulta: un artículo ajeno o ya publicado, para una autora, es acceso denegado.
        if (!EntityId.IsValid(id)) return NotFound();

        var result = await article.HandleAsync(new GetArticleForEditQuery(id), HttpContext.RequestAborted);
        if (result.IsFailure)
            return result.Error!.Type == ErrorType.Forbidden ? Forbid() : NotFound();

        return Screen("Editar artículo", typeof(ArticleForm), new()
        {
            [nameof(ArticleForm.Id)] = id,
            [nameof(ArticleForm.Created)] = creada
        }, live: false, focus: true);
    }

    [HttpGet("admin/seo")]
    [HasPermission(Permission.ArticlesEditAll)]
    public IActionResult Seo(string? tipo, string? q, int pagina = 1) =>
        Screen("SEO", typeof(SeoOverview), new()
        {
            [nameof(SeoOverview.Tipo)] = tipo,
            [nameof(SeoOverview.Q)] = q,
            [nameof(SeoOverview.Pagina)] = pagina
        });

    [HttpGet("admin/categorias")]
    [HasPermission(Permission.CategoriesManage)]
    public IActionResult Categorias() => Screen("Categorías y subcategorías", typeof(CategoryTree));

    [HttpGet("admin/secciones")]
    [HasPermission(Permission.PagesManage)]
    public IActionResult Secciones() =>
        Screen("Páginas informativas", typeof(PageList), action: new("Nueva página", "/admin/secciones/nueva", Permission.PagesManage));

    [HttpGet("admin/secciones/nueva")]
    [HasPermission(Permission.PagesManage)]
    public IActionResult NuevaPagina() => Screen("Nueva página", typeof(PageForm), live: false);

    [HttpGet("admin/secciones/editar/{id}")]
    [HasPermission(Permission.PagesManage)]
    public async Task<IActionResult> EditarPagina(
        string id, bool creada, [FromServices] IQueryHandler<GetPageForEditQuery, PageForEdit> page)
    {
        // Un id que no tiene forma de id (una dirección escrita a mano) no existe: no llega ni a la base de datos.
        if (!EntityId.IsValid(id)) return NotFound();

        var result = await page.HandleAsync(new GetPageForEditQuery(id), HttpContext.RequestAborted);
        if (result.IsFailure) return NotFound();

        return Screen("Editar página", typeof(PageForm), new()
        {
            [nameof(PageForm.Id)] = id,
            [nameof(PageForm.Created)] = creada
        }, live: false);
    }

    [HttpGet("admin/comentarios")]
    [HasPermission(Permission.CommentsModerate)]
    public IActionResult Comentarios(string? estado) =>
        Screen("Moderación de comentarios", typeof(CommentModerationList), new() { [nameof(CommentModerationList.InitialStatus)] = estado });

    [HttpGet("admin/automatizacion")]
    [HasPermission(Permission.AutomationRun)]
    public IActionResult Automatizacion() =>
        Screen("Automatización", typeof(AutomationHome),
            action: new("Configuración", "/admin/automatizacion/configuracion", Permission.AutomationConfigure, "wrench"));

    [HttpGet("admin/automatizacion/configuracion")]
    [HasPermission(Permission.AutomationConfigure)]
    public IActionResult ConfiguracionAutomatizacion() =>
        Screen("Configuración de la automatización", typeof(AutomationSettingsForm));

    [HttpGet("admin/automatizacion/historial")]
    [HasPermission(Permission.AutomationRun)]
    public IActionResult HistorialAutomatizacion() => Screen("Historial de la automatización", typeof(AutomationRunHistory));

    [HttpGet("admin/automatizacion/detalle/{id}")]
    [HasPermission(Permission.AutomationRun)]
    public IActionResult DetalleAutomatizacion(string id) =>
        Screen("Detalle de la corrida", typeof(AutomationRunDetail), new() { [nameof(AutomationRunDetail.RunId)] = id });

    [HttpGet("admin/ajustes")]
    [HasPermission(Permission.SettingsManage)]
    public IActionResult Ajustes() => Screen("Ajustes del sitio", typeof(SiteSettingsScreen));

    [HttpGet("admin/usuarios")]
    [HasPermission(Permission.UsersManage)]
    public IActionResult Usuarios() => Screen("Usuarios", typeof(UserList));

    [HttpGet("admin/auditoria")]
    [HasPermission(Permission.AuditView)]
    public IActionResult Auditoria() => Screen("Auditoría", typeof(AuditLog));

    [HttpGet("admin/claves-api")]
    [HasPermission(Permission.ApiKeysManage)]
    public IActionResult ClavesApi() => Screen("Claves de API", typeof(ApiKeyList));

    [HttpGet("admin/redirecciones")]
    [HasPermission(Permission.RedirectsManage)]
    public IActionResult Redirecciones() => Screen("Redirecciones", typeof(RedirectList));

    [HttpGet("admin/calculadora")]
    [HasPermission(Permission.SolarFiguresView)]
    public IActionResult Calculadora() => Screen(
        "Cifras de la calculadora", typeof(SolarFiguresManager),
        subtitle: "Precios, costes y ayudas con su fuente. Los agentes proponen; una persona aprueba y firma.");

    [HttpGet("admin/publicidad")]
    [HasPermission(Permission.AdvertisingManage)]
    public IActionResult Publicidad() => Screen("Publicidad y scripts", typeof(AdvertisingManager));

    [HttpGet("admin/autores")]
    [HasPermission(Permission.AuthorsManage)]
    public IActionResult Autores() => Screen("Autores", typeof(AuthorList));

    [HttpGet("admin/imagenes")]
    [HasPermission(Permission.MediaManage)]
    public IActionResult Imagenes() => Screen("Imágenes", typeof(ImageLibrary));

    [HttpGet("admin/documentos")]
    [HasPermission(Permission.MediaManage)]
    public IActionResult Documentos() => Screen("Documentos", typeof(DocumentLibrary));

    [HttpGet("admin/articulos/{id}/historial")]
    public Task<IActionResult> HistorialArticulo(
        string id, [FromServices] IQueryHandler<GetContentHistoryQuery, ContentHistoryView> history) =>
        HistorialAsync(VersionedContent.Articulo, id, history);

    [HttpGet("admin/secciones/{id}/historial")]
    [HasPermission(Permission.PagesManage)]
    public Task<IActionResult> HistorialPagina(
        string id, [FromServices] IQueryHandler<GetContentHistoryQuery, ContentHistoryView> history) =>
        HistorialAsync(VersionedContent.Pagina, id, history);

    /// <summary>Quien puede ver el historial depende del contenido: lo decide la consulta.</summary>
    private async Task<IActionResult> HistorialAsync(
        VersionedContent kind, string id, IQueryHandler<GetContentHistoryQuery, ContentHistoryView> history)
    {
        var result = await history.HandleAsync(new GetContentHistoryQuery(kind, id), HttpContext.RequestAborted);
        if (result.IsFailure)
            return result.Error!.Type == ErrorType.NotFound ? NotFound() : Forbid();

        return Screen("Historial de versiones", typeof(VersionHistory), new()
        {
            [nameof(VersionHistory.Kind)] = kind,
            [nameof(VersionHistory.ContentId)] = id
        });
    }

    private ViewResult Screen(
        string title, Type component, Dictionary<string, object?>? parameters = null, ScreenAction? action = null,
        bool live = true, bool focus = false, string? subtitle = null)
    {
        ViewData["Title"] = title;
        // Focus: el editor ocupa toda la ventana con su propia barra, como en el prototipo.
        if (focus) ViewData["Focus"] = true;
        if (subtitle is not null) ViewData["Subtitle"] = subtitle;
        return View("Pantalla", new AdminScreen(component, parameters ?? [], action, live));
    }
}
