using Application.Articles;
using Application.Common;
using Application.Configuration;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.History;
using Application.Interfaces;
using Application.PublicSite;
using Application.Security;
using Application.Services;
using Domain.Exceptions;
using Domain.Entities;
using Infrastructure.Security;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using Moq;

namespace ContenidoBloques.Tests;

public class ContentServiceTests
{
    private static ContentBodySanitizer Sanitizer() =>
        new(
            new GanssHtmlSanitizer(),
            Options.Create(new ContentSecurityOptions
            {
                MaxBlocks = 10,
                MaxTextLength = 20_000,
                MaxRichTextHtmlLength = 40_000,
                AllowedImageHosts = ["images.example.com"]
            }));

    private static CreateArticleHandler CreateHandler(FakeArticleRepository repo, int? maxDocuments = null) =>
        new(
            repo,
            new ArticleWriter(
                repo,
                new FakeCategoryRepository(),
                Mock.Of<IAuthorRepository>(),
                Sanitizer(),
                maxDocuments is int max ? Options.Create(new DocumentsOptions { MaxPerArticle = max }) : null),
            Mock.Of<IDomainEventPublisher>(),
            SystemActor(),
            Mock.Of<IAuditTrail>(),
            History(),
            TimeProvider.System);

    private static ContentHistory History() =>
        new(Mock.Of<IContentVersionRepository>(), SystemActor(), TimeProvider.System, NullLogger<ContentHistory>.Instance);

    private static ICurrentActor SystemActor()
    {
        var actor = new Mock<ICurrentActor>();
        actor.Setup(a => a.GetAsync(It.IsAny<CancellationToken>())).Returns(ValueTask.FromResult(Actor.System));
        return actor.Object;
    }

    [Fact]
    public void Un_parrafo_demasiado_largo_se_explica_sin_el_nombre_del_parametro()
    {
        var error = Assert.Throws<DomainValidationException>(() =>
            Sanitizer().Sanitize([new ContentParagraphBlockDto { Text = new string('a', 40_001) }]));

        Assert.StartsWith("Bloque 1: ", error.Message);
        Assert.Contains("40000 caracteres", error.Message);
        Assert.DoesNotContain("Parameter", error.Message);
    }

    [Fact]
    public async Task CreateArticle_SanitizesBodyAndCalculatesDerivedFields()
    {
        var repo = new FakeArticleRepository();
        var handler = CreateHandler(repo);

        var result = (await handler.HandleAsync(new CreateArticleCommand(new ArticleDto
        {
            Title = "Título de prueba",
            Slug = "titulo-de-prueba",
            Summary = "Resumen de prueba con longitud suficiente.",
            Author = "Autora",
            Status = "Publicado",
            Blocks =
            [
                new ContentParagraphBlockDto
                {
                    Text = "<strong>Texto</strong><script>alert(1)</script>"
                }
            ]
        }))).Value;

        Assert.NotNull(repo.Inserted);
        Assert.Equal("Texto", ((Domain.ContentBlocks.ContentParagraphBlock)repo.Inserted!.Blocks[0]).Text.Text);
        Assert.Equal(1, repo.Inserted.ReadingTimeMinutes);
        Assert.False(string.IsNullOrWhiteSpace(repo.Inserted.SearchText));
        Assert.IsType<ContentParagraphBlockDto>(Assert.Single(result.Blocks));
    }

    [Fact]
    public async Task CreateArticle_RejectsMoreDocumentsThanConfigured()
    {
        var repo = new FakeArticleRepository();
        var handler = CreateHandler(repo, maxDocuments: 1);

        await Assert.ThrowsAsync<Domain.Exceptions.DomainValidationException>(() =>
            handler.HandleAsync(new CreateArticleCommand(new ArticleDto
            {
                Title = "Artículo con demasiados documentos",
                Slug = "articulo-con-demasiados-documentos",
                Summary = "Resumen de prueba con longitud suficiente.",
                Author = "Autora",
                Status = "Borrador",
                DocumentIds = ["doc-1", "doc-2"],
                Blocks = [new ContentParagraphBlockDto { Text = "Contenido" }]
            })));
    }

