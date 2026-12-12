using System.Text.RegularExpressions;
using Domain.Common;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>Sitios donde puede ir una unidad de anuncio.</summary>
public enum AdPlacement { Portada, Listados, CuerpoArticulo, FinalArticulo, LateralArticulo, Calculadora, BloqueAnuncio }

public enum AdDevices { Todos, Movil, Escritorio }

/// <summary>Consentimiento que necesita un script para cargarse.</summary>
public enum ScriptConsent { Necesaria, Analitica, Publicidad }

public enum CspMode { Desactivada, SoloInforme, Activa }

/// <summary>Unidad de anuncio de AdSense.</summary>
public sealed record AdUnit
{
    public string Name { get; init; } = string.Empty;
    public string Slot { get; init; } = string.Empty;
    public AdPlacement Placement { get; init; }

    /// <summary>Solo en el cuerpo del artículo. Sin valor, ante la sección más cercana a la mitad.</summary>
    public int? AfterParagraph { get; init; }

    public AdDevices Devices { get; init; }
    public bool Active { get; init; }

    public bool SharesDeviceWith(AdUnit other) =>
        Devices == AdDevices.Todos || other.Devices == AdDevices.Todos || Devices == other.Devices;
}

public sealed record SiteVerification(string Name, string Content);

/// <summary>Script de Google cargado por URL. Nunca contiene código.</summary>
public sealed record CustomScript
{
    public string Name { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public bool InHead { get; init; }
    public ScriptConsent Consent { get; init; } = ScriptConsent.Publicidad;
    public bool Active { get; init; }
}

/// <summary>Publicidad y etiquetas de Google del sitio público (ADR-007).</summary>
public sealed partial record AdvertisingConfig
{
    private const int MaxUnits = 30;
    private const int MaxScripts = 10;
    private const int MaxAdsTxtLines = 200;

    /// <summary>EEE, Reino Unido y Suiza: siempre con consentimiento previo.</summary>
    public static readonly IReadOnlyList<string> MandatoryConsentRegions =
    [
        "AT", "BE", "BG", "HR", "CY", "CZ", "DK", "EE", "FI", "FR", "DE", "GR", "HU", "IE", "IT",
        "LV", "LT", "LU", "MT", "NL", "PL", "PT", "RO", "SK", "SI", "ES", "SE", "IS", "LI", "NO",
        "GB", "CH"
    ];

    public static readonly IReadOnlyList<string> VerificationNames =
    [
        "google-site-verification", "google-adsense-account", "msvalidate.01",
        "facebook-domain-verification", "p:domain_verify"
    ];

    /// <summary>Dominios de los que se admiten scripts y, si el dominio la impone, su categoría.</summary>
    public static readonly IReadOnlyDictionary<string, ScriptConsent?> ScriptHosts = new Dictionary<string, ScriptConsent?>
    {
        ["pagead2.googlesyndication.com"] = ScriptConsent.Publicidad,
        ["tpc.googlesyndication.com"] = ScriptConsent.Publicidad,
        ["googleads.g.doubleclick.net"] = ScriptConsent.Publicidad,
        ["adservice.google.com"] = ScriptConsent.Publicidad,
        ["www.google-analytics.com"] = ScriptConsent.Analitica,
        ["www.googletagmanager.com"] = null,
        ["fundingchoicesmessages.google.com"] = null
    };

    /// <summary>Editor de AdSense, <c>pub-</c> y 16 dígitos.</summary>
    public string PublisherId { get; init; } = string.Empty;

    /// <summary>Script de AdSense en todas las páginas (anuncios automáticos) o solo donde hay unidades.</summary>
    public bool AdSenseOnAllPages { get; init; }

    public IReadOnlyList<AdUnit> Units { get; init; } = [];
    public string? GtmContainerId { get; init; }
    public string? AnalyticsId { get; init; }

    /// <summary>Se suman a <see cref="MandatoryConsentRegions"/>.</summary>
    public IReadOnlyList<string> ExtraConsentRegions { get; init; } = [];

    public IReadOnlyList<SiteVerification> Verifications { get; init; } = [];

    /// <summary>Líneas de ads.txt además de la del editor.</summary>
    public IReadOnlyList<string> AdsTxtLines { get; init; } = [];

    public IReadOnlyList<CustomScript> Scripts { get; init; } = [];
    public CspMode Csp { get; init; }

    /// <summary>Valores que el sitio tenía escritos en el código antes de la fase 4.</summary>
    public static AdvertisingConfig Initial { get; } = new()
    {
        PublisherId = "pub-6449877021454477",
        AdSenseOnAllPages = true,
        GtmContainerId = "GTM-PMSZK9SR"
    };

