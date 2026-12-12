using Application.Agents;
using Application.Articles;
using Application.Common;
using Application.Configuration;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Security;
using Application.Services;
using Domain.Entities;
using Domain.Events;
using Microsoft.Extensions.Options;
using Moq;

namespace CasosDeUso.Tests.Agentes;

public class AgentDraftTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);
    private const string CategoryId = "c00000000000000000000001";

    private readonly Dictionary<string, Article> _store = [];
    private readonly Mock<IArticleRepository> _articles = new();
    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<IImageService> _images = new();
    private readonly Mock<IDomainEventPublisher> _events = new();
    private readonly FixedClock _clock = new(Now);
    private readonly InMemoryVersions _versions = new();

    public AgentDraftTests()
    {
        _articles.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync((string id) => _store.GetValueOrDefault(id));
        _articles.Setup(r => r.InsertAsync(It.IsAny<Article>())).Callback((Article a) => _store[a.Id] = a).Returns(Task.CompletedTask);
        var category = new Category { Id = CategoryId, Name = "Energía solar", Slug = "energia-solar" };
        _categories.Setup(r => r.GetBySlugAsync("energia-solar")).ReturnsAsync(category);
        _categories.Setup(r => r.GetByIdAsync(CategoryId)).ReturnsAsync(category);
    }

    private ArticleWriter Writer()
    {
        var html = new Mock<IHtmlSanitizer>();
        html.Setup(h => h.Sanitize(It.IsAny<string?>())).Returns((string? s) => s ?? string.Empty);
        html.Setup(h => h.ToPlainText(It.IsAny<string?>())).Returns((string? s) => s ?? string.Empty);
        return new ArticleWriter(_articles.Object, _categories.Object, Mock.Of<IAuthorRepository>(),
            new ContentBodySanitizer(html.Object, Options.Create(new ContentSecurityOptions())));
    }

    private Task<Result<AgentArticle>> CreateAsync(AgentDraft draft) =>
        new CreateAgentDraftHandler(
            new CreateArticleHandler(_articles.Object, Writer(), _events.Object, FakeActor.System, Mock.Of<IAuditTrail>(), FakeHistory.Create(_versions), _clock),
            new Application.Authors.EditorialSignature(Mock.Of<IAuthorRepository>()), _categories.Object, _images.Object)
            .HandleAsync(new CreateAgentDraftCommand(draft));

    private Task<Result<AgentArticle>> UpdateAsync(string id, AgentDraft draft) =>
        new DomainExceptionCommandDecorator<UpdateAgentDraftCommand, AgentArticle>(new UpdateAgentDraftHandler(
            _articles.Object, Writer(), _categories.Object, _images.Object, _events.Object, Mock.Of<IAuditTrail>(), FakeHistory.Create(_versions), _clock))
            .HandleAsync(new UpdateAgentDraftCommand(id, draft));

    private static AgentDraft Draft() => new(
        "Baterías para tu casa", "Qué mirar antes de añadir una batería a tu instalación solar.",
        [new ContentParagraphBlockDto { Text = "Texto del artículo." }], "energia-solar");

    private async Task<Article> CreatedAsync() => _store[(await CreateAsync(Draft())).Value.Id];

    [Fact]
    public async Task Un_borrador_nuevo_queda_en_revision_como_contenido_de_IA()
    {
        var article = await CreatedAsync();

        Assert.Equal(ArticleStatus.EnRevision, article.Status);
        Assert.Equal(ArticleOrigin.Ia, article.Origin);
        Assert.Equal("baterias-para-tu-casa", article.Slug);
        Assert.Equal(CategoryId, article.CategoryId);
        Assert.NotEmpty(article.Author);
    }

    [Fact]
    public async Task Los_datos_que_no_valen_se_rechazan_sin_guardar()
    {
        Assert.True((await CreateAsync(Draft() with { Summary = "Corto" })).IsFailure);
        Assert.True((await CreateAsync(Draft() with { Blocks = [] })).IsFailure);
        Assert.True((await CreateAsync(Draft() with { Category = "no-existe" })).IsFailure);
        Assert.True((await CreateAsync(Draft() with { CoverImageId = "f00000000000000000000001" })).IsFailure);
        Assert.Empty(_store);
    }

    [Fact]
    public async Task Editar_solo_cambia_lo_enviado_y_anula_la_aprobacion()
    {
        var article = await CreatedAsync();
        article.Aprobar("admin", Now);
        article.PasarABorrador(Now);

        var result = await UpdateAsync(article.Id, new AgentDraft(Title: "Título nuevo del artículo"));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal("Título nuevo del artículo", article.Title);
        Assert.Equal("baterias-para-tu-casa", article.Slug);
        Assert.Single(article.Blocks);
        Assert.Equal(ArticleStatus.EnRevision, article.Status);
        Assert.Null(article.ReviewedBy);
        Assert.Null(article.ReviewedAt);
        _articles.Verify(r => r.UpdateAsync(article), Times.Once);
    }

    [Fact]
    public async Task Un_articulo_publicado_no_se_toca()
    {
        var article = await CreatedAsync();
        article.Aprobar("admin", Now);
        article.Publicar(Now);

        var result = await UpdateAsync(article.Id, new AgentDraft(Title: "Título nuevo del artículo"));

        Assert.True(result.IsFailure);
        Assert.Equal(ArticleStatus.Publicado, article.Status);
        Assert.Equal("Baterías para tu casa", article.Title);
        _articles.Verify(r => r.UpdateAsync(It.IsAny<Article>()), Times.Never);
    }

    [Fact]
    public async Task El_slug_de_un_articulo_que_estuvo_publicado_no_cambia()
    {
        var article = await CreatedAsync();
        article.Aprobar("admin", Now);
        article.Publicar(Now);
        article.PasarABorrador(Now);

        var result = await UpdateAsync(article.Id, new AgentDraft(Slug: "otro-slug"));

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        _articles.Verify(r => r.UpdateAsync(It.IsAny<Article>()), Times.Never);
    }
}
