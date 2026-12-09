using MongoDB.Bson;
using MongoDB.Driver;

namespace Infrastructure.Persistence;

/// <summary>
/// Impide que un entorno que no sea producción use la base de datos de producción.
/// Cada base guarda en <c>_environment</c> si es de producción o de desarrollo; fuera de
/// producción se comprueba esa marca antes de crear índices, migrar o sembrar datos.
/// </summary>
public static class DatabaseEnvironmentGuard
{
    public const string CollectionName = "_environment";
    public const string Production = "production";
    public const string Development = "development";

    private const string MarkerId = "environment";
    private const string GuideReference = "docs/operacion/base-de-datos-desarrollo.md";

    /// <summary>
    /// En producción marca la base como <c>production</c>. En el resto de entornos solo
    /// continúa si la base está marcada como <c>development</c> o está vacía (y entonces la
    /// marca); si no, lanza <see cref="DatabaseEnvironmentGuardException"/> sin escribir nada.
    /// </summary>
    /// <param name="database">Base de datos que va a usar la aplicación.</param>
    /// <param name="isProduction">Si la aplicación se ejecuta en el entorno <c>Production</c>.</param>
    /// <param name="claimAsDevelopment">
    /// Permite marcar como desarrollo una base sin marca que ya tiene datos (por ejemplo, una
    /// copia restaurada de producción). No tiene efecto sobre una base marcada como producción.
    /// </param>
    /// <returns>Descripción del resultado para el registro de arranque.</returns>
    public static async Task<string> EnsureAsync(
        IMongoDatabase database,
        bool isProduction,
        bool claimAsDevelopment,
        CancellationToken cancellationToken = default)
    {
        var markers = database.GetCollection<BsonDocument>(CollectionName);

        if (isProduction)
        {
            await WriteMarkerAsync(markers, Production, cancellationToken);
            return "Base de datos marcada como producción.";
        }

        var current = await ReadMarkerAsync(markers, cancellationToken);

        switch (current)
        {
            case Development:
                return "Base de datos de desarrollo verificada.";

            case Production:
                throw new DatabaseEnvironmentGuardException(
                    $"La base de datos '{database.DatabaseNamespace.DatabaseName}' está marcada como PRODUCCIÓN " +
                    "y este entorno no es de producción. El arranque se detiene para no modificar datos reales. " +
                    $"Usa una base de desarrollo (guía: {GuideReference}).");

            case not null:
                throw new DatabaseEnvironmentGuardException(
                    $"La base de datos '{database.DatabaseNamespace.DatabaseName}' tiene una marca de entorno " +
                    $"desconocida ('{current}'). Revisa la colección '{CollectionName}' (guía: {GuideReference}).");
        }

        if (await ContainsDataAsync(database, cancellationToken) && !claimAsDevelopment)
        {
            throw new DatabaseEnvironmentGuardException(
                $"La base de datos '{database.DatabaseNamespace.DatabaseName}' contiene datos y no está marcada " +
                "como de desarrollo; podría ser la de producción. El arranque se detiene sin escribir nada. " +
                "Si es una copia para desarrollo, arranca una vez con MongoDB:ClaimAsDevelopment=true " +
                $"(guía: {GuideReference}).");
        }

        await WriteMarkerAsync(markers, Development, cancellationToken);
        return "Base de datos marcada como desarrollo.";
    }

    private static async Task<string?> ReadMarkerAsync(
        IMongoCollection<BsonDocument> markers,
        CancellationToken cancellationToken)
    {
        var marker = await markers
            .Find(Builders<BsonDocument>.Filter.Eq("_id", MarkerId))
            .FirstOrDefaultAsync(cancellationToken);

        if (marker is null)
            return null;

        // Una marca sin nombre válido se trata como desconocida, nunca como ausente.
        return marker.TryGetValue("name", out var name) && name.IsString ? name.AsString : string.Empty;
    }

    private static Task WriteMarkerAsync(
        IMongoCollection<BsonDocument> markers,
        string environment,
        CancellationToken cancellationToken) =>
        markers.ReplaceOneAsync(
            Builders<BsonDocument>.Filter.Eq("_id", MarkerId),
            new BsonDocument
            {
                { "_id", MarkerId },
                { "name", environment },
                { "markedAt", DateTime.UtcNow }
            },
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);

    private static async Task<bool> ContainsDataAsync(
        IMongoDatabase database,
        CancellationToken cancellationToken)
    {
        using var cursor = await database.ListCollectionNamesAsync(cancellationToken: cancellationToken);
        var names = await cursor.ToListAsync(cancellationToken);

        foreach (var name in names)
        {
            if (name == CollectionName || name.StartsWith("system.", StringComparison.Ordinal))
                continue;

            var count = await database
                .GetCollection<BsonDocument>(name)
                .EstimatedDocumentCountAsync(cancellationToken: cancellationToken);

            if (count > 0)
                return true;
        }

        return false;
    }
}

/// <summary>El entorno de la aplicación no coincide con la marca de la base de datos.</summary>
public sealed class DatabaseEnvironmentGuardException(string message) : Exception(message);
