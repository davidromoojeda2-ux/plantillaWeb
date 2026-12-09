namespace Infrastructure.Persistence;

/// <summary>
/// Configuración de conexión a MongoDB, enlazada desde appsettings.json bajo "MongoDB".
/// </summary>
public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = "portal_noticias";

    /// <summary>
    /// Marca como desarrollo una base sin marca que ya contiene datos (por ejemplo, una copia
    /// restaurada de producción). Solo se usa una vez y nunca afecta a una base de producción.
    /// Ver <see cref="DatabaseEnvironmentGuard"/>.
    /// </summary>
    public bool ClaimAsDevelopment { get; set; }
}
