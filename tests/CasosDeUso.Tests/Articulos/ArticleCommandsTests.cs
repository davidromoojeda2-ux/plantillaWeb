using System.Text.RegularExpressions;
using Application.Articles;
using Application.Common;
using Application.Configuration;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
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
    private readonly Mock<IDomainEventPublisher> _events = new();
    private readonly FixedClock _clock = new(Now);

    public ArticleCommandsTests()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((string id) => _store.GetValueOrDefault(id));
        _repo.Setup(r => r.InsertAsync(It.IsAny<Article>()))
            .Callback((Article a) => _store[a.Id] = a).Returns(Task.CompletedTask);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Article>()))
            .Callback((Article a) => _store[a.Id] = a).Returns(Task.CompletedTask);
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
            new ContentBodySanitizer(html.Object, Options.Create(new ContentSecurityOptions())));
    }

    private CreateArticleHandler Create() => new(_repo.Object, Writer(), _events.Object, _clock);
    private UpdateArticleHandler Update() => new(_repo.Object, Writer(), _events.Object, _clock);
    private ApproveArticleHandler Approve() => new(_repo.Object, _events.Object, _clock);
    private PublishScheduledArticlesHandler PublishScheduled() =>
        new(_repo.Object, _events.Object, _clock, NullLogger<PublishScheduledArticlesHandler>.Instance);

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

        var result = await Approve().HandleAsync(new ApproveArticleCommand(id, "editora", ApprovalDecision.Publish));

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
            new ApproveArticleCommand(id, "editora", ApprovalDecision.Schedule, Now.AddDays(2)));

        Assert.True(result.IsSuccess);
        Assert.Equal("Programado", result.Value.Status);
        Assert.Equal(Now.AddDays(2), result.Value.ScheduledAt);
    }

    [Fact]
    public async Task Aprobar_con_fecha_pasada_no_aprueba()
    {
        var id = await CreateAiArticleAsync(new AiProposal(Now.AddDays(1), false));

        var result = await Approve().HandleAsync(
            new ApproveArticleCommand(id, "editora", ApprovalDecision.Schedule, Now.AddMinutes(-5)));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(ArticleStatus.EnRevision, _store[id].Status);
        Assert.True(_store[id].RequiresReview);
    }

    [Fact]
    public async Task Aprobar_como_borrador_permite_programar_despues_desde_el_formulario()
    {
        var id = await CreateAiArticleAsync(new AiProposal(null, false));
        await Approve().HandleAsync(new ApproveArticleCommand(id, "editora", ApprovalDecision.KeepDraft));

        var result = await Update().HandleAsync(new UpdateArticleCommand(id, Dto("Programado", Now.AddDays(3))));

        Assert.True(result.IsSuccess);
        Assert.Equal("Programado", result.Value.Status);
        Assert.Equal("editora", result.Value.ReviewedBy);
    }

    [Fact]
    public async Task Aprobar_un_articulo_inexistente_devuelve_no_encontrado()
    {
        var result = await Approve().HandleAsync(new ApproveArticleCommand("nope", "editora", ApprovalDecision.Publish));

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

    private sealed class FixedClock(DateTime now) : TimeProvider
    {
        private DateTimeOffset _now = new(now, TimeSpan.Zero);
        public void Advance(TimeSpan by) => _now = _now.Add(by);
        public override DateTimeOffset GetUtcNow() => _now;
    }
}
