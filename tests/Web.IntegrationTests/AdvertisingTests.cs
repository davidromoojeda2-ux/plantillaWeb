using System.Net;
using System.Text.RegularExpressions;
using Application.Advertising;
using Application.Common;
using Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Publicidad, ads.txt y CSP del sitio público (cambio <c>fase-4-publicidad</c>).</summary>
[Collection(SiteCollection.Name)]
public sealed partial class AdvertisingTests(SiteFactory factory) : IAsyncLifetime
{
    private const string Article = "/articulos/" + TestData.ArticuloSlug;

    private static AdUnit Unit(AdPlacement placement, string slot) =>
        new() { Name = placement.ToString(), Slot = slot, Placement = placement, Active = true };

    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>Las demás pruebas esperan los valores iniciales.</summary>
    public async Task DisposeAsync()
    {
        await SwitchAsync(true);
        await SaveAsync(AdvertisingConfig.Initial);
    }

    private async Task SaveAsync(AdvertisingConfig config)
    {
        using var scope = factory.CreateSystemScope();
        var current = await scope.ServiceProvider.GetRequiredService<IQueryHandler<GetAdvertisingQuery, AdvertisingAdminView>>()
            .HandleAsync(new GetAdvertisingQuery());
        if (AdvertisingChanges.Describe(current.Value.Current.Config, config).Count == 0) return;

        var saved = await scope.ServiceProvider.GetRequiredService<ICommandHandler<SaveAdvertisingCommand, AdvertisingVersion>>()
            .HandleAsync(new SaveAdvertisingCommand(current.Value.Current.Number, config));
        Assert.True(saved.IsSuccess, saved.Error?.Message);
    }

    private async Task SwitchAsync(bool enabled)
    {
        using var scope = factory.CreateSystemScope();
        var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<SetAdsEnabledCommand, AdvertisingVersion>>()
            .HandleAsync(new SetAdsEnabledCommand(enabled));
        Assert.True(result.IsSuccess, result.Error?.Message);
    }

    private async Task<string> GetAsync(string path)
    {
        using var client = factory.CreatePublicClient();
        return await client.GetStringAsync(path);
    }

    [Fact]
    public async Task Se_guarda_y_se_lee_completa_de_la_base()
    {
        var config = AdvertisingConfig.Initial with
        {
            Units = [Unit(AdPlacement.CuerpoArticulo, "1234567890") with { AfterParagraph = 2, Devices = AdDevices.Movil }],
            Verifications = [new SiteVerification("google-site-verification", "abc_123")],
            AdsTxtLines = ["ejemplo.com, 12345, RESELLER"],
            ExtraConsentRegions = ["BR"],
            Scripts = [new CustomScript { Name = "Extra", Url = "https://www.googletagmanager.com/a.js", Consent = ScriptConsent.Analitica, Active = true }],
            Csp = CspMode.SoloInforme
        };
        await SaveAsync(config);

        using var scope = factory.CreateSystemScope();
        var view = await scope.ServiceProvider.GetRequiredService<IQueryHandler<GetAdvertisingQuery, AdvertisingAdminView>>()
            .HandleAsync(new GetAdvertisingQuery());

        Assert.Empty(AdvertisingChanges.Describe(config, view.Value.Current.Config));
        Assert.Equal("Sistema", view.Value.Current.ActorName);
    }

