using Application.Realtime;
using Microsoft.AspNetCore.OutputCaching;

namespace paginaWeb.PublicSite;

/// <summary>
/// Vacía la caché de salida del sitio público cuando el CMS avisa de un cambio. Los artículos solo
/// afectan a los listados; las categorías y las páginas cambian el menú y el pie de todas las páginas.
/// </summary>
public sealed class OutputCacheInvalidator(
    ICmsChangeStream changes,
    IOutputCacheStore store,
    ILogger<OutputCacheInvalidator> logger) : BackgroundService
{
    public static string? TagFor(CmsModule module) => module switch
    {
        CmsModule.Articles => PublicOutputCache.TagArticulos,
        CmsModule.Categories or CmsModule.Pages => PublicOutputCache.TagPublico,
        // El texto alternativo y el punto focal de una imagen se ven en todas las páginas que la usan.
        CmsModule.Media => PublicOutputCache.TagPublico,
        _ => null
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var change in changes.SubscribeAsync(stoppingToken))
            {
                var tag = TagFor(change.Module);
                if (tag is null) continue;

                await store.EvictByTagAsync(tag, stoppingToken);
                logger.LogDebug("Caché de salida vaciada ({Tag}) por un cambio de {Module}.", tag, change.Module);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
