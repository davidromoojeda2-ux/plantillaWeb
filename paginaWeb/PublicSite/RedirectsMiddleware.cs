using Application.Common;
using Application.Redirects;

namespace paginaWeb.PublicSite;

/// <summary>
/// Convierte en 301 los 404 de direcciones antiguas. Solo consulta cuando la respuesta ya iba a ser 404:
/// el contenido existente manda y las páginas normales no pagan nada.
/// </summary>
public static class RedirectsMiddleware
{
    public static void UseContentRedirects(this WebApplication app) =>
        app.Use(async (context, next) =>
        {
            await next(context);

            var request = context.Request;
            if (context.Response is not { StatusCode: StatusCodes.Status404NotFound, HasStarted: false }
                || !(HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)))
                return;

            var follow = context.RequestServices.GetRequiredService<ICommandHandler<FollowRedirectCommand, string?>>();
            var target = await follow.HandleAsync(new FollowRedirectCommand(request.Path.Value), context.RequestAborted);
            if (target is not { IsSuccess: true, Value: { } path }) return;

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
            context.Response.Headers.Location = new PathString(path).ToUriComponent() + request.QueryString.ToUriComponent();
            // Sin límite, el navegador recordaría un 301 equivocado para siempre.
            context.Response.Headers.CacheControl = "public, max-age=86400";
        });
}
