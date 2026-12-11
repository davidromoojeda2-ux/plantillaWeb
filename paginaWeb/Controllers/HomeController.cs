using Application.Common;
using Application.DTOs;
using Application.PublicSite;
using Domain.Content;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using paginaWeb.Models;
using paginaWeb.Models.Article;
using paginaWeb.Models.Home;
using paginaWeb.Models.Info;
using paginaWeb.PublicSite;
using System.Diagnostics;

namespace paginaWeb.Controllers;

/// <summary>
/// Páginas públicas de contenido. Cada acción llama a un caso de uso y solo decide entre vista,
/// 404 o redirección (plan, sección 4.1).
/// </summary>
public class HomeController(
    IQueryHandler<GetHomePageQuery, HomePageData> homePage,
    IQueryHandler<GetArticlePageQuery, ArticlePageData> articlePage,
    IQueryHandler<GetInfoPageQuery, InfoPageData> infoPage,
    ICommandHandler<SubmitCommentCommand, Unit> submitComment) : Controller
{
    [HttpGet("")]
    [OutputCache(PolicyName = PublicOutputCache.ListadoDeArticulos)]
    public async Task<IActionResult> Index(CancellationToken ct = default)
    {
        var data = (await homePage.HandleAsync(new GetHomePageQuery(), ct)).Value;

        var model = HomePageViewModelFactory.Create(
            data.Recent,
            data.Featured,
            data.Categories,
            data.Images,
            slug => Url.Action(nameof(Articulo), "Home", new { slug }) ?? "#",
            Url.Action("Index", "Publicaciones"),
            mostRead: data.MostRead,
            articleCounts: data.ArticleCounts);

        return View(model);
    }

    /// <summary>Sin caché de salida: cada visita suma una lectura y el formulario lleva token antiforgery.</summary>
    [HttpGet("articulos/{slug}")]
    public async Task<IActionResult> Articulo(string slug, CancellationToken ct = default)
    {
        var result = await articlePage.HandleAsync(new GetArticlePageQuery(slug), ct);
        return result.IsSuccess ? View(new ArticlePageViewModel(result.Value)) : NotFound();
    }

    [HttpPost("articulos/comentar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Comentar(CommentSubmissionDto model, string articleSlug, CancellationToken ct = default)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        var result = await submitComment.HandleAsync(new SubmitCommentCommand(model, ip), ct);

        if (result.IsSuccess)
            TempData["CommentSuccess"] = "¡Gracias por tu comentario! Se ha recibido con éxito y será visible tan pronto sea aprobado por nuestro equipo de moderación.";
        else
            TempData["CommentError"] = "Por favor verifica los campos del comentario.";

        return RedirectToAction(nameof(Articulo), new { slug = articleSlug });
    }

    [HttpGet("buscar")]
    public IActionResult Buscar(string? q, int page = 1)
        => RedirectToAction("Index", "Publicaciones", new { q, page });

    [HttpGet("info/{slug}")]
    [OutputCache(PolicyName = PublicOutputCache.PaginaPublica)]
    public async Task<IActionResult> Info(string slug, CancellationToken ct = default)
    {
        if (FixedPages.IsFixed(slug))
            return RedirectPermanent(FixedPages.PublicPath(slug));

        var result = await infoPage.HandleAsync(new GetInfoPageQuery(slug), ct);
        return result.IsSuccess ? View(InfoPageViewModel.From(result.Value)) : NotFound();
    }

    /// <summary>Página «Quiénes somos»: propósito del portal, equipo editorial y financiación.</summary>
    [HttpGet("quienes-somos")]
    [OutputCache(PolicyName = PublicOutputCache.PaginaPublica)]
    public Task<IActionResult> QuienesSomos(CancellationToken ct = default) => PaginaFija(FixedPages.QuienesSomos, ct);

    /// <summary>Página de contacto con el correo del titular.</summary>
    [HttpGet("contacto")]
    [OutputCache(PolicyName = PublicOutputCache.PaginaPublica)]
    public Task<IActionResult> Contacto(CancellationToken ct = default) => PaginaFija(FixedPages.Contacto, ct);

    /// <summary>Página con dirección propia cuyo contenido se edita en el admin.</summary>
    private async Task<IActionResult> PaginaFija(string slug, CancellationToken ct)
    {
        var result = await infoPage.HandleAsync(new GetInfoPageQuery(slug), ct);
        return result.IsSuccess ? View(nameof(PaginaFija), InfoPageViewModel.From(result.Value)) : NotFound();
    }

    /// <summary>
    /// Página de error usada por <c>UseExceptionHandler("/Home/Error")</c>.
    /// Sin esta acción el manejador respondía 404 y ocultaba la excepción original.
    /// El manejador repite la petición con su método original: sin restricción de método, un POST que falla
    /// también acaba en 500 y no en 405. Sin antiforgery: es la respuesta a un fallo, no una acción.
    /// </summary>
    [AcceptVerbs("GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS")]
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
