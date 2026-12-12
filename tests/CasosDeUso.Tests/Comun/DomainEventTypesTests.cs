using Application.Common;
using Domain.Events;
using Microsoft.Extensions.DependencyInjection;

namespace CasosDeUso.Tests.Comun;

public class DomainEventTypesTests
{
    [Theory]
    [InlineData(typeof(ArticlePublished), "article.published")]
    [InlineData(typeof(ArticleSentToReview), "article.sent-to-review")]
    [InlineData(typeof(ArticleCreated), "article.created")]
    public void El_nombre_del_evento_es_estable(Type type, string expected) =>
        Assert.Equal(expected, DomainEventTypes.NameOf(type));

    [Fact]
    public void Un_evento_sobrevive_a_la_serializacion()
    {
        var original = new ArticleScheduled("abc", new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc), DateTime.UtcNow);

        var copy = DomainEventTypes.Deserialize(
            DomainEventTypes.NameOf(typeof(ArticleScheduled)), DomainEventTypes.Serialize(original));

        Assert.Equal(original, copy);
    }

    [Fact]
    public void Un_tipo_desconocido_devuelve_null() =>
        Assert.Null(DomainEventTypes.Deserialize("nada.de-nada", "{}"));

    [Fact]
    public async Task El_despachador_entrega_el_evento_a_todos_sus_manejadores()
    {
        var services = new ServiceCollection();
        services.AddDomainEventHandlers(typeof(DomainEventTypesTests).Assembly);
        await using var provider = services.BuildServiceProvider();
        RecordingHandler.Received.Clear();

        using var scope = provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DomainEventDispatcher>()
            .DispatchAsync(new ArticleDeleted("abc", DateTime.UtcNow));

        Assert.Equal(["abc"], RecordingHandler.Received);
    }

    public sealed class RecordingHandler : IDomainEventHandler<ArticleDeleted>
    {
        public static readonly List<string> Received = [];

        public Task HandleAsync(ArticleDeleted domainEvent, CancellationToken ct = default)
        {
            Received.Add(domainEvent.ArticleId);
            return Task.CompletedTask;
        }
    }
}
