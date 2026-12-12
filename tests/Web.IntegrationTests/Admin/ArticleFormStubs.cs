using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Application.Realtime;

namespace Web.IntegrationTests.Admin;

/// <summary>Un servicio de pruebas con solo los métodos que se usan: cualquier otro falla, y no se prueba por accidente.</summary>
internal class Stub<T> : DispatchProxy where T : class
{
    private readonly Dictionary<string, Func<object?[], object?>> _methods = [];

    public static T Of(params (string Method, Func<object?[], object?> Respond)[] methods)
    {
        var proxy = Create<T, Stub<T>>();
        foreach (var (method, respond) in methods) ((Stub<T>)(object)proxy)._methods[method] = respond;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (!_methods.TryGetValue(method!.Name, out var respond))
            throw new NotImplementedException($"{typeof(T).Name}.{method.Name} no está en el doble de la prueba.");

        var value = respond(args ?? []);
        var type = method.ReturnType;
        if (type == typeof(Task)) return Task.CompletedTask;
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
            return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(type.GetGenericArguments()[0]).Invoke(null, [value]);
        return value;
    }
}

/// <summary>El aviso de cambios de otras pestañas: la prueba lo empuja a mano.</summary>
internal sealed class ChangeStreamDouble : ICmsChangeStream
{
    private readonly Channel<CmsChangeEvent> _channel = Channel.CreateUnbounded<CmsChangeEvent>();

    public void Push(CmsModule module) =>
        _channel.Writer.TryWrite(new CmsChangeEvent(module, null, CmsChangeOperation.Updated, 1, DateTime.UtcNow));

    public async IAsyncEnumerable<CmsChangeEvent> SubscribeAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var change in _channel.Reader.ReadAllAsync(cancellationToken)) yield return change;
    }
}

/// <summary>Un reloj parado.</summary>
internal sealed class FixedTime(DateTime utc) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(utc, TimeSpan.Zero);
}