    public string AdClient => "ca-" + PublisherId;

    public IEnumerable<string> ConsentRegions => MandatoryConsentRegions.Concat(ExtraConsentRegions);

    public string AdsTxt => string.Join('\n', AdsTxtLines.Prepend(PublisherAdsTxtLine));

    private string PublisherAdsTxtLine => $"google.com, {PublisherId}, DIRECT, f08c47fec0942fa0";

    /// <summary>Copia con los datos limpios. Lanza <see cref="DomainValidationException"/> si algo no es válido.</summary>
    public AdvertisingConfig Validated()
    {
        var publisher = (PublisherId ?? string.Empty).Trim().ToLowerInvariant();
        if (publisher.StartsWith("ca-", StringComparison.Ordinal)) publisher = publisher[3..];
        Require(PublisherPattern().IsMatch(publisher),
            "El editor de AdSense debe ser «pub-» y 16 dígitos.", nameof(PublisherId));

        var config = this with
        {
            PublisherId = publisher,
            GtmContainerId = Tag(GtmContainerId, GtmPattern(), "El contenedor de GTM debe ser como GTM-ABC1234.", nameof(GtmContainerId)),
            AnalyticsId = Tag(AnalyticsId, AnalyticsPattern(), "El identificador de GA4 debe ser como G-ABC1234567.", nameof(AnalyticsId)),
            ExtraConsentRegions = Regions(ExtraConsentRegions),
            Verifications = Verifications.Select(Verification).Distinct().ToList(),
            Units = ValidUnits(Units),
            Scripts = ValidScripts(Scripts),
            Csp = Enum.IsDefined(Csp) ? Csp : CspMode.Desactivada
        };
        return config with { AdsTxtLines = ValidAdsTxt(AdsTxtLines, config.PublisherAdsTxtLine) };
    }

    private static string? Tag(string? value, Regex pattern, string message, string property)
    {
        var id = value?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(id)) return null;
        Require(pattern.IsMatch(id), message, property);
        return id;
    }

    private static List<string> Regions(IEnumerable<string> regions)
    {
        var codes = regions.Select(r => r.Trim().ToUpperInvariant()).Where(r => r.Length > 0)
            .Distinct().Except(MandatoryConsentRegions).ToList();
        foreach (var code in codes)
            Require(RegionPattern().IsMatch(code), $"«{code}» no es un código de región, como BR o US-CA.", nameof(ExtraConsentRegions));
        return codes;
    }

    private static SiteVerification Verification(SiteVerification item)
    {
        var content = item.Content?.Trim() ?? string.Empty;
        Require(VerificationNames.Contains(item.Name), $"La verificación «{item.Name}» no está permitida.", nameof(Verifications));
        Require(VerificationPattern().IsMatch(content),
            $"Pega solo el código de {item.Name}, sin la etiqueta HTML.", nameof(Verifications));
        return new SiteVerification(item.Name, content);
    }

    private static List<AdUnit> ValidUnits(IReadOnlyList<AdUnit> units)
    {
        Require(units.Count <= MaxUnits, $"Se admiten {MaxUnits} unidades como máximo.", nameof(Units));
        var valid = units.Select(unit =>
        {
            var name = Name(unit.Name, "unidad", nameof(Units));
            var slot = unit.Slot?.Trim() ?? string.Empty;
            Require(SlotPattern().IsMatch(slot), $"El número de la unidad «{name}» debe tener de 8 a 12 dígitos.", nameof(Units));
            Require(Enum.IsDefined(unit.Placement) && Enum.IsDefined(unit.Devices), $"La unidad «{name}» no tiene una ubicación válida.", nameof(Units));
            var after = unit.Placement == AdPlacement.CuerpoArticulo ? unit.AfterParagraph : null;
            Require(after is null or (>= 1 and <= 50), $"El párrafo de la unidad «{name}» debe estar entre 1 y 50.", nameof(Units));
            return unit with { Name = name, Slot = slot, AfterParagraph = after };
        }).ToList();

        var active = valid.Where(u => u.Active).ToList();
        for (var i = 0; i < active.Count; i++)
        {
            var clash = active.Skip(i + 1).FirstOrDefault(u =>
                u.Placement == active[i].Placement && u.AfterParagraph == active[i].AfterParagraph && u.SharesDeviceWith(active[i]));
            Require(clash is null, $"«{active[i].Name}» y «{clash?.Name}» coinciden en el mismo sitio y dispositivo.", nameof(Units));
        }

        return valid;
    }

