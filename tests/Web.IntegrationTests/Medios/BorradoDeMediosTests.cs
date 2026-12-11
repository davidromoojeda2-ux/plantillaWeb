using System.Net;
using System.Text.Json;
using Application.Realtime;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using paginaWeb.PublicSite;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Medios;

/// <summary>
/// El borrado y el catálogo de las pantallas actuales usan la misma regla: un medio en uso no se borra
/// (cambio <c>fase-7-biblioteca-medios</c>, requisito «Borrado seguro»).
/// </summary>
[Collection(SiteCollection.Name)]
public class BorradoDeMediosTests(SiteFactory factory)
{
    private static readonly DateTime LongAgo = new(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private MongoDbContext Context => factory.Services.GetRequiredService<MongoDbContext>();

    private static string NewId() => ObjectId.GenerateNewId().ToString();

    private static ImageMetadata Image()
    {
        var folder = $"images/2025/03/borrado-{Guid.NewGuid():N}"[..40];
        return new ImageMetadata
        {
            OriginalFileName = $"{Guid.NewGuid():N}.jpg",
            Alt = "Paneles solares en un tejado",
            Variants = [new ImageVariant { Width = 400, Key = $"{folder}-400.webp", PublicUrl = $"/uploads/{folder}-400.webp" }]
        };
    }

    private static Article Article(string title, string? coverUrl = null, List<string>? imageIds = null, List<string>? documentIds = null) => new()
    {
        Id = NewId(), Title = title, Slug = $"borrado-{Guid.NewGuid():N}", CoverImageUrl = coverUrl,
        ImageIds = imageIds ?? [], DocumentIds = documentIds ?? [], UpdatedAt = LongAgo
    };

    private async Task<(HttpStatusCode Status, JsonElement Body)> PostAsync(HttpClient http, string tokenPage, string path)
    {
        using var response = await http.PostFormAsync(tokenPage, path);
        return (response.StatusCode, JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone());
    }

    [Fact]
    public async Task Una_imagen_en_un_articulo_no_se_borra_desde_la_pantalla_actual_y_el_mensaje_dice_donde_esta()
    {
        var image = Image();
        var article = Article("Guía de paneles", coverUrl: $"https://cdn.example.com/{image.Variants[0].Key}", imageIds: [image.Id]);
        await Context.Images.InsertOneAsync(image);
        await Context.Articles.InsertOneAsync(article);
        try
        {
            using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);

            var (status, body) = await PostAsync(http, "/admin/imagenes", $"/admin/imagenes/eliminar-ajax/{image.Id}");

            Assert.Equal(HttpStatusCode.Conflict, status);
            Assert.False(body.GetProperty("success").GetBoolean());
            Assert.Contains("Guía de paneles", body.GetProperty("message").GetString());
            Assert.Contains("portada", body.GetProperty("message").GetString());
            Assert.True(await Context.Images.Find(i => i.Id == image.Id).AnyAsync());
        }
        finally
        {
            await Context.Images.DeleteOneAsync(i => i.Id == image.Id);
            await Context.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    [Fact]
    public async Task Una_imagen_libre_se_borra_se_quita_de_ImageIds_sin_tocar_la_fecha_y_queda_auditada()
    {
        var image = Image();
        var article = Article("Artículo con galería", imageIds: [image.Id]);
        await Context.Images.InsertOneAsync(image);
        await Context.Articles.InsertOneAsync(article);
        try
        {
            using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);

            var (status, body) = await PostAsync(http, "/admin/imagenes", $"/admin/imagenes/eliminar-ajax/{image.Id}");

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.True(body.GetProperty("success").GetBoolean());
            Assert.False(await Context.Images.Find(i => i.Id == image.Id).AnyAsync());
            var saved = await Context.Articles.Find(a => a.Id == article.Id).FirstAsync();
            Assert.Empty(saved.ImageIds);
            Assert.Equal(LongAgo, saved.UpdatedAt);
            Assert.True(await Context.AuditLog.Find(e => e.Action == AuditAction.ImageDeleted && e.TargetId == image.Id).AnyAsync());
        }
        finally
        {
            await Context.Images.DeleteOneAsync(i => i.Id == image.Id);
            await Context.Articles.DeleteOneAsync(a => a.Id == article.Id);
            await Context.AuditLog.DeleteManyAsync(e => e.TargetId == image.Id);
        }
    }

    [Fact]
    public async Task Un_documento_enlazado_desde_una_pagina_no_se_borra_desde_la_pantalla_actual()
    {
        var document = new DocumentMetadata { DisplayName = "Guía enlazada", OriginalFileName = "guia.pdf", Extension = ".pdf", Key = "documents/x.pdf", Storage = "local" };
        var page = new InformativePage
        {
            Id = NewId(), Title = "Recursos", Slug = $"recursos-{Guid.NewGuid():N}",
            Blocks = [new ContentCtaBlock { ButtonText = PlainText.Create("Bajar"), Url = SafeUrl.CreateLinkUrl($"/documentos/descargar/{document.Id}") }]
        };
        await Context.Documents.InsertOneAsync(document);
        await Context.Pages.InsertOneAsync(page);
        try
        {
            using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);

            var (status, body) = await PostAsync(http, "/admin/documentos", $"/admin/documentos/eliminar-ajax/{document.Id}");

            Assert.Equal(HttpStatusCode.Conflict, status);
            Assert.Contains("Recursos", body.GetProperty("message").GetString());
            Assert.True(await Context.Documents.Find(d => d.Id == document.Id).AnyAsync());
        }
        finally
        {
            await Context.Documents.DeleteOneAsync(d => d.Id == document.Id);
            await Context.Pages.DeleteOneAsync(p => p.Id == page.Id);
        }
    }

