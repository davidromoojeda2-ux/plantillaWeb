using System.Text.Json;
using Application.Common;
using Application.Media;
using Microsoft.Extensions.DependencyInjection;
using paginaWeb.Components.Admin.Media;

namespace Web.IntegrationTests.Admin;

/// <summary>Lo que el selector de medios le pasa a la subida (cambio <c>fase-7-formularios-blazor</c>).</summary>
public class MediaPickerTests
{
    private const string ArticleId = "a00000000000000000000001";

    private static Task<FormHarness<MediaPicker>> StartAsync() => FormHarness<MediaPicker>.StartAsync(services =>
    {
        services.AddSingleton<MediaModule>();
        services.AddSingleton<IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>>>(
            new QueryDouble<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>>(_ => Result.Success<IReadOnlyList<ImageLibraryItem>>([])));
        services.AddSingleton<IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>>>(
            new QueryDouble<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>>(_ => Result.Success<IReadOnlyList<DocumentLibraryItem>>([])));
    });

    /// <summary>Abre el selector y devuelve las opciones con las que se montó la subida.</summary>
    private static async Task<JsonElement> UploaderOptionsAsync(string? articleId)
    {
        var picker = await StartAsync();
        _ = picker.RunAsync(() => picker.Component.PickImageAsync(null, articleId));
        await picker.UntilAsync(() => picker.Js.Module.Of("mountUploader").Any(), "la subida se monta");

        var options = picker.Js.Module.Of("mountUploader").Single().Args[3];
        picker.Component.Dispose();
        return JsonSerializer.SerializeToElement(options, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }

    [Fact]
    public async Task La_subida_recibe_el_valor_del_articulo_y_no_el_nombre_del_campo()
    {
        var options = await UploaderOptionsAsync(ArticleId);

        Assert.Equal(ArticleId, options.GetProperty("extra").GetProperty("articleId").GetString());
    }

    [Fact]
    public async Task Sin_articulo_la_subida_no_lleva_articleId()
    {
        var options = await UploaderOptionsAsync(null);

        Assert.False(options.GetProperty("extra").TryGetProperty("articleId", out _));
    }
}