    private static List<CustomScript> ValidScripts(IReadOnlyList<CustomScript> scripts)
    {
        Require(scripts.Count <= MaxScripts, $"Se admiten {MaxScripts} scripts como máximo.", nameof(Scripts));
        return scripts.Select(script =>
        {
            var name = Name(script.Name, "script", nameof(Scripts));
            var text = script.Url?.Trim() ?? string.Empty;
            Require(text.Length <= 500 && Uri.TryCreate(text, UriKind.Absolute, out var uri)
                    && uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && uri.UserInfo.Length == 0 && uri.Fragment.Length == 0
                    && ScriptHosts.ContainsKey(uri.IdnHost),
                $"La dirección del script «{name}» debe empezar por https:// y ser de un dominio de Google permitido.", nameof(Scripts));

            var url = new Uri(text);
            Require(Enum.IsDefined(script.Consent) && (ScriptHosts[url.IdnHost] is not { } category || category == script.Consent),
                $"El script «{name}» debe ir en la categoría {ScriptHosts[url.IdnHost]?.ToString().ToLowerInvariant()}, por su dominio.", nameof(Scripts));
            return script with { Name = name, Url = url.AbsoluteUri };
        }).ToList();
    }

    private static List<string> ValidAdsTxt(IEnumerable<string> lines, string publisherLine)
    {
        var valid = lines.Select(l => l.Trim()).Where(l => l.Length > 0).Distinct().Where(l => l != publisherLine).ToList();
        Require(valid.Count <= MaxAdsTxtLines, $"ads.txt admite {MaxAdsTxtLines} líneas adicionales como máximo.", nameof(AdsTxtLines));
        foreach (var line in valid)
            Require(line.Length <= 200 && AdsTxtPattern().IsMatch(line),
                $"La línea de ads.txt «{line}» no es válida. Debe ser: dominio, cuenta, DIRECT o RESELLER, y opcionalmente el certificado.", nameof(AdsTxtLines));
        return valid;
    }

    private static string Name(string? value, string what, string property)
    {
        var name = value?.Trim() ?? string.Empty;
        Require(name.Length is > 0 and <= 60, $"Cada {what} necesita un nombre de 60 caracteres como máximo.", property);
        return name;
    }

    private static void Require(bool condition, string message, string property)
    {
        if (!condition) throw new DomainValidationException(message, property);
    }

    // \z y no $: $ admite un salto de línea final.
    [GeneratedRegex(@"^pub-[0-9]{16}\z")] private static partial Regex PublisherPattern();
    [GeneratedRegex(@"^GTM-[A-Z0-9]{4,12}\z")] private static partial Regex GtmPattern();
    [GeneratedRegex(@"^G-[A-Z0-9]{6,14}\z")] private static partial Regex AnalyticsPattern();
    [GeneratedRegex(@"^[A-Z]{2}(-[A-Z0-9]{1,3})?\z")] private static partial Regex RegionPattern();
    [GeneratedRegex(@"^[A-Za-z0-9_\-=.]{4,200}\z")] private static partial Regex VerificationPattern();
    [GeneratedRegex(@"^[0-9]{8,12}\z")] private static partial Regex SlotPattern();

    [GeneratedRegex(@"^([a-z0-9-]+\.)+[a-z]{2,}\s*,\s*[^\s,#;]+\s*,\s*(DIRECT|RESELLER)(\s*,\s*[a-z0-9]+)?\z", RegexOptions.IgnoreCase)]
    private static partial Regex AdsTxtPattern();
}

/// <summary>
/// Versión guardada de la publicidad. La vigente es la de número más alto; el número único impide que dos
/// guardados a la vez se pisen.
/// </summary>
public sealed class AdvertisingVersion
{
    public const int MaxVersions = 50;

    public string Id { get; private set; } = EntityId.New();
    public int Number { get; private set; }

    /// <summary>Interruptor de emergencia. Va aparte de la configuración: guardarla no lo cambia.</summary>
    public bool AdsEnabled { get; private set; } = true;

    public AdvertisingConfig Config { get; private set; } = AdvertisingConfig.Initial;
    public DateTime? At { get; private set; }
    public string? ActorName { get; private set; }

    /// <summary>Lo que se usa mientras nadie haya guardado nada.</summary>
    public static AdvertisingVersion Initial { get; } = new();

    public AdvertisingVersion Next(AdvertisingConfig config, string actorName, DateTime now) =>
        new() { Number = Number + 1, AdsEnabled = AdsEnabled, Config = config.Validated(), At = now, ActorName = actorName };

    public AdvertisingVersion WithAds(bool enabled, string actorName, DateTime now) =>
        new() { Number = Number + 1, AdsEnabled = enabled, Config = Config, At = now, ActorName = actorName };
}
