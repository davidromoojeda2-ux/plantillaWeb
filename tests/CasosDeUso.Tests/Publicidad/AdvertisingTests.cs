using Application.Advertising;
using Application.Common;
using Application.Interfaces;
using Application.Security;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CasosDeUso.Tests.Publicidad;

/// <summary>Configuración de publicidad (cambio <c>fase-4-publicidad</c>).</summary>
public sealed class AdvertisingTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);
    private static readonly AdvertisingConfig Valid = AdvertisingConfig.Initial;
    private static readonly AdUnit Unit = new() { Name = "Cuerpo", Slot = "1234567890", Placement = AdPlacement.CuerpoArticulo, Active = true };
    private static readonly CustomScript Script = new() { Name = "Extra", Url = "https://www.googletagmanager.com/a.js", Active = true };

    private readonly Repository _repository = new();
    private readonly FixedClock _clock = new(Now);
    private readonly Mock<IAuditTrail> _audit = new();
    private readonly AdvertisingReader _reader;

    public AdvertisingTests() => _reader = new AdvertisingReader(
        new ServiceCollection().AddSingleton<IAdvertisingRepository>(_repository).BuildServiceProvider()
            .GetRequiredService<IServiceScopeFactory>(), _clock, NullLogger<AdvertisingReader>.Instance);

    private Task<Result<AdvertisingVersion>> SaveAsync(AdvertisingConfig config, int baseNumber = 0) =>
        new SaveAdvertisingHandler(_repository, _reader, FakeActor.User(AdminRole.Administrador), _audit.Object, _clock)
            .HandleAsync(new SaveAdvertisingCommand(baseNumber, config));

    private Task<Result<AdvertisingVersion>> SetAdsAsync(bool enabled) =>
        new SetAdsEnabledHandler(_repository, _reader, FakeActor.User(AdminRole.Administrador), _audit.Object, _clock)
            .HandleAsync(new SetAdsEnabledCommand(enabled));

    private static void Rejects(AdvertisingConfig config, string property) =>
        Assert.Equal(property, Assert.Throws<DomainValidationException>(() => config.Validated()).PropertyName);

    [Fact]
    public void Los_valores_iniciales_son_los_que_tenia_el_codigo()
    {
        Assert.Equal("google.com, pub-6449877021454477, DIRECT, f08c47fec0942fa0", Valid.Validated().AdsTxt);
        Assert.Equal("ca-pub-6449877021454477", Valid.AdClient);
        Assert.Equal("GTM-PMSZK9SR", Valid.GtmContainerId);
        Assert.Equal(CspMode.Desactivada, Valid.Csp);
    }

    [Theory]
    [InlineData("")]
    [InlineData("pub-123")]
    [InlineData("pub-6449877021454477'><script>")]
    [InlineData("pub-6449877021454477x")]
    public void Rechaza_editores_de_AdSense_no_validos(string id) =>
        Rejects(Valid with { PublisherId = id }, nameof(AdvertisingConfig.PublisherId));

    [Fact]
    public void Limpia_los_identificadores()
    {
        var config = (Valid with { PublisherId = " ca-pub-6449877021454477 ", GtmContainerId = "gtm-abc123", AnalyticsId = " " }).Validated();

        Assert.Equal("pub-6449877021454477", config.PublisherId);
        Assert.Equal("GTM-ABC123", config.GtmContainerId);
        Assert.Null(config.AnalyticsId);
    }

    [Theory]
    [InlineData("http://www.googletagmanager.com/a.js")]
    [InlineData("https://www.googletagmanager.com.malo.example/a.js")]
    [InlineData("https://www.googletagmanager.com@malo.example/a.js")]
    [InlineData("https://usuario@www.googletagmanager.com/a.js")]
    [InlineData("https://www.googletagmanager.com:8443/a.js")]
    [InlineData("https://google.com/a.js")]
    [InlineData("//www.googletagmanager.com/a.js")]
    [InlineData("javascript:alert(1)")]
    [InlineData("<script src=\"https://www.googletagmanager.com/a.js\"></script>")]
    public void Rechaza_scripts_fuera_de_los_dominios_permitidos(string url) =>
        Rejects(Valid with { Scripts = [Script with { Url = url }] }, nameof(AdvertisingConfig.Scripts));

    [Fact]
    public void Un_dominio_de_anuncios_no_puede_saltarse_el_consentimiento()
    {
        var ads = Script with { Url = "https://pagead2.googlesyndication.com/a.js", Consent = ScriptConsent.Necesaria };
        Rejects(Valid with { Scripts = [ads] }, nameof(AdvertisingConfig.Scripts));
        (Valid with { Scripts = [ads with { Consent = ScriptConsent.Publicidad }] }).Validated();
    }

    [Fact]
    public void La_direccion_de_un_script_no_puede_llevar_comillas()
    {
        var config = (Valid with { Scripts = [Script with { Url = "https://www.googletagmanager.com/a.js?x=\"><b>" }] }).Validated();
        Assert.DoesNotContain('"', config.Scripts[0].Url);
        Assert.DoesNotContain('<', config.Scripts[0].Url);
    }

    [Fact]
    public void Dos_unidades_activas_no_comparten_sitio_y_dispositivo()
    {
        var mobile = Unit with { Devices = AdDevices.Movil };
        Rejects(Valid with { Units = [Unit, mobile] }, nameof(AdvertisingConfig.Units));

        (Valid with { Units = [mobile, Unit with { Devices = AdDevices.Escritorio }] }).Validated();
        (Valid with { Units = [Unit, mobile with { AfterParagraph = 3 }] }).Validated();
        (Valid with { Units = [Unit, mobile with { Active = false }] }).Validated();
    }

    [Fact]
    public void Las_regiones_obligatorias_se_mantienen()
    {
        var config = (Valid with { ExtraConsentRegions = ["es", " br ", "BR", "US-CA"] }).Validated();

        Assert.Equal(["BR", "US-CA"], config.ExtraConsentRegions);
        Assert.Equal(AdvertisingConfig.MandatoryConsentRegions, config.ConsentRegions.Take(32));
        Rejects(Valid with { ExtraConsentRegions = ["'];alert(1)"] }, nameof(AdvertisingConfig.ExtraConsentRegions));
    }

    [Theory]
    [InlineData("ejemplo.com, 123, OTRO")]
    [InlineData("ejemplo.com, 123")]
    [InlineData("sin-dominio, 123, DIRECT")]
    public void Rechaza_lineas_de_ads_txt_mal_escritas(string line) =>
        Rejects(Valid with { AdsTxtLines = [line] }, nameof(AdvertisingConfig.AdsTxtLines));

    [Fact]
    public void Ads_txt_no_repite_la_linea_del_editor()
    {
        var config = (Valid with { AdsTxtLines = [Valid.AdsTxt, "ejemplo.com, 12345, RESELLER", "ejemplo.com, 12345, RESELLER"] }).Validated();
        Assert.Equal(Valid.AdsTxt + "\nejemplo.com, 12345, RESELLER", config.AdsTxt);
    }

    [Theory]
    [InlineData("robots", "noindex")]
    [InlineData("google-site-verification", "<meta name=\"x\">")]
    public void Solo_admite_verificaciones_conocidas_y_sin_HTML(string name, string content) =>
        Rejects(Valid with { Verifications = [new(name, content)] }, nameof(AdvertisingConfig.Verifications));

    [Fact]
    public async Task Guardar_crea_una_version_y_se_aplica_al_momento()
    {
        Assert.Equal(0, (await _reader.GetCurrentAsync()).Number);

        var saved = await SaveAsync(Valid with { Units = [Unit] });

        Assert.Equal(1, saved.Value.Number);
        Assert.Equal("ana", saved.Value.ActorName);
        Assert.Same(saved.Value, await _reader.GetCurrentAsync());
        _audit.Verify(a => a.RecordAsync(
            AuditAction.AdvertisingChanged, saved.Value.Id, It.Is<string>(s => s.Contains("Cuerpo")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Guardar_sobre_una_version_antigua_da_conflicto()
    {
        await SaveAsync(Valid with { Units = [Unit] });

        var second = await SaveAsync(Valid with { GtmContainerId = null }, baseNumber: 0);

        Assert.Equal(ErrorType.Conflict, second.Error!.Type);
        Assert.Single(_repository.Versions);
    }

    [Fact]
    public async Task Guardar_sin_cambios_no_crea_version()
    {
        Assert.Equal(ErrorType.Validation, (await SaveAsync(Valid)).Error!.Type);
        Assert.Empty(_repository.Versions);
    }

    [Fact]
    public async Task Guardar_no_enciende_la_publicidad_apagada()
    {
        Assert.False((await SetAdsAsync(false)).Value.AdsEnabled);
        var saved = await SaveAsync(Valid with { Units = [Unit] }, baseNumber: 1);
        Assert.False(saved.Value.AdsEnabled);

        var enabled = await SetAdsAsync(true);
        Assert.True(enabled.Value.AdsEnabled);
        Assert.Equal([Unit], enabled.Value.Config.Units);
    }

    [Fact]
    public async Task Apagar_no_falla_si_otra_persona_guarda_a_la_vez()
    {
        _repository.BeforeAppend = () => _repository.Versions.Add(AdvertisingVersion.Initial.Next(Valid with { Units = [Unit] }, "eva", Now));

        var off = await SetAdsAsync(false);

        Assert.Equal(2, off.Value.Number);
        Assert.Equal([Unit], off.Value.Config.Units);
    }

    [Fact]
    public async Task Si_falla_la_base_se_usa_la_ultima_configuracion()
    {
        await SetAdsAsync(false);
        _repository.Fails = true;
        _clock.Advance(TimeSpan.FromMinutes(5));

        Assert.False((await _reader.GetCurrentAsync()).AdsEnabled);
    }

    [Fact]
    public async Task Los_cambios_de_otro_proceso_se_ven_al_caducar_la_lectura()
    {
        await _reader.GetCurrentAsync();
        _repository.Versions.Add(AdvertisingVersion.Initial.WithAds(false, "eva", Now));
        Assert.True((await _reader.GetCurrentAsync()).AdsEnabled);

        _clock.Advance(AdvertisingReader.Lifetime);

        Assert.False((await _reader.GetCurrentAsync()).AdsEnabled);
    }

    [Fact]
    public void Describe_los_cambios()
    {
        var after = Valid with { GtmContainerId = null, Units = [Unit], ExtraConsentRegions = ["BR"], Csp = CspMode.SoloInforme };

        Assert.Equal(
        [
            "Contenedor de GTM: GTM-PMSZK9SR → ninguno.", "Unidad nueva: Cuerpo.", "Regiones con consentimiento: añade BR.",
            "Política de seguridad (CSP): desactivada → solo informe."
        ], AdvertisingChanges.Describe(Valid, after));
        Assert.Equal(["Unidad cambiada: Cuerpo."], AdvertisingChanges.Describe(after, after with { Units = [Unit with { Active = false }] }));
        Assert.Empty(AdvertisingChanges.Describe(after, after with { Units = [Unit with { }] }));
    }

    private sealed class Repository : IAdvertisingRepository
    {
        public List<AdvertisingVersion> Versions { get; } = [];
        public bool Fails { get; set; }
        public Action? BeforeAppend { get; set; }

        public Task<AdvertisingVersion?> GetLatestAsync(CancellationToken ct = default) =>
            Fails ? throw new TimeoutException() : Task.FromResult(Versions.MaxBy(v => v.Number));

        public Task<List<AdvertisingVersion>> GetAllAsync(CancellationToken ct = default) =>
            Task.FromResult(Versions.OrderByDescending(v => v.Number).ToList());

        public Task<bool> TryAppendAsync(AdvertisingVersion version, CancellationToken ct = default)
        {
            BeforeAppend?.Invoke();
            BeforeAppend = null;
            if (Versions.Any(v => v.Number == version.Number)) return Task.FromResult(false);
            Versions.Add(version);
            return Task.FromResult(true);
        }
    }
}
