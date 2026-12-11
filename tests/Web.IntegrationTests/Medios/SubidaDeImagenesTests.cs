using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using AngleSharp.Html.Parser;
using Application.Common;
using Application.Interfaces;
using Application.Media;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using paginaWeb.Areas.Admin.Controllers;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Medios;

/// <summary>Subida de imágenes: límite, texto alternativo, token y sin guardar artículos (cambio <c>fase-7-biblioteca-medios</c>).</summary>
[Collection(SiteCollection.Name)]
public class SubidaDeImagenesTests(SiteFactory factory)
{
    private static readonly DateTime LongAgo = new(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    private MongoDbContext Context => factory.Services.GetRequiredService<MongoDbContext>();

    private readonly List<string> _created = [];

    private static string NewName() => $"subida-{Guid.NewGuid():N}.png";

    private static async Task<string> TokenAsync(HttpClient http)
    {
        using var page = new HtmlParser().ParseDocument(await http.GetStringAsync("/admin/articulos/nuevo"));
        return page.QuerySelector("input[name='__RequestVerificationToken']")!.GetAttribute("value")!;
    }

    private static MultipartFormDataContent Form(byte[] bytes, string fileName, params (string Name, string Value)[] fields)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", fileName);
        foreach (var (name, value) in fields) form.Add(new StringContent(value), name);
        return form;
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> PostAsync(
        HttpClient http, string path, MultipartFormDataContent form, bool withToken = true)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = form };
        if (withToken) request.Headers.Add("RequestVerificationToken", await TokenAsync(http));
        using var response = await http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        var body = text.StartsWith('{') ? JsonDocument.Parse(text).RootElement.Clone() : default;
        if (response.IsSuccessStatusCode && body.ValueKind == JsonValueKind.Object)
        {
            if (body.TryGetProperty("id", out var id)) _created.Add(id.GetString()!);
            if (body.TryGetProperty("image", out var image)) _created.Add(image.GetProperty("id").GetString()!);
        }