    [Fact]
    public async Task El_catalogo_JSON_marca_como_usada_la_imagen_del_articulo_mas_antiguo_de_cientos_y_la_de_una_pagina()
    {
        var oldest = Image();
        var inPage = Image();
        var articles = Enumerable.Range(0, 150).Select(i => Article($"Reciente {i}")).ToList();
        articles[^1] = Article("El más antiguo", coverUrl: $"/uploads/{oldest.Variants[0].Key}");
        articles[^1].UpdatedAt = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var page = new InformativePage
        {
            Id = NewId(), Title = "Quiénes somos", Slug = $"qs-{Guid.NewGuid():N}",
            Blocks = [new ContentImageBlock { ImageId = inPage.Id, Alt = PlainText.Create("Equipo") }]
        };
        await Context.Images.InsertManyAsync([oldest, inPage]);
        await Context.Articles.InsertManyAsync(articles);
        await Context.Pages.InsertOneAsync(page);
        try
        {
            using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);

            var json = JsonDocument.Parse(await http.GetStringAsync($"/admin/imagenes/listado?currentArticleId={articles[^1].Id}")).RootElement;
            var byId = json.EnumerateArray().ToDictionary(item => item.GetProperty("id").GetString()!);

            var old = byId[oldest.Id];
            Assert.True(old.GetProperty("isUsed").GetBoolean());
            Assert.Equal(articles[^1].Id, old.GetProperty("usedInArticleId").GetString());
            Assert.Equal("El más antiguo", old.GetProperty("usedInArticleTitle").GetString());
            Assert.True(old.GetProperty("isCurrentArticle").GetBoolean());

            var onPage = byId[inPage.Id];
            Assert.True(onPage.GetProperty("isUsed").GetBoolean());
            Assert.Equal(JsonValueKind.Null, onPage.GetProperty("usedInArticleId").ValueKind);
            Assert.Equal("Quiénes somos", onPage.GetProperty("usedInArticleTitle").GetString());
        }
        finally
        {
            await Context.Images.DeleteManyAsync(i => i.Id == oldest.Id || i.Id == inPage.Id);
            await Context.Articles.DeleteManyAsync(a => articles.Select(x => x.Id).Contains(a.Id));
            await Context.Pages.DeleteOneAsync(p => p.Id == page.Id);
        }
    }

    [Fact]
    public async Task El_aviso_de_cambios_incluye_los_medios_y_vacia_la_cache_publica()
    {
        Assert.Equal(PublicOutputCache.TagPublico, OutputCacheInvalidator.TagFor(CmsModule.Media));

        using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);
        var versions = JsonDocument.Parse(await http.GetStringAsync("/admin/changes")).RootElement;

        Assert.True(versions.TryGetProperty("media", out _));
    }
}
