using Application.Interfaces;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Destacar solo cambia ese campo: ni la fecha de actualización ni las lecturas.</summary>
[Collection(SiteCollection.Name)]
public class ArticleFeaturedTests(SiteFactory factory)
{
    [Fact]
    public async Task Destacar_deja_igual_la_fecha_de_actualizacion_y_las_lecturas()
    {
        var old = new DateTime(2025, 1, 10, 8, 0, 0, DateTimeKind.Utc);
        var article = new Article
        {
            Slug = $"destacar-{Guid.NewGuid():N}",
            Title = "Artículo para destacar",
            Summary = "Resumen",
            Blocks = [new ContentParagraphBlock { Text = RichText.Create("Texto", "Texto") }]
        };
        article.UpdatedAt = old;
        article.ViewCount = 5;

        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IArticleRepository>();
        var context = scope.ServiceProvider.GetRequiredService<MongoDbContext>();
        await repository.InsertAsync(article);
        try
        {
            await AssertAsync();
        }
        finally
        {
            await repository.DeleteAsync(article.Id);
        }

        async Task AssertAsync()
        {
            await repository.IncrementViewCountAsync(article.Id);

            await repository.SetFeaturedAsync(article.Id, true);
            var stored = await context.Articles.Find(a => a.Id == article.Id).FirstAsync();

            Assert.True(stored.Featured);
            Assert.Equal(old, stored.UpdatedAt);
            Assert.Equal(6, stored.ViewCount);

            await repository.SetFeaturedAsync(article.Id, false);
            stored = await context.Articles.Find(a => a.Id == article.Id).FirstAsync();

            Assert.False(stored.Featured);
            Assert.Equal(old, stored.UpdatedAt);
        }
    }
}
