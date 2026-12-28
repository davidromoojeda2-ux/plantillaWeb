using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Infrastructure.Persistence;
using Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>
/// En producción, las claves de Data Protection se guardan cifradas con un certificado que vive en un secreto
/// de Dokploy: una copia de la base no basta para falsificar una sesión (ADR-015).
/// </summary>
public sealed class ClavesCifradasTests : IAsyncLifetime
{
    private const string Contrasena = "contraseña del certificado de pruebas";
    private const string Proposito = "pruebas-claves-cifradas";

    private readonly string _baseDeDatos = $"claves_{Guid.NewGuid():N}"[..20];
    private readonly List<ServiceProvider> _procesos = [];
    private MongoDbContext _db = null!;

    public async Task InitializeAsync() =>
        _db = new MongoDbContext(Options.Create(new MongoDbSettings
        {
            ConnectionString = await MongoServer.GetConnectionStringAsync(),
            DatabaseName = _baseDeDatos
        }));

    public async Task DisposeAsync()
    {
        foreach (var proceso in _procesos) await proceso.DisposeAsync();
        await _db.Database.Client.DropDatabaseAsync(_baseDeDatos);
    }

    [Fact]
    public async Task Con_certificado_la_clave_se_guarda_cifrada_y_otra_instancia_la_lee()
    {
        var certificado = Certificado();

        var cifrado = Instancia(certificado).Protect("sesión");

        Assert.Equal("sesión", Instancia(certificado).Unprotect(cifrado));
        var clave = await _db.DataProtectionKeys.Find(FilterDefinition<DataProtectionKeyDocument>.Empty).SingleAsync();
        Assert.Contains("encryptedSecret", clave.Xml);
        Assert.DoesNotContain("<value>", clave.Xml);
    }

    [Fact]
    public async Task Sin_certificado_la_clave_se_guarda_en_claro()
    {
        Instancia(certificado: null).Protect("sesión");

        var clave = await _db.DataProtectionKeys.Find(FilterDefinition<DataProtectionKeyDocument>.Empty).SingleAsync();
        Assert.Contains("<value>", clave.Xml);
    }

    [Fact]
    public async Task Con_otro_certificado_las_sesiones_anteriores_caducan_pero_la_aplicacion_sigue()
    {
        var cifrado = Instancia(Certificado()).Protect("sesión");

        var conOtro = Instancia(Certificado());

        Assert.ThrowsAny<CryptographicException>(() => conOtro.Unprotect(cifrado));
        Assert.Equal("nueva", conOtro.Unprotect(conOtro.Protect("nueva")));
        Assert.Equal(2, await _db.DataProtectionKeys.CountDocumentsAsync(FilterDefinition<DataProtectionKeyDocument>.Empty));
    }

    [Fact]
    public async Task Si_el_certificado_llega_despues_la_clave_en_claro_deja_de_valer()
    {
        // Las claves antiguas siguen leyendo cookies: si la que se guardó en claro valiera, una copia de la
        // base bastaría para falsificar una sesión aunque ya haya certificado.
        var cifrado = Instancia(certificado: null).Protect("sesión");

        var conCertificado = Instancia(Certificado());

        Assert.ThrowsAny<CryptographicException>(() => conCertificado.Unprotect(cifrado));
        Assert.Equal("nueva", conCertificado.Unprotect(conCertificado.Protect("nueva")));
        Assert.Equal(2, await _db.DataProtectionKeys.CountDocumentsAsync(FilterDefinition<DataProtectionKeyDocument>.Empty));
    }

    [Theory]
    [InlineData("esto no es base64")]
    [InlineData("c2luIGNlcnRpZmljYWRv")]
    public void Un_certificado_que_no_se_puede_leer_detiene_el_arranque(string certificado) =>
        Assert.Throws<InvalidOperationException>(() => Instancia(certificado));

    [Fact]
    public void Un_certificado_sin_clave_privada_detiene_el_arranque() =>
        Assert.Throws<InvalidOperationException>(() => Instancia(Certificado(conClavePrivada: false)));

    [Fact]
    public void Una_contrasena_equivocada_detiene_el_arranque() =>
        Assert.Throws<InvalidOperationException>(() => Instancia(Certificado(), contrasena: "otra"));

    [Fact]
    public void Con_certificado_una_revocacion_sigue_valiendo()
    {
        var certificado = Certificado();
        var viejo = Proceso(certificado);
        var cifrado = Protector(viejo).Protect("sesión");

        viejo.GetRequiredService<IKeyManager>().RevokeAllKeys(DateTimeOffset.UtcNow, "prueba");

        Assert.ThrowsAny<CryptographicException>(() => Protector(Proceso(certificado)).Unprotect(cifrado));
    }

    // Con la clave en claro, quien lea la base puede falsificar una sesión: producción no arranca así sin decirlo.
    [Fact]
    public void En_produccion_sin_certificado_no_arranca() =>
        Assert.Throws<InvalidOperationException>(() => Proceso(certificado: null, produccion: true));

    [Fact]
    public void En_produccion_arranca_con_certificado_o_si_se_permiten_a_sabiendas_las_claves_en_claro()
    {
        var conCertificado = Protector(Proceso(Certificado(), produccion: true));
        Assert.Equal("sesión", conCertificado.Unprotect(conCertificado.Protect("sesión")));

        var enClaro = Protector(Proceso(certificado: null, produccion: true, permitirEnClaro: "true"));
        Assert.Equal("sesión", enClaro.Unprotect(enClaro.Protect("sesión")));
    }

    private IDataProtector Instancia(string? certificado, string contrasena = Contrasena) =>
        Protector(Proceso(certificado, contrasena));

    private static IDataProtector Protector(IServiceProvider proceso) =>
        proceso.GetRequiredService<IDataProtectionProvider>().CreateProtector(Proposito);

    /// <summary>Un proceso con sus claves en memoria, como un contenedor, contra la base de la prueba.</summary>
    private ServiceProvider Proceso(
        string? certificado, string contrasena = Contrasena, bool produccion = false, string? permitirEnClaro = null)
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [SharedDataProtection.CertificateKey] = certificado,
                [SharedDataProtection.CertificatePasswordKey] = contrasena,
                [SharedDataProtection.AllowPlainKeysKey] = permitirEnClaro
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_db);
        services.AddSharedDataProtection(configuracion, produccion);

        var proceso = services.BuildServiceProvider();
        _procesos.Add(proceso);
        return proceso;
    }

    /// <summary>Un PFX en base64, como el que se guarda en el secreto de Dokploy.</summary>
    private static string Certificado(bool conClavePrivada = true)
    {
        using var rsa = RSA.Create(2048);
        var peticion = new CertificateRequest("CN=unautonomo-pruebas", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificado = peticion.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        using var publico = X509CertificateLoader.LoadCertificate(certificado.RawData);

        return Convert.ToBase64String((conClavePrivada ? certificado : publico).Export(X509ContentType.Pfx, Contrasena));
    }
}
