using Application.Advertising;
using Application.Articles;
using Application.Authors;
using Application.Automation;
using Application.Common;
using Application.DTOs;
using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Domain.Events;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArticleAutomation.Tests;

/// <summary>
/// Monta el servicio de automatización con colaboradores simulados y valores por
/// defecto válidos. Cada prueba solo ajusta lo que necesita.
/// </summary>
internal sealed class AutomationHarness
{
    /// <summary>Bloqueo en memoria con el mismo contrato que el de MongoDB.</summary>
    public FakeRunLock Lock { get; } = new();

    /// <summary>Eventos que la automatización publicó en el outbox.</summary>
    public List<IDomainEvent> Events { get; } = [];
    private int _created;

    public Mock<ITopicDiscoveryService> Discovery { get; } = new();
    public Mock<IAiArticleGenerator> Ai { get; } = new();
    public Mock<ITopicCountryValidator> CountryValidator { get; } = new();
    public Mock<IAiArticleDataReviewer> DataReviewer { get; } = new();
    public Mock<IAdvertisingReader> Advertising { get; } = new();
    public Mock<IArticleService> Articles { get; } = new();
    public Mock<ICommandHandler<CreateArticleCommand, ArticleResponseDto>> CreateArticle { get; } = new();

    /// <summary>Último artículo que la automatización pidió crear.</summary>
    public CreateArticleCommand? LastCreated { get; private set; }
    public Mock<IArticleRepository> ArticleRepo { get; } = new();
    public Mock<ICategoryService> Categories { get; } = new();
    public Mock<IAutomationStateRepository> State { get; } = new();