    [Fact]
    public async Task Un_cambio_se_ve_al_momento_aunque_la_pagina_este_en_cache()
    {
        await GetAsync("/");
        await SaveAsync(AdvertisingConfig.Initial with
        {
            GtmContainerId = "GTM-NUEVO1",
            AnalyticsId = "G-ABC1234567",
            ExtraConsentRegions = ["BR"],
            Verifications = [new SiteVerification("google-site-verification", "abc_123")],
            AdsTxtLines = ["ejemplo.com, 12345, RESELLER"]
        });

        var html = await GetAsync("/");

        Assert.Contains("'GTM-NUEVO1'", html);
        Assert.DoesNotContain("GTM-PMSZK9SR", html);
        Assert.Contains("gtag/js?id=G-ABC1234567", html);
        Assert.Contains("'GB', 'CH', 'BR']", html);
        Assert.Contains("<meta name=\"google-site-verification\" content=\"abc_123\" />", html);
        Assert.EndsWith("\nejemplo.com, 12345, RESELLER", await GetAsync("/ads.txt"));
        Assert.True(html.IndexOf("gtag('consent', 'default'", StringComparison.Ordinal) < html.IndexOf("gtag/js", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Las_unidades_salen_en_su_sitio_con_el_hueco_etiquetado()
    {
        await SaveAsync(AdvertisingConfig.Initial with
        {
            AdSenseOnAllPages = false,
            Units =
            [
                Unit(AdPlacement.Portada, "1111111111"), Unit(AdPlacement.LateralArticulo, "2222222222"),
                Unit(AdPlacement.FinalArticulo, "3333333333"), Unit(AdPlacement.CuerpoArticulo, "4444444444") with { AfterParagraph = 1 }
            ]
        });

        var home = await GetAsync("/");
        Assert.Contains("data-ad-client=\"ca-pub-6449877021454477\" data-ad-slot=\"1111111111\"", home);
        Assert.Contains("data-adtest=\"on\"", home); // fuera de producción, anuncios de prueba
        Assert.Contains("aria-label=\"Publicidad\"", home);
        Assert.Contains("adsbygoogle.js", home);
        Assert.Contains("/js/ad-slots.js", home);

        var article = await GetAsync(Article);
        Assert.DoesNotContain("1111111111", article);
        Assert.True(article.IndexOf("4444444444", StringComparison.Ordinal) < article.IndexOf("3333333333", StringComparison.Ordinal));
        Assert.Contains("2222222222", article);

        // Sin unidades en la página, AdSense no se carga.
        var legal = await GetAsync("/info/politica-de-cookies");
        Assert.DoesNotContain("adsbygoogle.js", legal);
        Assert.DoesNotContain("ad-slots.js", legal);
    }

    [Fact]
    public async Task Solo_el_mensaje_de_Google_pide_consentimiento()
    {
        var html = await GetAsync("/");

        // El aviso propio está comentado (cambio consentimiento-solo-google).
        Assert.DoesNotContain("siteNotice", html);
        Assert.DoesNotContain("sitePreferences", html);
        Assert.DoesNotContain("site-preferences.js", html);
        Assert.DoesNotContain("unautonomo_cookie_consent_v1", html);
        Assert.DoesNotContain("data-site-preferences", html);

        // «Configurar cookies» reabre el mensaje de Google y sale oculto hasta que el RGPD se aplica.
        Assert.Contains("/js/dist/consentimiento/main.js", html);
        Assert.Contains("<li data-google-consent hidden><a class=\"site-footer__cookies\" href=\"/info/politica-de-cookies#preferencias\" data-google-consent-open>Configurar cookies</a></li>", html);

        // Dentro de las regiones con consentimiento previo todo denegado; fuera, publicidad y analítica permitidas.
        var defaults = ConsentDefaults().Matches(html).Select(match => match.Groups[1].Value).ToList();
        Assert.Equal(2, defaults.Count);
        Assert.Contains("region:", defaults[0]);
        Assert.DoesNotContain("'granted'", defaults[0].Split("functionality_storage")[0]);
        Assert.DoesNotContain("region:", defaults[1]);
        Assert.DoesNotContain("'denied'", defaults[1]);
    }

    [GeneratedRegex(@"gtag\('consent', 'default', \{(.*?)\}\);", RegexOptions.Singleline)]
    private static partial Regex ConsentDefaults();

    [Fact]
    public async Task Los_scripts_esperan_al_consentimiento()
    {
        CustomScript Make(string file, ScriptConsent consent) =>
            new() { Name = file, Url = $"https://www.googletagmanager.com/{file}.js", Consent = consent, Active = true };
        await SaveAsync(AdvertisingConfig.Initial with
        {
            Scripts = [Make("uno", ScriptConsent.Necesaria), Make("dos", ScriptConsent.Analitica), Make("tres", ScriptConsent.Publicidad),
                Make("cuatro", ScriptConsent.Necesaria) with { Active = false }]
        });

        var html = await GetAsync("/");

        Assert.Contains("<script async src=\"https://www.googletagmanager.com/uno.js\">", html);
        // Los de analítica se cargan directamente: sus cookies dependen de Consent Mode (consentimiento-solo-google).
        Assert.Contains("<script async src=\"https://www.googletagmanager.com/dos.js\">", html);
        Assert.Contains("<script type=\"text/plain\" data-ads-consent-script async src=\"https://www.googletagmanager.com/tres.js\">", html);
        Assert.DoesNotContain("cuatro.js", html);

        await SwitchAsync(false);
        html = await GetAsync("/");
        Assert.Contains("uno.js", html);
        Assert.DoesNotContain("tres.js", html);
    }

    [Fact]
    public async Task El_interruptor_quita_toda_la_publicidad()
    {
        await SaveAsync(AdvertisingConfig.Initial with { Units = [Unit(AdPlacement.Portada, "1111111111")] });
        await SwitchAsync(false);

        var html = await GetAsync("/");

        Assert.DoesNotContain("adsbygoogle", html);
        Assert.DoesNotContain("ad-slot", html);
        Assert.Contains("GTM-PMSZK9SR", html);
        Assert.Contains("pub-6449877021454477", await GetAsync("/ads.txt"));
    }

    [Fact]
    public async Task Sin_CSP_no_hay_politica_de_scripts_ni_nonce()
    {
        using var client = factory.CreatePublicClient();
        using var response = await client.GetAsync("/");

        // Queda la protección contra marcos, que no depende de este ajuste (cabeceras-seguridad).
        Assert.Equal("frame-ancestors 'self'", Assert.Single(response.Headers.GetValues("Content-Security-Policy")));
        Assert.DoesNotContain("nonce", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(CspMode.Activa, "Content-Security-Policy")]
    [InlineData(CspMode.SoloInforme, "Content-Security-Policy-Report-Only")]
    public async Task Cada_respuesta_lleva_su_nonce_tambien_desde_la_cache(CspMode mode, string header)
    {
        await SaveAsync(AdvertisingConfig.Initial with { Csp = mode, Units = [Unit(AdPlacement.Portada, "1111111111")] });
        using var client = factory.CreatePublicClient();

        using var first = await client.GetAsync("/");
        using var second = await client.GetAsync("/");
        Assert.True(second.Headers.Age.HasValue, "La segunda visita debe salir de la caché.");

        var nonces = new List<string>();
        foreach (var response in new[] { first, second })
        {
            var policy = Assert.Single(response.Headers.GetValues(header));
            Assert.EndsWith("frame-ancestors 'self'", Assert.Single(response.Headers.GetValues("Content-Security-Policy")));
            var nonce = NonceInPolicy().Match(policy).Groups[1].Value;
            nonces.Add(nonce);

            // Todo script que se ejecuta lleva el nonce de su propia cabecera.
            var scripts = ScriptTags().Matches(await response.Content.ReadAsStringAsync()).Select(m => m.Value)
                .Where(s => !s.Contains("application/ld+json")).ToList();
            Assert.True(scripts.Count >= 6);
            Assert.All(scripts, s => Assert.Contains($"nonce=\"{nonce}\"", s));
        }

        Assert.NotEqual(nonces[0], nonces[1]);
    }

    [Theory]
    [InlineData(Article)]
    [InlineData("/contacto")]
    [InlineData("/publicaciones")]
    [InlineData("/info/politica-de-cookies")]
    public async Task Con_CSP_ningun_script_queda_sin_nonce(string path)
    {
        await SaveAsync(AdvertisingConfig.Initial with { Csp = CspMode.Activa });
        using var client = factory.CreatePublicClient();
        using var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.All(ScriptTags().Matches(html).Select(m => m.Value).Where(s => !s.Contains("application/ld+json")),
            s => Assert.Contains("nonce=", s));
        Assert.DoesNotMatch(InlineHandler(), html);
    }

    [Fact]
    public async Task La_calculadora_funciona_con_CSP_y_solo_lleva_los_anuncios_de_su_ubicacion()
    {
        await SaveAsync(AdvertisingConfig.Initial with
        {
            Csp = CspMode.Activa,
            Units = [Unit(AdPlacement.Portada, "1111111111"), Unit(AdPlacement.Listados, "2222222222"), Unit(AdPlacement.Calculadora, "3333333333")]
        });
        using var client = factory.WithSolarCalculator().CreatePublic();

        var html = await client.GetStringAsync("/calculadora-solar");

        Assert.All(ScriptTags().Matches(html).Select(m => m.Value).Where(s => !s.Contains("application/ld+json")),
            s => Assert.Contains("nonce=", s));
        Assert.DoesNotMatch(InlineHandler(), html);
        Assert.Contains("3333333333", html);
        Assert.DoesNotContain("1111111111", html);
        Assert.DoesNotContain("2222222222", html);
        Assert.DoesNotContain("3333333333", await client.GetStringAsync("/"));
    }

    [Fact]
    public async Task La_CSP_no_afecta_al_panel()
    {
        await SaveAsync(AdvertisingConfig.Initial with { Csp = CspMode.Activa });
        using var admin = await AdminClient.SignInAsync(factory, AdminRole.Administrador);

        using var response = await admin.GetAsync("/admin/publicidad");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("script-src", Assert.Single(response.Headers.GetValues("Content-Security-Policy")));
        Assert.Contains("Publicidad y scripts", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
    }

    [GeneratedRegex("'nonce-([0-9A-F]{32})'")]
    private static partial Regex NonceInPolicy();

    [GeneratedRegex("<script[^>]*>")]
    private static partial Regex ScriptTags();

    [GeneratedRegex("<[a-z][^>]*\\son[a-z]+=\"")]
    private static partial Regex InlineHandler();
}
