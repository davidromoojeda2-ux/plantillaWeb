using System.Text.RegularExpressions;
using Application.Articles;
using Application.Common;
using Application.Configuration;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Redirects;
using Application.Security;
using Application.Services;
using Domain.Entities;
using Domain.Events;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace CasosDeUso.Tests.Articulos;

public class ArticleCommandsTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private readonly Dictionary<string, Article> _store = [];
    private readonly List<IDomainEvent> _published = [];
    private readonly Mock<IArticleRepository> _repo = new();
    private readonly Mock<IAuthorRepository> _authors = new();
    private readonly Mock<IDomainEventPublisher> _events = new();
    private readonly Mock<IRedirectRegistrar> _redirects = new();
    private readonly Mock<IAuditTrail> _audit = new();
    private readonly FixedClock _clock = new(Now);
    private readonly InMemoryVersions _versions = new();

    public ArticleCommandsTests()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((string id) => _store.GetValueOrDefault(id));
        _repo.Setup(r => r.InsertAsync(It.IsAny<Article>()))
            .Callback((Article a) => _store[a.Id] = a).Returns(Task.CompletedTask);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Article>()))
            .Callback((Article a) => _store[a.Id] = a).Returns(Task.CompletedTask);
        _repo.Setup(r => r.SetFeaturedAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Callback((string id, bool featured, CancellationToken _) => _store[id].Featured = featured)
            .Returns(Task.CompletedTask);
        _repo.Setup(r => r.SlugExistsAsync(It.IsAny<string>(), It.IsAny<string?>())).ReturnsAsync(false);
        _repo.Setup(r => r.GetAllAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(() => _store.Values.ToList());
        _repo.Setup(r => r.GetScheduledToPublishAsync(It.IsAny<DateTime>()))
            .ReturnsAsync((DateTime now) => _store.Values
                .Where(a => a.Status == ArticleStatus.Programado && a.ScheduledAt <= now).ToList());

        _events.Setup(e => e.PublishAsync(It.IsAny<IEnumerable<IDomainEvent>>(), It.IsAny<CancellationToken>()))
            .Callback((IEnumerable<IDomainEvent> events, CancellationToken _) => _published.AddRange(events))
            .Returns(Task.CompletedTask);
    }

    private ArticleWriter Writer()
    {
        var html = new Mock<IHtmlSanitizer>();
        html.Setup(h => h.Sanitize(It.IsAny<string?>())).Returns((string? s) => s ?? string.Empty);
        html.Setup(h => h.ToPlainText(It.IsAny<string?>()))
            .Returns((string? s) => Regex.Replace(s ?? string.Empty, "<[^>]+>", string.Empty));

        var categories = new Mock<ICategoryRepository>();
        return new ArticleWriter(
            _repo.Object,
            categories.Object,
            _authors.Object,
            new ContentBodySanitizer(html.Object, Options.Create(new ContentSecurityOptions())));
    }

    private CreateArticleHandler Create(ICurrentActor? actor = null) =>
        new(_repo.Object, Writer(), _events.Object, actor ?? FakeActor.System, _audit.Object, FakeHistory.Create(_versions), _clock);
    private UpdateArticleHandler Update(ICurrentActor? actor = null) =>
        new(_repo.Object, Writer(), _events.Object, _redirects.Object, actor ?? FakeActor.System, _audit.Object, FakeHistory.Create(_versions), _clock);
    private ToggleFeaturedArticleHandler Toggle() => new(_repo.Object, Writer(), _events.Object, _audit.Object, _clock);
    private ApproveArticleHandler Approve(string reviewer = "editora") =>
        new(_repo.Object, new FakeActor(Actor.User("b00000000000000000000003", reviewer, AdminRole.Revisor)), _events.Object, _audit.Object, FakeHistory.Create(_versions), _clock);
    private PublishScheduledArticlesHandler PublishScheduled() =>
        new(_repo.Object, _events.Object, _audit.Object, _clock, NullLogger<PublishScheduledArticlesHandler>.Instance);

    private static ArticleDto Dto(string status = "Borrador", DateTime? scheduledAt = null) => new()
    {
        Title = "Baterías para autoconsumo",
        Slug = "baterias-para-autoconsumo",
        Summary = "Resumen de prueba suficientemente largo.",
        Author = "Redacción",
        Status = status,
        ScheduledAt = scheduledAt,
        Blocks = [new ContentParagraphBlockDto { Text = "Texto del artículo." }]
    };

    private async Task<string> CreateAiArticleAsync(AiProposal proposal)
    {
        var created = await Create().HandleAsync(new CreateArticleCommand(Dto("Publicado"), proposal));
        Assert.True(created.IsSuccess, created.Error?.Message);
        return created.Value.Id;
    }

    [Fact]
    public async Task Crear_un_articulo_de_IA_lo_deja_en_revision_aunque_el_DTO_diga_publicado()
    {
        var id = await CreateAiArticleAsync(new AiProposal(Now.AddDays(1), false));

        var stored = _store[id];
        Assert.Equal(ArticleStatus.EnRevision, stored.Status);
        Assert.Null(stored.PublishedAt);
        Assert.Equal(Now.AddDays(1), stored.ProposedPublishAt);
        Assert.Contains(_published, e => e is ArticleSentToReview);
        Assert.Contains(_published, e => e is ArticleCreated);
        Assert.Empty(stored.DomainEvents);
    }

    [Theory]
    [InlineData("Publicado")]
    [InlineData("Programado")]
    public async Task Un_autor_no_puede_publicar_ni_programar(string status)
    {
        var result = await Create(FakeActor.User(AdminRole.Autor))
            .HandleAsync(new CreateArticleCommand(Dto(status, Now.AddDays(1))));

        Assert.Equal(ErrorType.Forbidden, result.Error!.Type);
        Assert.Empty(_store);
    }

    [Fact]
    public async Task Un_autor_envia_su_borrador_a_revision_y_queda_registrado()
    {
        var author = FakeActor.User(AdminRole.Autor);
        var id = (await Create(author).HandleAsync(new CreateArticleCommand(Dto()))).Value.Id;

        var result = await Update(author).HandleAsync(new UpdateArticleCommand(id, Dto("EnRevision")));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(ArticleStatus.EnRevision, _store[id].Status);
        Assert.Contains(_published, e => e is ArticleSentToReview);
        _audit.Verify(a => a.RecordAsync(AuditAction.ArticleSentToReview, id, It.IsAny<string>(), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Un_autor_no_puede_editar_el_articulo_de_otra_persona()
    {
        var id = (await Create(FakeActor.User(AdminRole.Autor, "b00000000000000000000002"))
            .HandleAsync(new CreateArticleCommand(Dto()))).Value.Id;

        var result = await Update(FakeActor.User(AdminRole.Autor)).HandleAsync(new UpdateArticleCommand(id, Dto()));

        Assert.Equal(ErrorType.Forbidden, result.Error!.Type);
    }

    private async Task<string> CreateFeaturableAsync(DateTime? updatedAt = null)
    {
        var id = (await Create().HandleAsync(new CreateArticleCommand(Dto("Publicado")))).Value.Id;
        _store[id].CoverImageUrl = "/uploads/portada.webp";
        if (updatedAt is not null) _store[id].UpdatedAt = updatedAt.Value;
        _published.Clear();
        _audit.Invocations.Clear();
        return id;
    }

    [Fact]
    public async Task Destacar_no_cambia_la_fecha_de_actualizacion_ni_reemplaza_el_documento()
    {
        var old = Now.AddMonths(-14);
        var id = await CreateFeaturableAsync(old);
        _repo.Invocations.Clear();

        var result = await Toggle().HandleAsync(new ToggleFeaturedArticleCommand(id));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.True(result.Value);
        Assert.True(_store[id].Featured);
        Assert.Equal(old, _store[id].UpdatedAt);
        _repo.Verify(r => r.SetFeaturedAsync(id, true, It.IsAny<CancellationToken>()), Times.Once);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Article>()), Times.Never);
    }

    [Fact]
    public async Task Quitar_el_destacado_tampoco_cambia_la_fecha_de_actualizacion()
    {
        var old = Now.AddMonths(-14);
        var id = await CreateFeaturableAsync(old);
        await Toggle().HandleAsync(new ToggleFeaturedArticleCommand(id));

        var result = await Toggle().HandleAsync(new ToggleFeaturedArticleCommand(id));

        Assert.False(result.Value);
        Assert.False(_store[id].Featured);
        Assert.Equal(old, _store[id].UpdatedAt);
    }

    [Fact]
    public async Task Destacar_publica_el_evento_y_deja_constancia()
    {
        var id = await CreateFeaturableAsync();

        await Toggle().HandleAsync(new ToggleFeaturedArticleCommand(id));

        Assert.Contains(_published, e => e is ArticleUpdated u && u.ArticleId == id);
        _audit.Verify(a => a.RecordAsync(AuditAction.ArticleFeatured, id, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Destacar_un_articulo_que_no_existe_da_no_encontrado()
    {
        var result = await Toggle().HandleAsync(new ToggleFeaturedArticleCommand("no-existe"));

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        _repo.Verify(r => r.SetFeaturedAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Un_autor_no_puede_destacar_su_articulo()
    {
        var dto = Dto();
        dto.Featured = true;

        var id = (await Create(FakeActor.User(AdminRole.Autor)).HandleAsync(new CreateArticleCommand(dto))).Value.Id;

        Assert.False(_store[id].Featured);
    }

    [Fact]
    public async Task Guardar_sin_decir_nada_del_destacado_conserva_el_que_haya_en_ese_momento()
    {
        var id = (await Create().HandleAsync(new CreateArticleCommand(Dto("Publicado")))).Value.Id;
        Assert.False(_store[id].Featured);
        _store[id].Featured = true; // se marcó desde la lista con el formulario abierto
        _store[id].CoverImageUrl = "https://fuera.example/portada.jpg";
        var dto = Dto("Publicado");
        dto.CoverImageUrl = "https://fuera.example/portada.jpg";

        var result = await Update().HandleAsync(new UpdateArticleCommand(id, dto));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.True(_store[id].Featured);
    }

    [Theory]
    [InlineData("Publicado", true)]
    [InlineData("Borrador", false)]
    public async Task Cambiar_el_slug_crea_una_redireccion_solo_si_fue_publico(string status, bool expected)
    {
        var id = (await Create().HandleAsync(new CreateArticleCommand(Dto(status)))).Value.Id;
        var dto = Dto(status);
        dto.Slug = "baterias-en-casa";

        Assert.True((await Update().HandleAsync(new UpdateArticleCommand(id, dto))).IsSuccess);

        _redirects.Verify(r => r.SlugChangedAsync(
            "/articulos/baterias-para-autoconsumo", "/articulos/baterias-en-casa", It.IsAny<CancellationToken>()),
            expected ? Times.Once : Times.Never);
    }

    [Fact]
    public async Task Crear_un_articulo_manual_programado_aplica_la_fecha()
    {
        var result = await Create().HandleAsync(new CreateArticleCommand(Dto("Programado", Now.AddHours(5))));

        Assert.True(result.IsSuccess);
        Assert.Equal("Programado", result.Value.Status);
        Assert.Equal(Now.AddHours(5), result.Value.ScheduledAt);
    }

    [Fact]
    public async Task Editar_un_articulo_en_revision_para_publicarlo_falla()
    {
        var id = await CreateAiArticleAsync(new AiProposal(null, true));

        await Assert.ThrowsAsync<Domain.Exceptions.DomainValidationException>(() =>
            Update().HandleAsync(new UpdateArticleCommand(id, Dto("Publicado"))));
        Assert.Equal(ArticleStatus.EnRevision, _store[id].Status);
    }

    [Fact]
    public async Task Aprobar_y_publicar()
    {
        var id = await CreateAiArticleAsync(new AiProposal(null, true));

        var result = await Approve().HandleAsync(new ApproveArticleCommand(id, ApprovalDecision.Publish));

        Assert.True(result.IsSuccess);
        Assert.Equal("Publicado", result.Value.Status);
        Assert.Equal("editora", result.Value.ReviewedBy);
        Assert.Contains(_published, e => e is ArticleApproved);
        Assert.Contains(_published, e => e is ArticlePublished);
    }

    [Fact]
    public async Task Aprobar_y_programar_en_la_fecha_elegida()
    {
        var id = await CreateAiArticleAsync(new AiProposal(Now.AddDays(1), false));

        var result = await Approve().HandleAsync(
            new ApproveArticleCommand(id, ApprovalDecision.Schedule, Now.AddDays(2)));

        Assert.True(result.IsSuccess);
        Assert.Equal("Programado", result.Value.Status);
        Assert.Equal(Now.AddDays(2), result.Value.ScheduledAt);
    }

    [Fact]
    public async Task Aprobar_con_fecha_pasada_no_aprueba()
    {
        var id = await CreateAiArticleAsync(new AiProposal(Now.AddDays(1), false));

        var result = await Approve().HandleAsync(
            new ApproveArticleCommand(id, ApprovalDecision.Schedule, Now.AddMinutes(-5)));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(ArticleStatus.EnRevision, _store[id].Status);
        Assert.True(_store[id].RequiresReview);
    }

    [Fact]
    public async Task Aprobar_como_borrador_permite_programar_despues_desde_el_formulario()
    {
        var id = await CreateAiArticleAsync(new AiProposal(null, false));
        await Approve().HandleAsync(new ApproveArticleCommand(id, ApprovalDecision.KeepDraft));

        var result = await Update().HandleAsync(new UpdateArticleCommand(id, Dto("Programado", Now.AddDays(3))));

        Assert.True(result.IsSuccess);
        Assert.Equal("Programado", result.Value.Status);
        Assert.Equal("editora", result.Value.ReviewedBy);
    }

    [Fact]
    public async Task Aprobar_un_articulo_que_cambio_despues_de_abrirlo_no_aprueba_y_pide_decidir()
    {
        var id = await CreateAiArticleAsync(new AiProposal(null, true));
        var opened = _store[id].UpdatedAt;
        _store[id].UpdatedAt = opened.AddMinutes(3); // otra persona lo guardó

        var stale = await Approve().HandleAsync(new ApproveArticleCommand(id, ApprovalDecision.Publish, ExpectedUpdatedAt: opened));
        var same = await Approve().HandleAsync(new ApproveArticleCommand(id, ApprovalDecision.Publish, ExpectedUpdatedAt: _store[id].UpdatedAt));

        Assert.Equal(ErrorType.Conflict, stale.Error!.Type);
        Assert.Equal(UpdateArticleCommand.StaleField, stale.Error.Field);
        Assert.True(same.IsSuccess, same.Error?.Message);
        Assert.Equal("Publicado", same.Value.Status);
    }

    [Fact]
    public async Task Aprobar_un_articulo_inexistente_devuelve_no_encontrado()
    {
        var result = await Approve().HandleAsync(new ApproveArticleCommand("nope", ApprovalDecision.Publish));

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Publicar_programados_publica_los_vencidos()
    {
        var created = await Create().HandleAsync(new CreateArticleCommand(Dto("Programado", Now.AddMinutes(30))));
        _clock.Advance(TimeSpan.FromHours(1));

        var result = await PublishScheduled().HandleAsync(new PublishScheduledArticlesCommand());

        Assert.Equal(1, result.Value);
        Assert.Equal(ArticleStatus.Publicado, _store[created.Value.Id].Status);
        Assert.Contains(_published, e => e is ArticlePublished);
    }

    [Theory]
    [InlineData(ApprovalDecision.Publish)]
    [InlineData(ApprovalDecision.KeepDraft)]
    public async Task Aprobar_con_una_marca_pendiente_devuelve_un_error_que_la_cita_y_no_guarda_nada(ApprovalDecision decision)
    {
        const string marca = "[EXPERIENCIA PENDIENTE: caso de una avería]";
        var dto = Dto();
        dto.Blocks.Add(new ContentParagraphBlockDto { Text = marca });
        var id = (await Create().HandleAsync(new CreateArticleCommand(dto, new AiProposal(null, false)))).Value.Id;
        _repo.Invocations.Clear();
        ICommandHandler<ApproveArticleCommand, ArticleResponseDto> approve =
            new DomainExceptionCommandDecorator<ApproveArticleCommand, ArticleResponseDto>(Approve());

        var result = await approve.HandleAsync(new ApproveArticleCommand(id, decision));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Contains(marca, result.Error.Message);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Article>()), Times.Never);
    }

    // ─── Material de experiencia (cambio redaccion-con-experiencia) ────────────

    private static ExperienceMaterialDto Material(string origin = "propia", bool permission = false) => new()
    {
        Situation = "Casa en Getafe con 4 kWp", Problem = "El inversor se paraba", Solution = "Se ajustó la tensión", Outcome = "Dejó de pararse",
        Origin = origin, Attribution = "Marta, lectora de Getafe", PermissionConfirmed = permission
    };

    [Fact]
    public async Task El_material_se_guarda_al_crear_y_se_borra_si_el_formulario_lo_manda_vacio()
    {
        var dto = Dto();
        dto.Experience = Material();
        var id = (await Create().HandleAsync(new CreateArticleCommand(dto))).Value.Id;
        Assert.Equal("Casa en Getafe con 4 kWp", _store[id].Experience!.Situation);

        dto.Experience = new ExperienceMaterialDto();
        await Update().HandleAsync(new UpdateArticleCommand(id, dto));

        Assert.Null(_store[id].Experience);
    }

    [Fact]
    public async Task Guardar_sin_tocar_el_material_conserva_su_fecha_de_edicion()
    {
        var dto = Dto();
        dto.Experience = Material();
        var id = (await Create().HandleAsync(new CreateArticleCommand(dto))).Value.Id;
        var stored = _store[id].Experience;

        await Update().HandleAsync(new UpdateArticleCommand(id, dto));

        Assert.Same(stored, _store[id].Experience);
    }

    [Fact]
    public async Task Un_caso_de_un_lector_sin_permiso_se_guarda_pero_no_se_puede_usar()
    {
        var dto = Dto();
        dto.Experience = Material("lector");

        var id = (await Create().HandleAsync(new CreateArticleCommand(dto))).Value.Id;

        Assert.False(_store[id].Experience!.IsUsable);
    }

    [Fact]
    public async Task Un_origen_desconocido_se_rechaza()
    {
        var dto = Dto();
        dto.Experience = Material("vecino");

        var ex = await Assert.ThrowsAsync<Domain.Exceptions.DomainValidationException>(() => Create().HandleAsync(new CreateArticleCommand(dto)));

        Assert.Equal(nameof(Article.Experience), ex.PropertyName);
    }

    [Fact]
    public void El_articulo_que_leen_las_paginas_publicas_no_tiene_el_material()
    {
        var article = Application.Mappers.ArticleMapper.ToEntity(Dto(), []);
        article.Experience = Application.Mappers.ExperienceMapper.ToEntity(Material());

        var json = System.Text.Json.JsonSerializer.Serialize(Application.Mappers.ArticleMapper.ToDto(article));

        Assert.DoesNotContain("Getafe", json);
        Assert.Equal("Casa en Getafe con 4 kWp", Application.Mappers.ArticleMapper.ToEditDto(article).Experience!.Situation);
    }
}
