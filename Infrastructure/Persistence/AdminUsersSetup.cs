using Application.Security;
using Domain.Entities;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Infrastructure.Persistence;

/// <summary>Migración de las cuentas del panel y alta del primer administrador.</summary>
public static class AdminUsersSetup
{
    public const string InitialPasswordKey = "Admin:InitialPassword";
    private const string InitialUsername = "admin";

    public static async Task EnsureAsync(
        MongoDbContext context, IPasswordHasher hasher, string? configuredPassword, bool isProduction, ILogger logger)
    {
        await MigrateAsync(context, logger);

        if (await context.Users.CountDocumentsAsync(FilterDefinition<AdminUser>.Empty) > 0)
            return;

        var password = string.IsNullOrWhiteSpace(configuredPassword) ? null : configuredPassword;
        if (password is null && isProduction)
        {
            logger.LogCritical(
                "No hay cuentas en el panel y falta {Key}: no se crea ninguna. Define una contraseña inicial de al menos {Min} caracteres y reinicia.",
                InitialPasswordKey, PasswordRules.MinLength);
            return;
        }

        if (password is not null && PasswordRules.Check(password, InitialUsername) is { } reason)
        {
            logger.LogCritical("No se crea el administrador: {Key} no es válida. {Reason}", InitialPasswordKey, reason);
            return;
        }

        var admin = AdminUser.Create(
            InitialUsername, "admin@portalnoticias.com", "Administrador del sistema", AdminRole.Administrador,
            hasher.Hash(password ?? PasswordRules.KnownInitialPassword), DateTime.UtcNow);
        await context.Users.InsertOneAsync(admin);
        logger.LogInformation("Creada la cuenta {Username}. Habrá que cambiar su contraseña en el primer acceso.", admin.Username);
    }

    /// <summary>
    /// Las cuentas anteriores a los roles podían hacerlo todo: siguen como administrador. Solo toca las que
    /// no tienen sello de sesión, así que repetirla no cambia nada.
    /// </summary>
    private static async Task MigrateAsync(MongoDbContext context, ILogger logger)
    {
        var users = context.Database.GetCollection<BsonDocument>(context.Users.CollectionNamespace.CollectionName);
        var legacy = Builders<BsonDocument>.Filter.Exists(nameof(AdminUser.SecurityStamp), false);
        var ids = await users.Find(legacy).Project(Builders<BsonDocument>.Projection.Include("_id")).ToListAsync();

        foreach (var id in ids)
        {
            await users.UpdateOneAsync(
                Builders<BsonDocument>.Filter.Eq("_id", id["_id"]) & legacy,
                Builders<BsonDocument>.Update
                    .Set(nameof(AdminUser.Role), nameof(AdminRole.Administrador))
                    .Set(nameof(AdminUser.SecurityStamp), Guid.NewGuid().ToString("N")));
        }

        if (ids.Count > 0)
            logger.LogInformation("Cuentas del panel migradas a roles como administrador: {Count}.", ids.Count);
    }
}
