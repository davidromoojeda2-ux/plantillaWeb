using Application.Interfaces;
using Application.Media;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Medios;

/// <summary>Persistencia de la biblioteca de medios contra MongoDB (cambio <c>fase-7-biblioteca-medios</c>).</summary>
[Collection(SiteCollection.Name)]
public class PersistenciaDeMediosTests(SiteFactory factory)
{
    private static readonly DateTime LongAgo = new(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private MongoDbContext Context => factory.Services.GetRequiredService<MongoDbContext>();

    private static string NewId() => ObjectId.GenerateNewId().ToString();

    private static ImageMetadata Image(string? articleId = null, string? folder = null)
    {
        folder ??= $"images/2025/03/prueba-{Guid.NewGuid():N}"[..40];
        return new ImageMetadata
        {
            OriginalFileName = $"{Guid.NewGuid():N}.jpg",
            Alt = "Texto escrito por una persona",
            ArticleId = articleId,
            Variants =
            [
                new ImageVariant { Width = 400, Key = $"{folder}-400.webp", PublicUrl = $"/uploads/{folder}-400.webp" },
                new ImageVariant { Width = 800, Key = $"{folder}-800.webp", PublicUrl = $"/uploads/{folder}-800.webp" }
            ]
        };
    }

    [Fact]
    public async Task Filtrar_por_articulo_vinculado_o_sin_vincular_no_lanza_y_separa_bien()
    {
        var linked = Image(articleId: NewId());
        var free = Image();
        await Context.Images.InsertManyAsync([linked, free]);
        try
        {
            using var scope = factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IImageMetadataRepository>();

            var withArticle = await repository.GetPagedAsync(0, 500, articleId: "linked");
            var without = await repository.GetPagedAsync(0, 500, articleId: "none");
            var one = await repository.GetPagedAsync(0, 500, articleId: linked.ArticleId);
            var invalid = await repository.GetPagedAsync(0, 500, articleId: "no-es-un-id");

            Assert.Contains(withArticle, i => i.Id == linked.Id);
            Assert.DoesNotContain(withArticle, i => i.Id == free.Id);
            Assert.Contains(without, i => i.Id == free.Id);
            Assert.DoesNotContain(without, i => i.Id == linked.Id);
            Assert.Contains(one, i => i.Id == linked.Id);
            Assert.Empty(invalid);
            Assert.Equal(withArticle.Count, await repository.CountAsync(articleId: "linked"));
        }
        finally
        {
            await Context.Images.DeleteManyAsync(i => i.Id == linked.Id || i.Id == free.Id);
        }
    }

    [Fact]
    public async Task Quitar_una_imagen_o_un_documento_de_un_articulo_no_cambia_su_fecha_de_actualizacion()
    {
        var imageId = NewId();
        var documentId = NewId();
        var article = new Article
        {
            Id = NewId(), Title = "Artículo de prueba de medios", Slug = $"medios-{Guid.NewGuid():N}",
            ImageIds = [imageId, NewId()], DocumentIds = [documentId], UpdatedAt = LongAgo
        };
        await Context.Articles.InsertOneAsync(article);
        try
        {
            using var scope = factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IArticleRepository>();

            await repository.RemoveImageReferenceAsync(imageId);
            await repository.RemoveDocumentReferenceAsync(documentId);

            var saved = await Context.Articles.Find(a => a.Id == article.Id).FirstAsync();
            Assert.Single(saved.ImageIds);
            Assert.DoesNotContain(imageId, saved.ImageIds);
            Assert.Empty(saved.DocumentIds);
            Assert.Equal(LongAgo, saved.UpdatedAt);
        }
        finally
        {
            await Context.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    [Fact]
    public async Task Editar_los_datos_de_una_imagen_guarda_etiquetas_y_punto_focal_y_lo_quita()
    {
        var image = Image();
        await Context.Images.InsertOneAsync(image);
        try
        {
            using var scope = factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IImageMetadataRepository>();
            var now = new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);

            await repository.UpdateDetailsAsync(image.Id, "nueva.jpg", "Paneles en un tejado", ["solar", "tejado"], new FocalPoint(30, 20), now);
            var saved = await repository.GetByIdAsync(image.Id);
            Assert.Equal(("nueva.jpg", "Paneles en un tejado"), (saved!.OriginalFileName, saved.Alt));
            Assert.Equal(["solar", "tejado"], saved.Tags);
            Assert.Equal(new FocalPoint(30, 20), saved.Focal);
            Assert.Equal(now, saved.UpdatedAt);

            await repository.UpdateDetailsAsync(image.Id, "nueva.jpg", "Paneles en un tejado", [], null, now);
            saved = await repository.GetByIdAsync(image.Id);
            Assert.Null(saved!.Focal);
            Assert.Empty(saved.Tags);
        }
        finally
        {
            await Context.Images.DeleteOneAsync(i => i.Id == image.Id);
        }
    }

    [Fact]
    public async Task Cambiar_la_visibilidad_de_un_documento_conserva_las_etiquetas_si_no_se_indican()
    {
        var document = new DocumentMetadata { DisplayName = "Guía", Tags = ["guía"] };
        await Context.Documents.InsertOneAsync(document);
        try
        {
            using var scope = factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IDocumentRepository>();

            await repository.UpdateDetailsAsync(document.Id, "Guía rápida", null, true, null, LongAgo);
            var saved = await repository.GetByIdAsync(document.Id);

            Assert.Equal(("Guía rápida", true), (saved!.DisplayName, saved.IsPublic));
            Assert.Equal(["guía"], saved.Tags);
            Assert.Equal(LongAgo, saved.UpdatedAt);
        }
        finally
        {
            await Context.Documents.DeleteOneAsync(d => d.Id == document.Id);
        }
    }

    [Fact]
    public async Task El_adaptador_de_uso_encuentra_el_medio_en_articulos_paginas_autores_y_redirecciones()
    {
        var image = Image();
        var author = Author.Create(
            new AuthorProfile("Autora de medios", $"autora-{Guid.NewGuid():N}"[..20], Bio: "Bio.", PhotoUrl: $"https://cdn.example.com/{image.Variants[0].Key}"),
            LongAgo, NewId());
        var article = new Article { Id = NewId(), Title = "Cubierta", Slug = $"c-{Guid.NewGuid():N}", CoverImageUrl = $"/uploads/{image.Variants[1].Key}" };
        var page = new InformativePage
        {
            Id = NewId(), Title = "Página con imagen", Slug = $"p-{Guid.NewGuid():N}",
            Blocks = [new ContentImageBlock { ImageId = image.Id, Alt = PlainText.Create("x") }]
        };
        var redirect = Redirect.Create($"/vieja-{Guid.NewGuid():N}", $"/uploads/{image.Variants[0].Key}", false, LongAgo);
        await Context.Articles.InsertOneAsync(article);
        await Context.Pages.InsertOneAsync(page);
        await Context.Authors.InsertOneAsync(author);
        await Context.Redirects.InsertOneAsync(redirect);
        try
        {
            using var scope = factory.Services.CreateScope();
            var source = scope.ServiceProvider.GetRequiredService<IMediaUsageSource>();

            var uses = MediaUsageIndex.Build(await source.LoadAsync()).ForImage(image);

            Assert.Equal(
                [(MediaOwner.Articulo, MediaPlace.Portada), (MediaOwner.Pagina, MediaPlace.Cuerpo), (MediaOwner.Autor, MediaPlace.Foto), (MediaOwner.Redireccion, MediaPlace.Enlace)],
                uses.Select(u => (u.Owner, u.Place)).ToArray());
        }
        finally
        {
            await Context.Articles.DeleteOneAsync(a => a.Id == article.Id);
            await Context.Pages.DeleteOneAsync(p => p.Id == page.Id);
            await Context.Authors.DeleteOneAsync(a => a.Id == author.Id);
            await Context.Redirects.DeleteOneAsync(r => r.Id == redirect.Id);
        }
    }

    [Fact]
    public async Task El_historial_cuenta_las_versiones_que_mencionan_un_medio_aunque_el_articulo_ya_no_lo_use()
    {
        var image = Image();
        var snapshot = new ContentSnapshot { Title = "Antes", CoverImageUrl = $"https://cdn.example.com/{image.Variants[1].Key}" };
        var versions = new[]
        {
            ContentVersion.Create(VersionedContent.Articulo, NewId(), snapshot, "a", false, VersionChange.Edicion, null, "Ana", LongAgo),
            ContentVersion.Create(VersionedContent.Articulo, NewId(), new ContentSnapshot { Title = "Otra", ImageIds = [image.Id] }, "b", false, VersionChange.Edicion, null, "Ana", LongAgo),
            ContentVersion.Create(VersionedContent.Pagina, NewId(), new ContentSnapshot { Title = "Sin imagen" }, "c", false, VersionChange.Edicion, null, "Ana", LongAgo)
        };
        await Context.ContentVersions.InsertManyAsync(versions);
        try
        {
            using var scope = factory.Services.CreateScope();
            var source = scope.ServiceProvider.GetRequiredService<IMediaUsageSource>();

            var counts = await source.CountVersionsAsync([MediaTarget.For(image)]);

            Assert.Equal(2, counts[image.Id]);
        }
        finally
        {
            await Context.ContentVersions.DeleteManyAsync(v => versions.Select(x => x.Id).Contains(v.Id));
        }
    }

    [Fact]
    public async Task Hay_indices_para_quitar_imagenes_de_los_articulos_y_ordenar_la_biblioteca()
    {
        var articles = (await (await Context.Articles.Indexes.ListAsync()).ToListAsync()).Select(i => i["name"].AsString);
        var images = (await (await Context.Images.Indexes.ListAsync()).ToListAsync()).Select(i => i["name"].AsString);

        Assert.Contains("ix_articles_image_ids", articles);
        Assert.Contains("ix_images_uploaded", images);
    }
}
