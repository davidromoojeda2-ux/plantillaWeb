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

    [Fact]
    public async Task El_material_de_experiencia_se_guarda_y_una_edicion_que_no_lo_manda_lo_conserva()
    {
        var experience = new Application.DTOs.ExperienceMaterialDto { Situation = "Casa con 4 kWp", Solution = "Se cambió el inversor" };
        var article = _store[(await CreateAsync(Draft() with { Experience = experience })).Value.Id];
        Assert.Equal("Casa con 4 kWp", article.Experience!.Situation);

        await UpdateAsync(article.Id, new AgentDraft(Title: "Título nuevo del artículo"));
        Assert.Equal("Casa con 4 kWp", article.Experience!.Situation);

        await UpdateAsync(article.Id, new AgentDraft(Experience: experience with { Situation = "Casa con 5 kWp" }));
        Assert.Equal("Casa con 5 kWp", article.Experience!.Situation);
        Assert.Equal(ArticleStatus.EnRevision, article.Status);
    }

    [Theory]
    [InlineData(ApiScopes.ContentWrite, true)]
    [InlineData(ApiScopes.ContentRead, false)]
    public async Task Leer_un_articulo_solo_ensena_el_material_a_quien_puede_escribir(string scope, bool visible)
    {
        var experience = new Application.DTOs.ExperienceMaterialDto { Situation = "Casa con 4 kWp", Solution = "Se cambió el inversor" };
        var id = (await CreateAsync(Draft() with { Experience = experience })).Value.Id;
        var actor = new FakeActor(Actor.Agent("a00000000000000000000001", "agente", [scope]));

        var read = await new GetAgentArticleHandler(_articles.Object, actor).HandleAsync(new GetAgentArticleQuery(id));

        Assert.Equal(visible, read.Value.Experience is not null);
    }

    // ─── El permiso de un caso lo confirma una persona (revisión de seguridad) ─

    private static readonly Application.DTOs.ExperienceMaterialDto Reader = new()
    {
        Situation = "Casa con 4 kWp", Solution = "Se cambió el inversor", Origin = "lector"
    };

    private async Task<AgentArticle> ReadAsync(string id) => (await new GetAgentArticleHandler(_articles.Object,
        new FakeActor(Actor.Agent("a00000000000000000000001", "agente", [ApiScopes.ContentWrite]))).HandleAsync(new GetAgentArticleQuery(id))).Value;

    [Fact]
    public async Task Un_agente_no_puede_confirmar_el_permiso_ni_leer_un_caso_que_no_lo_tiene()
    {
        var id = (await CreateAsync(Draft() with { Experience = Reader with { PermissionConfirmed = true } })).Value.Id;
        Assert.False(_store[id].Experience!.PermissionConfirmed);

        await UpdateAsync(id, new AgentDraft(Experience: Reader with { PermissionConfirmed = true }));
        Assert.False(_store[id].Experience!.PermissionConfirmed);

        var read = await ReadAsync(id);
        Assert.Null(read.Experience);
        Assert.Contains("permiso", read.ExperienceNotice);
    }

    [Fact]
    public async Task El_permiso_que_dio_una_persona_se_conserva_si_el_agente_no_cambia_el_caso()
    {
        var id = (await CreateAsync(Draft())).Value.Id;
        _store[id].Experience = Application.Mappers.ExperienceMapper.ToEntity(Reader with { PermissionConfirmed = true });
        Assert.NotNull((await ReadAsync(id)).Experience);

        await UpdateAsync(id, new AgentDraft(Experience: Reader));
        Assert.True(_store[id].Experience!.PermissionConfirmed);

        await UpdateAsync(id, new AgentDraft(Experience: Reader with { Situation = "Otra casa", PermissionConfirmed = true }));
        Assert.False(_store[id].Experience!.PermissionConfirmed);
    }

    [Fact]
    public async Task El_caso_de_un_articulo_que_el_agente_no_puede_editar_no_se_lee()
    {
        var article = await CreatedAsync();
        article.Experience = Application.Mappers.ExperienceMapper.ToEntity(Reader with { PermissionConfirmed = true });
        article.Aprobar("admin", Now);
        article.Publicar(Now);

        Assert.Null((await ReadAsync(article.Id)).Experience);
    }
}
