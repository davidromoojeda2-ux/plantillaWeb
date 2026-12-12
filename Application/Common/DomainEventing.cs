using System.Collections.Frozen;
using System.Text;
using System.Text.Json;
using Domain.Events;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Common;

/// <summary>Reacción a un evento de dominio. Debe ser idempotente: el outbox puede entregar un evento más de una vez.</summary>
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken ct = default);
}

/// <summary>Guarda los eventos en el outbox para su despacho posterior (ADR-003).</summary>
public interface IDomainEventPublisher
{
    Task PublishAsync(IEnumerable<IDomainEvent> events, CancellationToken ct = default);
}

public static class DomainEventPublisherExtensions
{
    /// <summary>Publica los eventos acumulados por la entidad y los borra de ella.</summary>
    public static async Task PublishAsync(this IDomainEventPublisher publisher, IHasDomainEvents source, CancellationToken ct = default)
    {
        var events = source.DomainEvents.ToList();
        source.ClearDomainEvents();
        if (events.Count > 0)
            await publisher.PublishAsync(events, ct);
    }
}

/// <summary>
/// Nombres estables de los eventos (por ejemplo <c>article.sent-to-review</c>) y su carga en JSON.
/// El nombre se deriva del tipo para no depender de espacios de nombres ni ensamblados.
/// </summary>
public static class DomainEventTypes
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly FrozenDictionary<string, Type> ByName = typeof(IDomainEvent).Assembly.GetTypes()
        .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IDomainEvent).IsAssignableFrom(t))
        .ToFrozenDictionary(NameOf, t => t, StringComparer.Ordinal);

    public static string NameOf(Type type)
    {
        var name = type.Name;
        var dot = name.Length;
        // El primer segmento PascalCase es el agregado: ArticleSentToReview → article.sent-to-review
        for (var i = 1; i < name.Length; i++)
        {
            if (char.IsUpper(name[i])) { dot = i; break; }
        }

        var builder = new StringBuilder(name[..dot].ToLowerInvariant());
        if (dot < name.Length)
        {
            builder.Append('.');
            for (var i = dot; i < name.Length; i++)
            {
                if (char.IsUpper(name[i]) && i > dot) builder.Append('-');
                builder.Append(char.ToLowerInvariant(name[i]));
            }
        }

        return builder.ToString();
    }

    public static string Serialize(IDomainEvent domainEvent) =>
        JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), Json);

    public static IDomainEvent? Deserialize(string name, string payload) =>
        ByName.TryGetValue(name, out var type)
            ? (IDomainEvent?)JsonSerializer.Deserialize(payload, type, Json)
            : null;
}

/// <summary>Entrega un evento a todos sus manejadores registrados.</summary>
public sealed class DomainEventDispatcher(IServiceProvider services)
{
    public async Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default)
    {
        var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
        var method = handlerType.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.HandleAsync))!;

        foreach (var handler in services.GetServices(handlerType))
        {
            await (Task)method.Invoke(handler, [domainEvent, ct])!;
        }
    }
}

public static class DomainEventRegistration
{
    /// <summary>Registra los manejadores de eventos de un ensamblado y el despachador.</summary>
    public static IServiceCollection AddDomainEventHandlers(this IServiceCollection services, System.Reflection.Assembly assembly)
    {
        services.AddScoped<DomainEventDispatcher>();

        foreach (var type in assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }))
        {
            foreach (var service in type.GetInterfaces()
                         .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDomainEventHandler<>)))
            {
                services.AddScoped(service, type);
            }
        }

        return services;
    }
}
