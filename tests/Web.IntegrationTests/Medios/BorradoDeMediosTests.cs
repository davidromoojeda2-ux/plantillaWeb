using System.Text.Json;
using Application.Common;
using Application.Media;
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
/// El borrado y el selector usan la misma regla: un medio en uso no se borra
/// (cambio <c>fase-7-biblioteca-medios</c>, requisito «Borrado seguro»). Se prueba con los casos de uso y la base real;
/// antes pasaba por los puntos JSON de las ventanas de medios, que retira <c>fase-7-formularios-blazor</c>.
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

    private async Task<MediaDeleteResult> DeleteAsync(MediaKind kind, string id)
    {
        using var scope = factory.CreateSystemScope();
        var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>>>()
            .HandleAsync(new DeleteMediaCommand(kind, [id]));
        return Assert.Single(result.Value);
    }

    [Fact]
    public async Task Una_imagen_en_un_articulo_no_se_borra_y_se_dice_donde_esta_con_la_base_real()
    {
        var image = Image();
        var article = Article("Guía de paneles", coverUrl: $"https://cdn.example.com/{image.Variants[0].Key}", imageIds: [image.Id]);
        await Context.Images.InsertOneAsync(image);
        await Context.Articles.InsertOneAsync(article);
        try
        {
            var result = await DeleteAsync(MediaKind.Image, image.Id);

            Assert.Equal(MediaDeleteStatus.InUse, result.Status);
            var places = MediaUseText.Describe(result.Uses);
            Assert.Contains("Guía de paneles", places);
            Assert.Contains("portada", places);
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
            var result = await DeleteAsync(MediaKind.Image, image.Id);

            Assert.True(result.Deleted);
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
    public async Task Un_documento_enlazado_desde_una_pagina_no_se_borra_con_la_base_real()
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
            var result = await DeleteAsync(MediaKind.Document, document.Id);

            Assert.Equal(MediaDeleteStatus.InUse, result.Status);
            Assert.Contains("Recursos", MediaUseText.Describe(result.Uses));
            Assert.True(await Context.Documents.Find(d => d.Id == document.Id).AnyAsync());
        }
        finally
        {
            await Context.Documents.DeleteOneAsync(d => d.Id == document.Id);
            await Context.Pages.DeleteOneAsync(p => p.Id == page.Id);
        }
    }

    [Fact]
    public async Task El_selector_marca_como_usada_la_imagen_del_articulo_mas_antiguo_de_cientos_y_la_de_una_pagina()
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
            using var scope = factory.CreateSystemScope();
            var found = (await scope.ServiceProvider.GetRequiredService<IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>>>()
                .HandleAsync(new SearchImagesQuery())).Value;
            var byId = found.ToDictionary(item => item.Image.Id);

            var old = Assert.Single(byId[oldest.Id].Uses);
            Assert.Equal((MediaOwner.Articulo, articles[^1].Id, "El más antiguo"), (old.Owner, old.OwnerId, old.Title));

            var onPage = Assert.Single(byId[inPage.Id].Uses);
            Assert.Equal((MediaOwner.Pagina, page.Id, "Quiénes somos"), (onPage.Owner, onPage.OwnerId, onPage.Title));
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