    [Fact]
    public async Task CreateArticle_RejectsMoreDocumentBlocksThanConfigured()
    {
        var repo = new FakeArticleRepository();
        var handler = CreateHandler(repo, maxDocuments: 1);

        await Assert.ThrowsAsync<Domain.Exceptions.DomainValidationException>(() =>
            handler.HandleAsync(new CreateArticleCommand(new ArticleDto
            {
                Title = "Artículo con demasiados bloques de documento",
                Slug = "articulo-con-demasiados-bloques-de-documento",
                Summary = "Resumen de prueba con longitud suficiente.",
                Author = "Autora",
                Status = "Borrador",
                Blocks =
                [
                    new ContentParagraphBlockDto { Text = "Contenido" },
                    new ContentDocumentBlockDto { DocumentId = ObjectId.GenerateNewId().ToString() },
                    new ContentDocumentBlockDto { DocumentId = ObjectId.GenerateNewId().ToString() }
                ]
            })));
    }

    private static PageService Pages(FakePageRepository repo) => new(repo, Sanitizer(), History());

    [Fact]
    public async Task PageService_CreateSanitizesBlocksAndRequiresBody()
    {
        var repo = new FakePageRepository();
        var service = Pages(repo);

        await Assert.ThrowsAsync<Domain.Exceptions.DomainValidationException>(() =>
            service.CreateAsync(new PageDto
            {
                Title = "Nosotros",
                Slug = "nosotros"
            }));

        var result = await service.CreateAsync(new PageDto
        {
            Title = "Nosotros",
            Slug = "nosotros",
            Order = 1,
            Blocks = [new ContentParagraphBlockDto { Text = "Contenido" }]
        });

        Assert.NotNull(repo.Inserted);
        Assert.Single(result.Blocks);
        Assert.Equal(1, result.Order);
    }

    [Fact]
    public async Task PageService_ProtegeLasPaginasFijasPeroPermiteEditarlas()
    {
        var repo = new FakePageRepository();
        var service = Pages(repo);
        PageDto Dto(string title, string slug) => new()
        {
            Title = title,
            Slug = slug,
            Blocks = [new ContentParagraphBlockDto { Text = "Contenido" }]
        };

        await service.CreateAsync(Dto("Contacto", "contacto"));

        var edited = await service.UpdateAsync("id", Dto("Escríbenos", "contacto"));
        Assert.Equal("Escríbenos", edited.Title);

        await Assert.ThrowsAsync<Domain.Exceptions.DomainValidationException>(() => service.DeleteAsync("id"));
        await Assert.ThrowsAsync<Domain.Exceptions.DomainValidationException>(
            () => service.UpdateAsync("id", Dto("Escríbenos", "escribenos")));
    }

    private sealed class FakeArticleRepository : IArticleRepository
    {
        public Article? Inserted { get; private set; }

        public Task<bool> SlugExistsAsync(string slug, string? excludeId = null) => Task.FromResult(false);
        public Task InsertAsync(Article article) { Inserted = article; return Task.CompletedTask; }

