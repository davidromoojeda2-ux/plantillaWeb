using EphemeralMongo;

namespace Web.IntegrationTests.Infraestructura;

/// <summary>
/// Un único <c>mongod</c> efímero para todo el ensamblado de pruebas. Cada fixture usa su
/// propia base de datos. El proceso se detiene solo cuando termina la ejecución de pruebas.
/// </summary>
internal static class MongoServer
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static IMongoRunner? _runner;

    public static async Task<string> GetConnectionStringAsync()
    {
        if (_runner is not null)
            return _runner.ConnectionString;

        await Gate.WaitAsync();
        try
        {
            _runner ??= await MongoRunner.RunAsync(new MongoRunnerOptions
            {
                // Los binarios de MongoDB 8 no arrancan en Windows 10 (0xC0000139); la versión 7
                // es compatible con el driver y basta para estas pruebas. En Linux (CI) se usa la 8.
                Version = OperatingSystem.IsWindows() ? MongoVersion.V7 : MongoVersion.V8,
                AdditionalArguments =
                [
                    "--quiet",
                    "--wiredTigerCacheSizeGB", "0.25",
                    "--setParameter", "diagnosticDataCollectionEnabled=false"
                ],
                ConnectionTimeout = TimeSpan.FromSeconds(60)
            });

            return _runner.ConnectionString;
        }
        finally
        {
            Gate.Release();
        }
    }
}
