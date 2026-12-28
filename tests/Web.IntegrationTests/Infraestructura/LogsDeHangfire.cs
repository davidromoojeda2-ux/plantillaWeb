using Hangfire;
using Hangfire.AspNetCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Web.IntegrationTests.Infraestructura;

/// <summary>
/// Hangfire guarda su proveedor de logs en un estático (<see cref="GlobalConfiguration"/>) y cada contenedor de
/// servicios pone el suyo al configurar Hangfire: la web al arrancar (<c>UseHangfireDashboard</c>), el worker al pedir
/// su primer servicio de Hangfire. En producción hay un contenedor por proceso. En las pruebas conviven varios, y al
/// cerrar uno el estático se quedaba con su <c>LoggerFactory</c> liberado: lo siguiente que registrara Hangfire en otro
/// host fallaba con <see cref="ObjectDisposedException"/>, según el orden de las pruebas.
/// </summary>
internal static class LogsDeHangfire
{
    private static readonly Lock Cerrojo = new();
    private static readonly List<ILoggerFactory> Abiertos = [];

    /// <summary>
    /// Al cerrarse este contenedor, el estático vuelve al último contenedor abierto que configuró Hangfire, como si
    /// este no hubiera existido; si no queda ninguno, a un proveedor que no escribe nada. Se llama después de
    /// registrar Hangfire.
    /// </summary>
    public static IServiceCollection DevolverLogsDeHangfireAlCerrar(this IServiceCollection services)
    {
        var registro = services.LastOrDefault(d => d.ServiceType == typeof(IGlobalConfiguration) && !d.IsKeyedService)
            ?? throw new InvalidOperationException("Hangfire no está registrado: llama a esto después de AddHangfire.");
        var configurar = registro.ImplementationFactory
            ?? throw new InvalidOperationException("Hangfire ya no configura su estático con una factoría: revisa LogsDeHangfire.");

        services.Remove(registro);
        services.AddSingleton<Anotacion>();
        services.AddSingleton<IGlobalConfiguration>(sp =>
        {
            // Aquí Hangfire pone en el estático el LoggerFactory de este contenedor.
            var configuracion = (IGlobalConfiguration)configurar(sp);
            sp.GetRequiredService<Anotacion>();
            return configuracion;
        });
        return services;
    }

    /// <summary>
    /// Se crea justo después de que el contenedor configure Hangfire y el contenedor la libera al cerrarse, antes que a
    /// su <c>LoggerFactory</c> (los libera en orden inverso al de creación), arranque o no el host.
    /// </summary>
    private sealed class Anotacion : IDisposable
    {
        private readonly ILoggerFactory _logs;

        public Anotacion(ILoggerFactory logs)
        {
            _logs = logs;
            lock (Cerrojo) Abiertos.Add(logs);
        }

        public void Dispose()
        {
            lock (Cerrojo)
            {
                Abiertos.Remove(_logs);
                GlobalConfiguration.Configuration.UseLogProvider(
                    new AspNetCoreLogProvider(Abiertos.Count > 0 ? Abiertos[^1] : NullLoggerFactory.Instance));
            }
        }
    }
}