    public AutomationHarness()
    {
        CountryValidator
            .Setup(v => v.ValidateAsync(It.IsAny<TopicCountryCheckRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TopicCountryCheckResult(true));

        Advertising.Setup(a => a.GetCurrentAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult(AdvertisingVersion.Initial));

        DataReviewer
            .Setup(r => r.ReviewAsync(It.IsAny<ArticleDataReviewRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArticleDataReviewResult([]));

        Ai.Setup(a => a.GenerateAsync(It.IsAny<TopicGenerationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TopicGenerationRequest request, CancellationToken _) => TestArticles.Valid(request.TopicTitle));

        CreateArticle.Setup(h => h.HandleAsync(It.IsAny<CreateArticleCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CreateArticleCommand command, CancellationToken _) =>
            {
                LastCreated = command;
                return Result<ArticleResponseDto>.Success(new ArticleResponseDto
                {
                    Id = $"id{++_created}",
                    Title = command.Article.Title,
                    Status = "EnRevision"
                });
            });

        ArticleRepo.Setup(r => r.SlugExistsAsync(It.IsAny<string>(), It.IsAny<string?>())).ReturnsAsync(false);
        Categories.Setup(c => c.GetAllAsync()).ReturnsAsync([]);

        State.Setup(s => s.HashExistsAsync(It.IsAny<string>())).ReturnsAsync(false);
        State.Setup(s => s.InsertRunAsync(It.IsAny<AutomationRun>())).Returns(Task.CompletedTask);
        State.Setup(s => s.UpdateRunAsync(It.IsAny<AutomationRun>())).Returns(Task.CompletedTask);

        WithSettings(DefaultSettings);
        WithDiscovery([new DiscoveredTopic { Title = "Noticia solar de prueba", Source = "fuente" }]);
    }

    public static AutomationSettings DefaultSettings => new()
    {
        Enabled = true,
        BaseTopics = ["tecnologia"],
        AutoStandards = false
    };

    /// <summary>Por defecto no se exige la marca de experiencia: los artículos de ejemplo no la llevan.</summary>
    public AutomationHarness WithSettings(AutomationSettings settings, bool requireExperience = false)
    {
        settings.RequireExperience = requireExperience;
        State.Setup(s => s.GetSettingsAsync()).ReturnsAsync(settings);
        return this;
    }

    public AutomationHarness WithDiscovery(
        IReadOnlyList<DiscoveredTopic> topics,
        Action<TopicDiscoveryRequest>? onRequest = null)
    {
        var setup = Discovery.Setup(d => d.DiscoverAsync(
            It.IsAny<TopicDiscoveryRequest>(), It.IsAny<CancellationToken>()));

        if (onRequest is not null)
        {
            setup.Callback<TopicDiscoveryRequest, CancellationToken>((request, _) => onRequest(request));
        }

        setup.ReturnsAsync(new DiscoveryResult { Topics = [.. topics] });
        return this;
    }

    /// <summary>Sin autores: la firma queda con el nombre de la sección.</summary>
    public Mock<IAuthorRepository> Authors { get; } = new();
    public Mock<IRedirectRepository> Redirects { get; } = new();

    public ArticleAutomationService CreateService() => new(
        Discovery.Object,
        Ai.Object,
        CountryValidator.Object,
        DataReviewer.Object,
        Articles.Object,
        CreateArticle.Object,
        new EditorialSignature(Authors.Object),
        ArticleRepo.Object,
        Categories.Object,
        State.Object,
        Lock,
        new RecordingPublisher(Events),
        NullLogger<ArticleAutomationService>.Instance,
        redirects: Redirects.Object,
        advertising: Advertising.Object);
}

internal sealed class RecordingPublisher(List<IDomainEvent> events) : IDomainEventPublisher
{
    public Task PublishAsync(IEnumerable<IDomainEvent> published, CancellationToken ct = default)
    {
        lock (events) events.AddRange(published);
        return Task.CompletedTask;
    }
}

/// <summary>Bloqueo de corrida en memoria para las pruebas.</summary>
internal sealed class FakeRunLock : IAutomationRunLock
{
    private readonly object _sync = new();
    private CancellationTokenSource? _held;

    public bool Requested { get; private set; }

    public Task<IAutomationRunLease?> TryAcquireAsync(CancellationToken ct = default)
    {
        lock (_sync)
        {
            if (_held is not null) return Task.FromResult<IAutomationRunLease?>(null);
            _held = new CancellationTokenSource();
            Requested = false;
            return Task.FromResult<IAutomationRunLease?>(new Lease(this, _held));
        }
    }

    public Task<bool> IsBusyAsync(CancellationToken ct = default)
    {
        lock (_sync) return Task.FromResult(_held is not null || Requested);
    }

    public Task MarkRequestedAsync(CancellationToken ct = default)
    {
        Requested = true;
        return Task.CompletedTask;
    }

    public Task<bool> RequestStopAsync(CancellationToken ct = default)
    {
        lock (_sync)
        {
            if (_held is null) return Task.FromResult(false);
            _held.Cancel();
            return Task.FromResult(true);
        }
    }

    private sealed class Lease(FakeRunLock owner, CancellationTokenSource cts) : IAutomationRunLease
    {
        public CancellationToken StopToken => cts.Token;

        public ValueTask DisposeAsync()
        {
            lock (owner._sync) owner._held = null;
            cts.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

/// <summary>Artículos generados de ejemplo compartidos por las pruebas.</summary>
internal static class TestArticles
{
    /// <summary>Artículo que no cumple la estructura mínima.</summary>
    public static GeneratedArticle Short(string title) => new()
    {
        Title = title,
        Summary = "Resumen",
        MetaDescription = "Meta",
        Tags = ["uno"],
        Blocks = [new ContentParagraphBlockDto { Text = "Texto corto." }]
    };

    /// <summary>Artículo que cumple la validación de estructura y estilo por defecto.</summary>
    public static GeneratedArticle Valid(string title, int words = 820)
    {
        var blocks = new List<ContentBlockDto>();
        var remaining = Math.Max(words, 1);
        var sections = new[] { "Desarrollo", "Contexto", "Detalles", "Aplicaciones" };

        var intro = Math.Min(remaining, 60);
        blocks.Add(Paragraph(intro));
        remaining -= intro;

        var sectionIndex = 0;
        while (remaining > 0)
        {
            blocks.Add(new ContentHeadingBlockDto { Level = 2, Text = sections[sectionIndex % sections.Length] });

            for (var i = 0; i < 2 && remaining > 0; i++)
            {
                var take = Math.Min(60, remaining);
                blocks.Add(Paragraph(take));
                remaining -= take;
            }

            if (sectionIndex == 0)
                blocks.Add(new ContentBulletListBlockDto { Items = ["Primer punto", "Segundo punto", "Tercer punto"] });

            sectionIndex++;
        }

        return new GeneratedArticle
        {
            Title = title,
            Summary = "Resumen de prueba del artículo generado, con la longitud que pide el panel SEO.",
            Tags = ["uno", "dos", "tres"],
            Blocks = blocks
        };
    }

    private static ContentParagraphBlockDto Paragraph(int words)
    {
        var filler = string.Join(' ', Enumerable.Repeat("contenido", Math.Max(0, words - 3)));
        return new ContentParagraphBlockDto { Text = $"Contenido de prueba. {filler}".Trim() };
    }
}