        public Task<List<Article>> GetPublishedAsync(int skip = 0, int take = 9, ArticleListOrder order = ArticleListOrder.Newest) => throw new NotImplementedException();
        public Task<List<Article>> GetAllPublishedAsync() => throw new NotImplementedException();
        public Task<List<Article>> GetFeaturedAsync(int take = ArticleDisplayLimits.HeroFeaturedLimit) => throw new NotImplementedException();
        public Task<List<Article>> GetByCategoryAsync(string categoryId, int skip = 0, int take = 9, ArticleListOrder order = ArticleListOrder.Newest) => throw new NotImplementedException();
        public Task<long> CountByCategoryAsync(string categoryId) => throw new NotImplementedException();
        public Task<long> CountPublishedAsync() => throw new NotImplementedException();
        public Task<Article?> GetBySlugAsync(string slug) => throw new NotImplementedException();
        public Task<Article?> GetByIdAsync(string id) => throw new NotImplementedException();
        public Task<List<Article>> GetAllAsync(int skip = 0, int take = 50) => throw new NotImplementedException();
        public Task<List<Article>> SearchAsync(string text, int skip = 0, int take = 9) => throw new NotImplementedException();
        public Task<long> CountSearchAsync(string text) => throw new NotImplementedException();
        public Task UpdateAsync(Article article) => throw new NotImplementedException();
        public Task SetFeaturedAsync(string id, bool featured, CancellationToken ct = default) => throw new NotImplementedException();
        public Task DeleteAsync(string id) => throw new NotImplementedException();
        public Task IncrementViewCountAsync(string id) => throw new NotImplementedException();
        public Task<List<Article>> GetRecommendedAsync(string currentArticleId, string? categoryId, int take = 3) => throw new NotImplementedException();
        public Task<List<Article>> GetMostReadAsync(int take = 5) => throw new NotImplementedException();
        public Task<List<Article>> GetMostReadByCategoryAsync(string categoryId, int take) => throw new NotImplementedException();
        public Task<HashSet<string>> GetCategoriesWithPublishedArticlesAsync() => throw new NotImplementedException();
        public Task<List<CategoryArticleSignalDto>> GetPublishedCategorySignalsAsync() => throw new NotImplementedException();
        public Task<(Article? Previous, Article? Next)> GetAdjacentArticlesAsync(string currentArticleId, DateTime? publishedAt) => throw new NotImplementedException();
        public Task<List<Article>> GetScheduledToPublishAsync(DateTime now) => throw new NotImplementedException();
        public Task<bool> IsDocumentReferencedByPublishedArticleAsync(string documentId, CancellationToken ct = default) => Task.FromResult(false);
        public Task<(List<Article> Items, long Total)> GetPublishedByAuthorAsync(string authorId, int skip, int take, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Dictionary<string, long>> CountByAuthorAsync(CancellationToken ct = default, ArticleStatus? status = null) => throw new NotImplementedException();
        public Task RenameAuthorAsync(string authorId, string name, CancellationToken ct = default) => throw new NotImplementedException();
        public Task RemoveImageReferenceAsync(string imageId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task RemoveDocumentReferenceAsync(string documentId, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private sealed class FakeCategoryRepository : ICategoryRepository
    {
        public Task<List<Category>> GetAllAsync() => throw new NotImplementedException();
        public Task<List<Category>> GetMenuCategoriesAsync() => throw new NotImplementedException();
        public Task<Category?> GetByIdAsync(string id) => Task.FromResult<Category?>(null);
        public Task<Category?> GetBySlugAsync(string slug) => throw new NotImplementedException();
        public Task<List<Category>> GetByParentIdAsync(string? parentId) => throw new NotImplementedException();
        public Task InsertAsync(Category category) => throw new NotImplementedException();
        public Task UpdateAsync(Category category) => throw new NotImplementedException();
        public Task DeleteAsync(string id) => throw new NotImplementedException();
        public Task<bool> SlugExistsAsync(string slug, string? excludeId = null) => throw new NotImplementedException();
    }

    private sealed class FakePageRepository : IInformativePageRepository
    {
        public InformativePage? Inserted { get; private set; }

        public Task<bool> SlugExistsAsync(string slug, string? excludeId = null) => Task.FromResult(false);
        public Task InsertAsync(InformativePage page) { Inserted = page; return Task.CompletedTask; }

        public Task<List<InformativePage>> GetAllAsync() => throw new NotImplementedException();
        public Task<List<InformativePage>> GetFooterPagesAsync() => throw new NotImplementedException();
        public Task<InformativePage?> GetBySlugAsync(string slug) => throw new NotImplementedException();
        public Task<InformativePage?> GetByIdAsync(string id) => Task.FromResult(Inserted);
        public Task UpdateAsync(InformativePage page) => Task.CompletedTask;
        public Task DeleteAsync(string id) => throw new NotImplementedException();
    }
}
