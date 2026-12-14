using Domain.Entities;
using Domain.Solar;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace Infrastructure.Persistence;

/// <summary>
/// Contexto central de MongoDB. Expone colecciones tipadas para todas las entidades del dominio.
/// Registrar como Singleton en el contenedor DI.
/// </summary>
public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    static MongoDbContext() => MongoClassMaps.Register();

    public MongoDbContext(IOptions<MongoDbSettings> settings)
    {
        var connStr = string.IsNullOrWhiteSpace(settings.Value.ConnectionString)
            ? "mongodb://localhost:27017"
            : settings.Value.ConnectionString;
        var dbName = string.IsNullOrWhiteSpace(settings.Value.DatabaseName)
            ? "portal_noticias"
            : settings.Value.DatabaseName;

        var client = new MongoClient(connStr);
        _database = client.GetDatabase(dbName);
    }

    /// <summary>Base de datos activa, útil para migraciones que operan sobre BSON crudo.</summary>
    public IMongoDatabase Database => _database;

    public IMongoCollection<Category> Categories =>
        _database.GetCollection<Category>("categories");

    public IMongoCollection<Article> Articles =>
        _database.GetCollection<Article>("articles");

    public IMongoCollection<Comment> Comments =>
        _database.GetCollection<Comment>("comments");

    public IMongoCollection<Visitor> Visitors =>
        _database.GetCollection<Visitor>("visitors");

    public IMongoCollection<InformativePage> Pages =>
        _database.GetCollection<InformativePage>("pages");

    public IMongoCollection<ImageMetadata> Images =>
        _database.GetCollection<ImageMetadata>("images");

    public IMongoCollection<DocumentMetadata> Documents =>
        _database.GetCollection<DocumentMetadata>("documents");

    public IMongoCollection<AdminUser> Users =>
        _database.GetCollection<AdminUser>("users");

    public IMongoCollection<AutomationRun> AutomationRuns =>
        _database.GetCollection<AutomationRun>("automation_runs");

    public IMongoCollection<AutomationSettings> AutomationSettings =>
        _database.GetCollection<AutomationSettings>("automation_settings");

    public IMongoCollection<OutboxMessage> Outbox =>
        _database.GetCollection<OutboxMessage>("outbox");

    /// <summary>Bloqueos distribuidos entre la web y el worker (ADR-004).</summary>
    public IMongoCollection<BackgroundJobs.DistributedLockDocument> Locks =>
        _database.GetCollection<BackgroundJobs.DistributedLockDocument>("locks");

    /// <summary>Claves de API de los agentes y sus llamadas (ADR-008).</summary>
    public IMongoCollection<ApiKey> ApiKeys =>
        _database.GetCollection<ApiKey>("api_keys");

    public IMongoCollection<ApiKeyCall> ApiKeyCalls =>
        _database.GetCollection<ApiKeyCall>("api_key_calls");

    /// <summary>Acciones sensibles del panel.</summary>
    public IMongoCollection<AuditEntry> AuditLog =>
        _database.GetCollection<AuditEntry>("audit_log");

    public IMongoCollection<Redirect> Redirects =>
        _database.GetCollection<Redirect>("redirects");

    public IMongoCollection<Author> Authors =>
        _database.GetCollection<Author>("authors");

    public IMongoCollection<ContentVersion> ContentVersions =>
        _database.GetCollection<ContentVersion>("content_versions");

    /// <summary>Versiones de la publicidad y las etiquetas (ADR-007).</summary>
    public IMongoCollection<AdvertisingVersion> Advertising =>
        _database.GetCollection<AdvertisingVersion>("ad_settings");

    /// <summary>Versiones aprobadas de las cifras de la calculadora (ADR-013).</summary>
    public IMongoCollection<SolarFigureVersion> SolarFigures =>
        _database.GetCollection<SolarFigureVersion>("solar_figures");

    /// <summary>Cambios de cifras propuestos por personas o agentes, pendientes o resueltos (ADR-013).</summary>
    public IMongoCollection<SolarFigureProposal> SolarFigureProposals =>
        _database.GetCollection<SolarFigureProposal>("solar_figure_proposals");

    public IMongoCollection<SiteSettings> SiteSettings =>
        _database.GetCollection<SiteSettings>("site_settings");

    /// <summary>Claves de la cookie de sesión, los formularios y Blazor, compartidas por todos los contenedores (ADR-015).</summary>
    public IMongoCollection<Security.DataProtectionKeyDocument> DataProtectionKeys =>
        _database.GetCollection<Security.DataProtectionKeyDocument>("data_protection_keys");
}
