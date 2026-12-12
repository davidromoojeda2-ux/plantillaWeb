using Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

public sealed class DatabaseEnvironmentGuardTests : IAsyncLifetime
{
    private IMongoDatabase _database = null!;

    public async Task InitializeAsync()
    {
        var client = new MongoClient(await MongoServer.GetConnectionStringAsync());
        _database = client.GetDatabase("guardian_" + Guid.NewGuid().ToString("N")[..12]);
    }

    public Task DisposeAsync() =>
        _database.Client.DropDatabaseAsync(_database.DatabaseNamespace.DatabaseName);

    [Fact]
    public async Task Una_base_vacia_fuera_de_produccion_se_marca_como_desarrollo()
    {
        await DatabaseEnvironmentGuard.EnsureAsync(_database, isProduction: false, claimAsDevelopment: false);

        Assert.Equal(DatabaseEnvironmentGuard.Development, await ReadMarkerAsync());
    }

    [Fact]
    public async Task Una_base_de_produccion_detiene_el_arranque_sin_escribir()
    {
        await WriteMarkerAsync(DatabaseEnvironmentGuard.Production);
        var collectionsBefore = await ListCollectionsAsync();

        await Assert.ThrowsAsync<DatabaseEnvironmentGuardException>(() =>
            DatabaseEnvironmentGuard.EnsureAsync(_database, isProduction: false, claimAsDevelopment: false));

        Assert.Equal(DatabaseEnvironmentGuard.Production, await ReadMarkerAsync());
        Assert.Equal(collectionsBefore, await ListCollectionsAsync());
    }

    [Fact]
    public async Task Reclamar_como_desarrollo_no_afecta_a_una_base_de_produccion()
    {
        await WriteMarkerAsync(DatabaseEnvironmentGuard.Production);

        await Assert.ThrowsAsync<DatabaseEnvironmentGuardException>(() =>
            DatabaseEnvironmentGuard.EnsureAsync(_database, isProduction: false, claimAsDevelopment: true));

        Assert.Equal(DatabaseEnvironmentGuard.Production, await ReadMarkerAsync());
    }

    [Fact]
    public async Task Una_base_sin_marca_con_datos_detiene_el_arranque_sin_marcarla()
    {
        await _database.GetCollection<BsonDocument>("articles").InsertOneAsync(new BsonDocument("title", "real"));

        await Assert.ThrowsAsync<DatabaseEnvironmentGuardException>(() =>
            DatabaseEnvironmentGuard.EnsureAsync(_database, isProduction: false, claimAsDevelopment: false));

        Assert.Null(await ReadMarkerAsync());
    }

    [Fact]
    public async Task Una_copia_sin_marca_se_puede_reclamar_como_desarrollo()
    {
        await _database.GetCollection<BsonDocument>("articles").InsertOneAsync(new BsonDocument("title", "copia"));

        await DatabaseEnvironmentGuard.EnsureAsync(_database, isProduction: false, claimAsDevelopment: true);

        Assert.Equal(DatabaseEnvironmentGuard.Development, await ReadMarkerAsync());
    }

    [Fact]
    public async Task Una_marca_desconocida_detiene_el_arranque()
    {
        await WriteMarkerAsync("staging-viejo");

        await Assert.ThrowsAsync<DatabaseEnvironmentGuardException>(() =>
            DatabaseEnvironmentGuard.EnsureAsync(_database, isProduction: false, claimAsDevelopment: false));
    }

    [Fact]
    public async Task Produccion_siempre_marca_su_base_como_produccion()
    {
        await WriteMarkerAsync(DatabaseEnvironmentGuard.Development);

        await DatabaseEnvironmentGuard.EnsureAsync(_database, isProduction: true, claimAsDevelopment: false);

        Assert.Equal(DatabaseEnvironmentGuard.Production, await ReadMarkerAsync());
    }

    [Fact]
    public async Task La_aplicacion_no_arranca_contra_una_base_con_datos_sin_marca_ni_escribe_en_ella()
    {
        var articles = _database.GetCollection<BsonDocument>("articles");
        await articles.InsertOneAsync(new BsonDocument("title", "real"));
        var collectionsBefore = await ListCollectionsAsync();

        await using var app = new AppAgainstDatabase(
            await MongoServer.GetConnectionStringAsync(), _database.DatabaseNamespace.DatabaseName);
        var error = Record.Exception(() => app.CreateClient());

        Assert.Contains(Chain(error), e => e is DatabaseEnvironmentGuardException);
        Assert.Equal(collectionsBefore, await ListCollectionsAsync());
        // Solo el índice _id_: el arranque se detuvo antes de crear índices o migrar.
        Assert.Single(await (await articles.Indexes.ListAsync()).ToListAsync());
    }

    private static IEnumerable<Exception> Chain(Exception? error)
    {
        for (var current = error; current is not null; current = current.InnerException)
            yield return current;
    }

    /// <summary>La aplicación completa, fuera de producción y sin reclamar la base como desarrollo.</summary>
    private sealed class AppAgainstDatabase(string connectionString, string databaseName)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["MongoDB:ConnectionString"] = connectionString,
                    ["MongoDB:DatabaseName"] = databaseName,
                    ["MongoDB:ClaimAsDevelopment"] = "false",
                    ["Storage:Provider"] = "Local",
                    ["Worker:Mode"] = "External"
                }));
        }
    }

    private IMongoCollection<BsonDocument> Markers =>
        _database.GetCollection<BsonDocument>(DatabaseEnvironmentGuard.CollectionName);

    private Task WriteMarkerAsync(string name) =>
        Markers.InsertOneAsync(new BsonDocument { { "_id", "environment" }, { "name", name } });

    private async Task<string?> ReadMarkerAsync()
    {
        var marker = await Markers.Find(Builders<BsonDocument>.Filter.Eq("_id", "environment")).FirstOrDefaultAsync();
        return marker?["name"].AsString;
    }

    private async Task<List<string>> ListCollectionsAsync()
    {
        var names = await (await _database.ListCollectionNamesAsync()).ToListAsync();
        names.Sort(StringComparer.Ordinal);
        return names;
    }
}
