using System.Collections.Concurrent;
using Application.Solar;
using Infrastructure.Solar;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Web.IntegrationTests.Infraestructura;

/// <summary>La aplicación con la calculadora solar encendida.</summary>
internal static class SolarCalculatorHost
{
    /// <summary>Encendida y con las cifras firmadas, salvo que <paramref name="settings"/> diga otra cosa.</summary>
    public static WebApplicationFactory<Program> WithSolarCalculator(
        this SiteFactory factory, params (string Key, string Value)[] settings) => factory.WithSolarCalculator(signed: true, settings);

    public static WebApplicationFactory<Program> WithSolarCalculator(
        this SiteFactory factory, bool signed, params (string Key, string Value)[] settings) =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                settings.Prepend(("SolarCalculator:Enabled", "true")).Select(s => KeyValuePair.Create(s.Item1, (string?)s.Item2))));
            builder.ConfigureTestServices(services => services.AddSingleton<ISolarParametersSource>(new Parameters(signed)));
        });

    /// <summary>
    /// El 10 de diciembre de 2026 a mediodía: las ayudas vigentes, y con ellas la página y el resultado, no
    /// cambian con el día en que se pasan las pruebas.
    /// </summary>
    public static WebApplicationFactory<Program> WithFixedClock(this WebApplicationFactory<Program> factory) =>
        factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(new FixedClock())));

    public static HttpClient CreatePublic(this WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(SiteFactory.BaseUrl), AllowAutoRedirect = false });

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    }

    /// <summary>Las cifras reales con una firma de prueba, o sin ninguna.</summary>
    private sealed class Parameters(bool signed) : ISolarParametersSource
    {
        private readonly SolarParameterSet _parameters = new EmbeddedSolarParametersFile().Get() with
        {
            ReviewedBy = signed ? "Persona de prueba" : null,
            ReviewedOn = signed ? new DateOnly(2025, 3, 10) : null
        };

        public ValueTask<SolarParameterSet> GetAsync(CancellationToken ct = default) => ValueTask.FromResult(_parameters);
    }
}

/// <summary>Guarda en memoria todo lo que registra la aplicación.</summary>
internal sealed class LogRecorder : ILoggerProvider, ILogger
{
    public ConcurrentQueue<string> Lines { get; } = new();

    public ILogger CreateLogger(string categoryName) => this;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Lines.Enqueue($"{formatter(state, exception)} {exception}");
    public void Dispose() { }
}
