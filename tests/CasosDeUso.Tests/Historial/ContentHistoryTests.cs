using Application.Articles;
using Application.Common;
using Application.Configuration;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.History;
using Application.Interfaces;
using Application.Redirects;
using Application.Security;
using Application.Services;
using Domain.Entities;
using Microsoft.Extensions.Options;
using Moq;

namespace CasosDeUso.Tests.Historial;

/// <summary>Historial de versiones (cambio <c>fase-7-historial</c>).</summary>
public class ContentHistoryTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);
    private const string CategoryId = "c00000000000000000000001";

    private readonly Dictionary<string, Article> _store = [];
    private readonly InMemoryVersions _versions = new();
    private readonly Mock<IArticleRepository> _articles = new();
    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<IAuthorRepository> _authors = new();
    private readonly Mock<IImageService> _images = new();
    private readonly Mock<IDocumentService> _documents = new();
    private readonly Mock<IAuditTrail> _audit = new();
    private readonly FixedClock _clock = new(Now);
    private FakeActor _actor = FakeActor.User(AdminRole.Editor);

    public ContentHistoryTests()
    {
        _articles.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync((string id) => _store.GetValueOrDefault(id));
        _articles.Setup(r => r.InsertAsync(It.IsAny<Article>())).Callback((Article a) => _store[a.Id] = a).Returns(Task.CompletedTask);
        _categories.Setup(r => r.GetByIdAsync(CategoryId)).ReturnsAsync(new Category { Id = CategoryId, Name = "Solar", Slug = "solar" });
        _images.Setup(i => i.GetVariantsDictAsync(It.IsAny<IEnumerable<string>>())).ReturnsAsync([]);
        _documents.Setup(d => d.GetByIdsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
    }

    private ContentHistory History() => FakeHistory.Create(_versions, _actor);

    private ArticleWriter Writer()
    {
        var html = new Mock<IHtmlSanitizer>();
        html.Setup(h => h.Sanitize(It.IsAny<string?>())).Returns((string? s) => s ?? string.Empty);
        html.Setup(h => h.ToPlainText(It.IsAny<string?>())).Returns((string? s) => s ?? string.Empty);
        return new ArticleWriter(_articles.Object, _categories.Object, _authors.Object,
            new ContentBodySanitizer(html.Object, Options.Create(new ContentSecurityOptions())));
    }

    private UpdateArticleHandler Update() => new(
        _articles.Object, Writer(), Mock.Of<IDomainEventPublisher>(), Mock.Of<IRedirectRegistrar>(), _actor, _audit.Object, History(), _clock);

    private static ArticleDto Dto(string text, string status = "Borrador") => new()
    {
        Title = "Placas solares", Slug = "placas", Summary = "Resumen suficientemente largo para la prueba.", Author = "Ana", Status = status, CategoryId = CategoryId,
        Blocks = [new ContentParagraphBlockDto { Text = text }]
    };

    private async Task<string> CreateAsync(string text, AiProposal? ai = null)
    {
        var created = await new CreateArticleHandler(
                _articles.Object, Writer(), Mock.Of<IDomainEventPublisher>(), _actor, _audit.Object, History(), _clock)
            .HandleAsync(new CreateArticleCommand(Dto(text), ai));
        return created.Value.Id;
    }

    private async Task SaveAsync(string id, ArticleDto dto)
    {
        var result = await Update().HandleAsync(new UpdateArticleCommand(id, dto));
        Assert.True(result.IsSuccess, result.Error?.Message);
    }

    private Task<List<ContentVersionInfo>> VersionsAsync(string id) => _versions.GetAllAsync(VersionedContent.Articulo, id);

    private Task<Result<RestoredVersion>> RestoreAsync(string id, int number) => new RestoreVersionHandler(
            new VersionedContentAccess(_articles.Object, Mock.Of<IInformativePageRepository>(), _actor), _versions, Update(),
            Mock.Of<IPageService>(), _authors.Object, _categories.Object, _images.Object, _documents.Object)
        .HandleAsync(new RestoreVersionCommand(VersionedContent.Articulo, id, number));

    private string Text(string id) => _store[id].BuildSearchText();

    [Fact]
    public async Task Cada_guardado_con_cambios_deja_una_version()
    {
        var id = await CreateAsync("Uno");
        await SaveAsync(id, Dto("Dos"));
        await SaveAsync(id, Dto("Dos", "Publicado")); // solo cambia el estado

        var versions = await VersionsAsync(id);
        Assert.Equal([2, 1], versions.Select(v => v.Number));
        Assert.Equal([VersionChange.Edicion, VersionChange.Creacion], versions.Select(v => v.Change));
        Assert.Equal("ana", versions[0].ActorName);
    }

    [Fact]
    public async Task Editar_algo_anterior_al_historial_conserva_lo_que_habia()
    {
        var id = await CreateAsync("Antiguo");
        await _versions.DeleteAllAsync(VersionedContent.Articulo, id);

        await SaveAsync(id, Dto("Nuevo"));

        var versions = await VersionsAsync(id);
        Assert.Equal([VersionChange.Edicion, VersionChange.Anterior], versions.Select(v => v.Change));
        Assert.Equal(string.Empty, versions[1].ActorName);
    }

    [Fact]
    public async Task Sin_copia_de_lo_anterior_no_se_sobrescribe()
    {
        var id = await CreateAsync("Antiguo");
        await _versions.DeleteAllAsync(VersionedContent.Articulo, id);
        _versions.FailOnAppend = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => Update().HandleAsync(new UpdateArticleCommand(id, Dto("Nuevo"))));

        _articles.Verify(r => r.UpdateAsync(It.IsAny<Article>()), Times.Never);
    }

    [Fact]
    public async Task Si_falla_el_registro_de_lo_nuevo_el_guardado_sigue_y_el_siguiente_lo_recupera()
    {
        var id = await CreateAsync("Uno");
        _versions.FailOnAppend = true;
        await SaveAsync(id, Dto("Dos"));
        _versions.FailOnAppend = false;
        await SaveAsync(id, Dto("Tres"));

        Assert.Equal([VersionChange.Edicion, VersionChange.Anterior, VersionChange.Creacion], (await VersionsAsync(id)).Select(v => v.Change));
    }

    [Fact]
    public async Task Restaurar_crea_una_version_y_conserva_direccion_y_estado()
    {
        var id = await CreateAsync("Uno");
        var changed = Dto("Dos", "Publicado");
        changed.Slug = "placas-nuevas";
        await SaveAsync(id, changed);

        var result = await RestoreAsync(id, 1);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Empty(result.Value.Notices);
        Assert.Equal("Uno", Text(id));
        Assert.Equal(("placas-nuevas", ArticleStatus.Publicado), (_store[id].Slug, _store[id].Status));
        var latest = (await VersionsAsync(id))[0];
        Assert.Equal((3, VersionChange.Restauracion, 1), (latest.Number, latest.Change, latest.RestoredFrom!.Value));
        _audit.Verify(a => a.RecordAsync(AuditAction.VersionRestored, id, It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Una_version_de_IA_sin_aprobar_no_llega_a_lo_publicado()
    {
        var id = await CreateAsync("Texto de la IA", new AiProposal(null, false));
        await SaveAsync(id, Dto("Texto corregido", "EnRevision"));
        await ApproveAsync(id, ApprovalDecision.Publish);
        Assert.Equal([false, true], (await VersionsAsync(id)).Select(v => v.NeedsReview)); // la aprobación cubre solo la última

        var rejected = await RestoreAsync(id, 1);
        Assert.Equal(ErrorType.Conflict, rejected.Error!.Type);
        Assert.Equal("Texto corregido", Text(id));

        await SaveAsync(id, Dto("Texto corregido"));
        Assert.True((await RestoreAsync(id, 1)).IsSuccess);
        Assert.Equal(ArticleStatus.EnRevision, _store[id].Status);
        Assert.True(_store[id].RequiresReview);
    }

    private async Task ApproveAsync(string id, ApprovalDecision decision) =>
        Assert.True((await new ApproveArticleHandler(_articles.Object, FakeActor.User(AdminRole.Revisor), Mock.Of<IDomainEventPublisher>(), _audit.Object, History(), _clock)
            .HandleAsync(new ApproveArticleCommand(id, decision))).IsSuccess);

    [Fact]
    public async Task Lo_que_ya_no_existe_se_mantiene_como_esta_y_se_avisa()
    {
        const string goneCategory = "c00000000000000000000009";
        const string goneImage = "d00000000000000000000009";
        _categories.Setup(r => r.GetByIdAsync(goneCategory)).ReturnsAsync(new Category { Id = goneCategory, Name = "Vieja", Slug = "vieja" });
        var id = await CreateAsync("Uno");
        var old = Dto("Dos");
        (old.CategoryId, old.CoverImageId, old.DocumentIds) = (goneCategory, goneImage, ["e00000000000000000000009"]);
        await SaveAsync(id, old);
        await SaveAsync(id, Dto("Tres"));
        _categories.Setup(r => r.GetByIdAsync(goneCategory)).ReturnsAsync((Category?)null);

        var result = await RestoreAsync(id, 2);

        Assert.Equal(3, result.Value.Notices.Count);
        Assert.Equal("Dos", Text(id));
        Assert.Equal(CategoryId, _store[id].CategoryId);
        Assert.Null(_store[id].CoverImageId);
        Assert.Empty(_store[id].DocumentIds);
    }

    [Fact]
    public async Task Quien_no_puede_editar_el_articulo_no_ve_ni_restaura_sus_versiones()
    {
        var id = await CreateAsync("Uno");
        await SaveAsync(id, Dto("Dos", "Publicado"));
        _actor = FakeActor.User(AdminRole.Autor);

        var access = new VersionedContentAccess(_articles.Object, Mock.Of<IInformativePageRepository>(), _actor);
        var view = await new GetContentHistoryHandler(access, _versions).HandleAsync(new GetContentHistoryQuery(VersionedContent.Articulo, id));

        Assert.Equal(ErrorType.Forbidden, view.Error!.Type);
        Assert.Equal(ErrorType.Forbidden, (await RestoreAsync(id, 1)).Error!.Type);
        var page = await new GetContentHistoryHandler(access, _versions).HandleAsync(new GetContentHistoryQuery(VersionedContent.Pagina, id));
        Assert.Equal(ErrorType.Forbidden, page.Error!.Type);
    }

    [Fact]
    public async Task Borrar_el_articulo_borra_sus_versiones()
    {
        var id = await CreateAsync("Uno");
        await new DeleteArticleHandler(_articles.Object, Mock.Of<IDomainEventPublisher>(), _audit.Object, History(), _clock)
            .HandleAsync(new DeleteArticleCommand(id));
        Assert.Empty(await VersionsAsync(id));
    }

    // ─── Material de experiencia (cambio redaccion-con-experiencia) ────────────

    private static ArticleDto WithExperience(string situation)
    {
        var dto = Dto("Uno");
        dto.Experience = new ExperienceMaterialDto { Situation = situation, Solution = "Se cambió el inversor" };
        return dto;
    }

    [Fact]
    public async Task El_material_no_se_guarda_en_las_versiones()
    {
        // Si alguien retira su permiso, vaciar el panel tiene que bastar: ni queda una copia ni se recupera al restaurar.
        var id = await CreateAsync("Uno");
        var before = (await VersionsAsync(id)).Count;
        await SaveAsync(id, WithExperience("Casa con 4 kWp"));
        await SaveAsync(id, Dto("Dos"));

        Assert.Null(_store[id].Experience);
        Assert.Equal(before + 1, (await VersionsAsync(id)).Count);
        Assert.Null(typeof(ContentSnapshot).GetProperty("Experience"));
    }

    [Fact]
    public async Task Restaurar_una_version_conserva_el_material_actual()
    {
        var id = await CreateAsync("Uno");
        await SaveAsync(id, WithExperience("Casa con 4 kWp"));

        await RestoreAsync(id, 1);

        Assert.Equal("Casa con 4 kWp", _store[id].Experience!.Situation);
    }

    [Fact]
    public void Sin_material_la_huella_es_la_de_antes_de_que_existiera()
    {
        // Huella fijada: si cambia, las versiones ya guardadas dejan de coincidir y cada artículo guardaría una de más.
        var article = Application.Mappers.ArticleMapper.ToEntity(Dto("Uno"), []);

        Assert.Equal("072e964bb56f26a39d4f68736f8c8b042d887939b0957a3e178285d668869cc9", ContentState.Of(article).Fingerprint());
    }
}
