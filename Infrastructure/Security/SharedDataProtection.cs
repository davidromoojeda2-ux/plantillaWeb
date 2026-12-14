using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Infrastructure.Security;

/// <summary>
/// Data Protection con las claves compartidas en MongoDB y, si hay certificado, cifradas en reposo (ADR-015).
/// Cifra la cookie de sesión del admin, los tokens antifalsificación y el estado de Blazor.
/// </summary>
public static class SharedDataProtection
{
    /// <summary>Fijo: si cambiara, las claves guardadas dejarían de valer y se cerrarían todas las sesiones.</summary>
    public const string ApplicationName = "unautonomo.com";

    /// <summary>PFX en base64, con clave privada RSA. En producción es un secreto de Dokploy.</summary>
    public const string CertificateKey = "DataProtection:Certificate";
    public const string CertificatePasswordKey = "DataProtection:CertificatePassword";

    /// <summary>Solo para salir de un apuro: deja arrancar producción sin certificado, con las claves en claro.</summary>
    public const string AllowPlainKeysKey = "DataProtection:AllowPlainKeys";

    /// <summary>
    /// En producción, sin certificado no arranca: con las claves en claro, quien pueda leer la base podría
    /// falsificar una sesión del admin. Con <c>start-first</c>, Swarm mantiene el contenedor anterior.
    /// </summary>
    public static IServiceCollection AddSharedDataProtection(
        this IServiceCollection services, IConfiguration configuration, bool isProduction)
    {
        var certificate = LoadCertificate(configuration);
        if (certificate is null && isProduction && !configuration.GetValue<bool>(AllowPlainKeysKey))
        {
            throw new InvalidOperationException(
                $"En producción hay que configurar {CertificateKey} y {CertificatePasswordKey} para cifrar las claves de la " +
                $"sesión (docs/operacion/despliegue-sin-corte.md). Para arrancar sin cifrarlas, {AllowPlainKeysKey}=true.");
        }

        var builder = services.AddDataProtection().SetApplicationName(ApplicationName);

        services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(provider =>
            new ConfigureOptions<KeyManagementOptions>(options => options.XmlRepository = new MongoXmlRepository(
                provider.GetRequiredService<MongoDbContext>().DataProtectionKeys, onlyEncryptedKeys: certificate is not null)));

        if (certificate is not null)
            builder.ProtectKeysWithCertificate(certificate);

        return services;
    }

    /// <summary>Si las claves nuevas se guardan cifradas. En producción solo es falso con <see cref="AllowPlainKeysKey"/>.</summary>
    public static bool KeysAreEncrypted(IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration[CertificateKey]);

    /// <summary>
    /// Un certificado que no sirve detiene el arranque: sin la clave privada, cada contenedor crearía claves
    /// que el siguiente no podría leer, y se volvería a cerrar la sesión en cada despliegue.
    /// </summary>
    private static X509Certificate2? LoadCertificate(IConfiguration configuration)
    {
        var pfx = configuration[CertificateKey];
        if (string.IsNullOrWhiteSpace(pfx)) return null;

        X509Certificate2 certificate;
        try
        {
            certificate = X509CertificateLoader.LoadPkcs12(
                Convert.FromBase64String(pfx), configuration[CertificatePasswordKey], X509KeyStorageFlags.EphemeralKeySet);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new InvalidOperationException(
                $"{CertificateKey} tiene que ser un PFX en base64 y {CertificatePasswordKey}, su contraseña.", ex);
        }

        using var privateKey = certificate.GetRSAPrivateKey();
        if (privateKey is not null) return certificate;

        certificate.Dispose();
        throw new InvalidOperationException($"El certificado de {CertificateKey} tiene que incluir su clave privada RSA.");
    }
}