        return (response.StatusCode, body);
    }

    private async Task CleanUpAsync()
    {
        if (_created.Count == 0) return;
        using var scope = factory.CreateSystemScope();
        await scope.ServiceProvider.GetRequiredService<ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>>>()
            .HandleAsync(new DeleteMediaCommand(MediaKind.Image, _created));
    }

    [Fact]
    public async Task Subir_desde_el_editor_deja_el_texto_alternativo_vacio_y_no_guarda_el_articulo()
    {
        var article = new Article { Id = ObjectId.GenerateNewId().ToString(), Title = "Artículo abierto", Slug = $"abierto-{Guid.NewGuid():N}", UpdatedAt = LongAgo };
        await Context.Articles.InsertOneAsync(article);
        try
        {
            using var http = await AdminClient.SignInAsync(factory, AdminRole.Autor);

            var (status, body) = await PostAsync(http, "/admin/articulos/upload-inline", Form(Png, NewName(), ("articleId", article.Id)));

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(string.Empty, body.GetProperty("alt").GetString());
            var image = await Context.Images.Find(i => i.Id == body.GetProperty("id").GetString()).FirstAsync();
            Assert.Equal(string.Empty, image.Alt);
            Assert.Equal(article.Id, image.ArticleId);
            var saved = await Context.Articles.Find(a => a.Id == article.Id).FirstAsync();
            Assert.Equal(LongAgo, saved.UpdatedAt);
            Assert.Empty(saved.ImageIds);
            Assert.False(await Context.ContentVersions.Find(v => v.ContentId == article.Id).AnyAsync());
        }
        finally
        {
            await CleanUpAsync();
            await Context.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    [Fact]
    public async Task Subir_desde_la_ventana_con_un_articulo_abierto_no_lo_guarda_ni_rellena_el_texto_alternativo()
    {
        var article = new Article { Id = ObjectId.GenerateNewId().ToString(), Title = "Artículo con ventana", Slug = $"ventana-{Guid.NewGuid():N}", UpdatedAt = LongAgo };
        await Context.Articles.InsertOneAsync(article);
        try
        {
            using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);

            // setAsCover ya no hace nada en el servidor: la portada se pone en pantalla y se guarda con el formulario.
            var (status, body) = await PostAsync(http, "/admin/imagenes/subir-ajax",
                Form(Png, NewName(), ("articleId", article.Id), ("setAsCover", "true")));

            Assert.Equal(HttpStatusCode.OK, status);
            var image = body.GetProperty("image");
            Assert.Equal(string.Empty, image.GetProperty("alt").GetString());
            Assert.False(string.IsNullOrEmpty(image.GetProperty("url").GetString()));
            var saved = await Context.Articles.Find(a => a.Id == article.Id).FirstAsync();
            Assert.Equal(LongAgo, saved.UpdatedAt);
            Assert.Null(saved.CoverImageId);
            Assert.Empty(saved.ImageIds);
        }
        finally
        {
            await CleanUpAsync();
            await Context.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    [Fact]
    public async Task Subir_con_un_alt_escrito_lo_conserva_y_sin_alt_aparece_en_el_filtro_de_sin_texto_alternativo()
    {
        using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);

        var (_, withAlt) = await PostAsync(http, "/admin/imagenes/subir-ajax", Form(Png, NewName(), ("alt", "Un tejado con paneles")));
        var (_, without) = await PostAsync(http, "/admin/imagenes/subir-ajax", Form(Png, NewName()));
        try
        {
            using var scope = factory.CreateSystemScope();
            var library = await scope.ServiceProvider.GetRequiredService<IQueryHandler<GetImageLibraryQuery, MediaPage<ImageLibraryItem>>>()
                .HandleAsync(new GetImageLibraryQuery(new ImageLibraryFilter(MissingAlt: true)));

            var missing = library.Value.Items.Select(i => i.Image.Id).ToList();
            Assert.Equal("Un tejado con paneles", withAlt.GetProperty("image").GetProperty("alt").GetString());
            Assert.Contains(without.GetProperty("image").GetProperty("id").GetString(), missing);
            Assert.DoesNotContain(withAlt.GetProperty("image").GetProperty("id").GetString(), missing);
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    private int FilesNamed(string stem)
    {
        using var scope = factory.Services.CreateScope();
        var root = scope.ServiceProvider.GetRequiredService<Infrastructure.Storage.LocalStorage>().BasePath;
        return Directory.Exists(root) ? Directory.EnumerateFiles(root, $"*{stem}*", SearchOption.AllDirectories).Count() : 0;
    }

    [Fact]
    public async Task Un_id_de_articulo_no_valido_se_rechaza_con_un_mensaje_claro_y_sin_dejar_archivos()
    {
        using var http = await AdminClient.SignInAsync(factory, AdminRole.Autor);
        var stem = $"subida-{Guid.NewGuid():N}";

        var (ajax, ajaxBody) = await PostAsync(http, "/admin/imagenes/subir-ajax", Form(Png, $"{stem}.png", ("articleId", "no-es-un-id")));
        var (inline, inlineBody) = await PostAsync(http, "/admin/articulos/upload-inline", Form(Png, $"{stem}-b.png", ("articleId", "no-es-un-id")));

        Assert.Equal(HttpStatusCode.BadRequest, ajax);
        Assert.Equal(HttpStatusCode.BadRequest, inline);
        Assert.DoesNotContain("serializ", ajaxBody.GetProperty("message").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.False(string.IsNullOrWhiteSpace(inlineBody.GetProperty("error").GetString()));
        Assert.Equal(0, FilesNamed(stem));
    }

    public class FailingInsert : System.Reflection.DispatchProxy
    {
        public IImageMetadataRepository Target { get; set; } = null!;

        protected override object? Invoke(System.Reflection.MethodInfo? method, object?[]? args) =>
            method!.Name == nameof(IImageMetadataRepository.InsertAsync)
                ? throw new IOException("MongoDB no responde")
                : method.Invoke(Target, args);
    }

    [Fact]
    public async Task Si_falla_guardar_los_metadatos_se_borran_las_variantes_ya_subidas()
    {
        using var scope = factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var repository = System.Reflection.DispatchProxy.Create<IImageMetadataRepository, FailingInsert>();
        ((FailingInsert)(object)repository).Target = sp.GetRequiredService<IImageMetadataRepository>();
        var service = new Infrastructure.Storage.ImageService(
            sp.GetRequiredService<Infrastructure.Storage.S3Storage>(),
            sp.GetRequiredService<Infrastructure.Storage.LocalStorage>(),
            repository,
            sp.GetRequiredService<IImageProcessor>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Infrastructure.Storage.ImageService>>());
        var stem = $"subida-{Guid.NewGuid():N}";

        await Assert.ThrowsAsync<IOException>(() => service.ProcessAndStoreAsync($"{stem}.png", new MemoryStream(Png), "Un texto"));

        Assert.Equal(0, FilesNamed(stem));
    }

    public class FailingUpload : System.Reflection.DispatchProxy
    {
        protected override object? Invoke(System.Reflection.MethodInfo? method, object?[]? args) =>
            throw new TimeoutException("A timeout occurred after 30000ms selecting a server: mongodb://interno:27017");
    }

    [Fact]
    public async Task Un_fallo_inesperado_al_subir_no_enseña_el_detalle_interno()
    {
        var controller = new ImagenesController(
            System.Reflection.DispatchProxy.Create<IImageService, FailingUpload>(), null!, null!, null!,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<ImagenesController>.Instance);

        var response = await controller.UploadAjax(new FormFile(new MemoryStream(Png), 0, Png.Length, "file", "a.png"), null, null, null);

        var body = JsonSerializer.Serialize(Assert.IsType<BadRequestObjectResult>(response).Value);
        Assert.Contains("Error inesperado al procesar la imagen", body);
        Assert.DoesNotContain("mongodb", body);
    }

    [Fact]
    public async Task El_editor_sin_la_ficha_antifalsificacion_no_sube()
    {
        using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);

        var (status, _) = await PostAsync(http, "/admin/articulos/upload-inline", Form(Png, NewName()), withToken: false);

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task Un_nombre_repetido_responde_con_un_mensaje_claro_en_el_formato_del_editor()
    {
        using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);
        var name = NewName();
        try
        {
            await PostAsync(http, "/admin/articulos/upload-inline", Form(Png, name));

            var (status, body) = await PostAsync(http, "/admin/articulos/upload-inline", Form(Png, name));

            Assert.Equal(HttpStatusCode.BadRequest, status);
            Assert.Contains("Ya existe una imagen", body.GetProperty("error").GetString());
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    [Fact]
    public async Task Un_archivo_que_no_es_una_imagen_responde_con_su_motivo()
    {
        using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);

        var (status, body) = await PostAsync(http, "/admin/articulos/upload-inline", Form("esto no es una imagen"u8.ToArray(), NewName()));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("error").GetString()));
    }

    [Fact]
    public async Task Una_imagen_de_mas_de_20_MB_se_rechaza_en_el_servicio_con_el_motivo()
    {
        using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);
        var tooBig = new byte[(20 * 1024 * 1024) + 1];

        var (editor, editorBody) = await PostAsync(http, "/admin/articulos/upload-inline", Form(tooBig, NewName()));
        var (window, windowBody) = await PostAsync(http, "/admin/imagenes/subir-ajax", Form(tooBig, NewName()));

        Assert.Equal(HttpStatusCode.BadRequest, editor);
        Assert.Contains("tamaño máximo", editorBody.GetProperty("error").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, window);
        Assert.False(windowBody.GetProperty("success").GetBoolean());
        Assert.Contains("20 MB", windowBody.GetProperty("message").GetString());
    }
}
