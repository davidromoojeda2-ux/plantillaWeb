using Application.Common;
using Domain.Events;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>El outbox guarda los eventos en MongoDB y el despachador de la web los procesa (ADR-003).</summary>
[Collection(SiteCollection.Name)]
public class OutboxTests(SiteFactory factory)
{
    [Fact]
    public async Task Un_evento_publicado_se_guarda_y_se_procesa()
    {
        var articleId = $"outbox-{Guid.NewGuid():N}";

        using (var scope = factory.Services.CreateScope())
        {
            var publisher = scope.ServiceProvider.GetRequiredService<IDomainEventPublisher>();
            await publisher.PublishAsync([new ArticleDeleted(articleId, DateTime.UtcNow)]);
        }

        var message = await WaitForProcessedAsync(m => m.Payload.Contains(articleId));

        Assert.Equal("article.deleted", message.Type);
        Assert.Equal(0, message.Attempts);
        Assert.Null(message.LockedUntil);
    }

    [Fact]
    public async Task Un_evento_de_tipo_desconocido_no_bloquea_la_cola()
    {
        var context = factory.Services.GetRequiredService<MongoDbContext>();
        var id = Domain.Common.EntityId.New();
        await context.Outbox.InsertOneAsync(new OutboxMessage
        {
            Id = id,
            Type = "nada.desconocido",
            Payload = "{}",
            OccurredAt = DateTime.UtcNow
        });
        factory.Services.GetRequiredService<OutboxSignal>().Notify();

        var message = await WaitForProcessedAsync(m => m.Id == id);

        Assert.NotNull(message.ProcessedAt);
    }

    private async Task<OutboxMessage> WaitForProcessedAsync(System.Linq.Expressions.Expression<Func<OutboxMessage, bool>> match)
    {
        var context = factory.Services.GetRequiredService<MongoDbContext>();
        var deadline = DateTime.UtcNow.AddSeconds(15);

        while (true)
        {
            var message = await context.Outbox.Find(match).FirstOrDefaultAsync();
            if (message?.ProcessedAt is not null) return message;
            if (DateTime.UtcNow > deadline)
                Assert.Fail($"El evento no se procesó a tiempo (estado: {(message is null ? "no guardado" : "pendiente")}).");
            await Task.Delay(100);
        }
    }
}
