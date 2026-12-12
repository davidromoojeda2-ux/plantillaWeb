using System.Text.Json;
using Application.Common;
using Application.DTOs;
using Application.Media;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using paginaWeb.Components.Admin.Media;

namespace Web.IntegrationTests.Admin;

/// <summary>Lo que el selector de medios le pasa a la subida (cambio <c>fase-7-formularios-blazor</c>).</summary>
public class MediaPickerTests
{
    private const string ArticleId = "a00000000000000000000001";

    private static Task<FormHarness<MediaPicker>> StartAsync(params ImageLibraryItem[] images) => FormHarness<MediaPicker>.StartAsync(services =>
    {
        services.AddSingleton<MediaModule>();
        services.AddSingleton<IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>>>(
            new QueryDouble<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>>(_ => Result.Success<IReadOnlyList<ImageLibraryItem>>(images)));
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

    // ── Cerrar con una subida en curso ────────────────────────────────────

    /// <summary>Abre el selector con un archivo en cola y lo pone a subir; devuelve lo necesario para cerrarlo.</summary>
    private static async Task<(FormHarness<MediaPicker> Picker, MediaUploader Uploader, Task<ImageMetadataResponseDto?> Pick)> UploadingAsync(
        params ImageLibraryItem[] images)
    {
        var picker = await StartAsync(images);
        var pick = picker.Component.PickImageAsync(images.FirstOrDefault()?.Image.Id, null);
        await picker.UntilAsync(() => picker.Js.Module.Of("mountUploader").Any(), "la subida se monta");
        var uploader = ((DotNetObjectReference<MediaUploader>)picker.Js.Module.Of("mountUploader").Single().Args[2]!).Value;

        await picker.RunAsync(() => uploader.OnQueued([new MediaUploader.QueuedFile("f1", "a.png", 10, null)]));
        await picker.ClickTextAsync("Subir 1 archivo");
        return (picker, uploader, pick);
    }

    [Fact]
    public async Task Cancelar_con_una_subida_en_curso_avisa_dentro_de_la_ventana_y_no_cierra()
    {
        var (picker, _, pick) = await UploadingAsync();

        await picker.ClickTextAsync("Cancelar");

        Assert.False(pick.IsCompleted);
        Assert.Contains("Hay archivos subiéndose. Si cierras, los que faltan no se subirán.", picker.Text("[role=alert]"));
        Assert.True(picker.Has("dialog"));
        Assert.Contains(picker.Js.RuntimeCalls, call => call.EndsWith("domWrapper.focus", StringComparison.Ordinal)); // el foco va a «Seguir»
    }

    [Fact]
    public async Task Seguir_deja_la_ventana_abierta_y_quita_el_aviso()
    {
        var (picker, _, pick) = await UploadingAsync();
        await picker.ClickTextAsync("Cancelar");

        await picker.ClickTextAsync("Seguir");

        Assert.False(pick.IsCompleted);
        Assert.False(picker.Has("[role=alert]"));
    }

    [Fact]
    public async Task Cerrar_igualmente_cierra_y_devuelve_cancelado()
    {
        var (picker, _, pick) = await UploadingAsync();
        await picker.ClickTextAsync("Cancelar");

        await picker.ClickTextAsync("Cerrar igualmente");

        Assert.Null(await pick);
        Assert.False(picker.Has("dialog"));
    }

    [Fact]
    public async Task Usar_la_imagen_con_una_subida_en_curso_avisa_y_cerrar_igualmente_la_devuelve()
    {
        var chosen = new ImageMetadataResponseDto { Id = "b00000000000000000000001", OriginalFileName = "tejado.png" };
        var (picker, _, pick) = await UploadingAsync(new ImageLibraryItem(chosen, [], MissingAlt: true));

        await picker.ClickTextAsync("Usar esta imagen");
        Assert.False(pick.IsCompleted);
        await picker.ClickTextAsync("Cerrar igualmente");

        Assert.Same(chosen, await pick);
    }

    [Fact]
    public async Task Al_terminar_la_subida_cancelar_cierra_a_la_primera()
    {
        var (picker, uploader, pick) = await UploadingAsync();
        await picker.RunAsync(() => uploader.QueueFinished([new MediaUploader.UploadResult("f1", null, "Ya existe.")]));

        await picker.ClickTextAsync("Cancelar");

        Assert.Null(await pick);
        Assert.False(picker.Has("dialog"));
    }

    // ── Qué se puede elegir ───────────────────────────────────────────────

    private static ImageLibraryItem Item(string id, string file, string? articleId = null) =>
        new(new ImageMetadataResponseDto { Id = id, OriginalFileName = file, ArticleId = articleId }, [], false);

    [Fact]
    public async Task Una_imagen_elegida_que_ya_no_existe_no_cuenta_como_elegida()
    {
        var picker = await StartAsync(Item("b00000000000000000000001", "tejado.png"));

        _ = picker.RunAsync(() => picker.Component.PickImageAsync("b000000000000000000000ff", null));
        await picker.UntilAsync(() => picker.Html().Body!.TextContent.Contains("tejado.png"), "sale la lista");

        var use = picker.Html().QuerySelectorAll("button").Single(b => b.TextContent.Trim() == "Usar esta imagen");
        Assert.True(use.HasAttribute("disabled"));
    }

    [Fact]
    public async Task Las_subidas_desde_el_articulo_se_pueden_ver_aparte()
    {
        var picker = await StartAsync(Item("b00000000000000000000001", "tejado.png"), Item("b00000000000000000000002", "cocina.png", ArticleId));
        _ = picker.RunAsync(() => picker.Component.PickImageAsync(null, ArticleId));
        await picker.UntilAsync(() => picker.Has("#pickerFromArticle"), "sale el filtro");

        await picker.CheckAsync("pickerFromArticle", true);

        var text = picker.Html().Body!.TextContent;
        Assert.Contains("cocina.png", text);
        Assert.DoesNotContain("tejado.png", text);
    }

    [Fact]
    public async Task Sin_subidas_de_este_articulo_no_hay_nada_que_filtrar()
    {
        var picker = await StartAsync(Item("b00000000000000000000001", "tejado.png", "a000000000000000000000ff"));
        _ = picker.RunAsync(() => picker.Component.PickImageAsync(null, ArticleId));
        await picker.UntilAsync(() => picker.Html().Body!.TextContent.Contains("tejado.png"), "sale la lista");

        Assert.False(picker.Has("#pickerFromArticle"));
    }

    // ── Subida con el circuito cortado ────────────────────────────────────

    [Fact]
    public async Task El_resumen_final_pone_al_dia_lo_que_no_llego_y_repetirlo_no_cuenta_dos_veces()
    {
        var (picker, uploader, _) = await UploadingAsync();
        var summary = new[] { new MediaUploader.UploadResult("f1", "m1", null) };

        await picker.RunAsync(() => uploader.QueueFinished(summary)); // el aviso de cada archivo se perdió
        await picker.RunAsync(() => uploader.QueueFinished(summary)); // el navegador lo repite
        await picker.RunAsync(() => uploader.FileUploaded("f1", "m1")); // y el aviso suelto llega tarde

        var html = picker.Html();
        Assert.Equal("Subido.", html.QuerySelector("ul[aria-label='Archivos para subir'] [role=status]")!.TextContent.Trim());
        Assert.DoesNotContain("Subiendo", html.Body!.TextContent);
    }

    [Fact]
    public async Task El_resumen_repetido_mientras_se_atiende_el_primero_avisa_una_sola_vez()
    {
        var uploaded = new List<string>();
        var finished = 0;
        var reload = new TaskCompletionSource(); // quien contiene la subida tarda en recargar: el navegador repite el aviso
        var harness = await FormHarness<MediaUploader>.StartAsync(
            services => services.AddSingleton<MediaModule>(),
            new()
            {
                [nameof(MediaUploader.OnUploaded)] = EventCallback.Factory.Create<string>(this, uploaded.Add),
                [nameof(MediaUploader.OnFinished)] = EventCallback.Factory.Create(this, () => { finished++; return reload.Task; })
            });
        var uploader = harness.Component;
        await harness.RunAsync(() => uploader.OnQueued([new MediaUploader.QueuedFile("f1", "a.png", 10, null)]));
        await harness.ClickTextAsync("Subir 1 archivo");
        MediaUploader.UploadResult[] summary = [new("f1", "m1", null)];

        var first = harness.RunAsync(() => uploader.QueueFinished(summary));
        var repeated = harness.RunAsync(() => uploader.QueueFinished(summary));
        await harness.RunAsync(() => uploader.OnProgress("f1", 40)); // y un avance que llega tarde
        reload.SetResult();
        await Task.WhenAll(first, repeated);

        Assert.Equal(["m1"], uploaded);
        Assert.Equal(1, finished);
        Assert.False(harness.Has("[role=progressbar]"));
    }

    [Fact]
    public async Task Un_aviso_repetido_de_archivos_elegidos_no_los_pone_dos_veces_en_la_lista()
    {
        var (picker, uploader, _) = await UploadingAsync();

        await picker.RunAsync(() => uploader.OnQueued([new("f1", "a.png", 10, null), new("f2", "b.png", 10, null)]));

        Assert.Equal(2, picker.Html().QuerySelectorAll("ul[aria-label='Archivos para subir'] > li").Length);
    }

    [Fact]
    public async Task Los_archivos_que_se_añaden_mientras_se_sube_siguen_editables_y_los_de_la_tanda_no()
    {
        var (picker, uploader, _) = await UploadingAsync();

        await picker.RunAsync(() => uploader.OnQueued([new MediaUploader.QueuedFile("f2", "b.png", 10, null)]));

        var html = picker.Html();
        Assert.True(html.QuerySelector("#" + FileField(uploader, "f1", "alt"))!.HasAttribute("disabled"));
        Assert.False(html.QuerySelector("#" + FileField(uploader, "f2", "alt"))!.HasAttribute("disabled"));
    }

    private static string FileField(MediaUploader uploader, string file, string field)
    {
        var id = (string)typeof(MediaUploader).GetField("_id", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(uploader)!;
        return $"{id}-{file}-{field}";
    }
}
