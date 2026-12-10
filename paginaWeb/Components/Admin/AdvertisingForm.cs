using Domain.Entities;

namespace paginaWeb.Components.Admin;

/// <summary>Formulario editable de la publicidad. Las listas de texto van en una línea o separadas por comas.</summary>
public sealed class AdvertisingForm
{
    public string? PublisherId { get; set; }
    public bool AdSenseOnAllPages { get; set; }
    public string? GtmContainerId { get; set; }
    public string? AnalyticsId { get; set; }
    public string? Regions { get; set; }
    public string? AdsTxt { get; set; }
    public CspMode Csp { get; set; }
    public List<UnitRow> Units { get; } = [];
    public List<VerificationRow> Verifications { get; } = [];
    public List<ScriptRow> Scripts { get; } = [];

    public sealed class UnitRow
    {
        public string? Name { get; set; }
        public string? Slot { get; set; }
        public AdPlacement Placement { get; set; } = AdPlacement.CuerpoArticulo;
        public int? AfterParagraph { get; set; }
        public AdDevices Devices { get; set; }
        public bool Active { get; set; } = true;
    }

    public sealed class VerificationRow
    {
        public string Name { get; set; } = AdvertisingConfig.VerificationNames[0];
        public string? Content { get; set; }
    }

    public sealed class ScriptRow
    {
        public string? Name { get; set; }
        public string? Url { get; set; }
        public bool InHead { get; set; }
        public ScriptConsent Consent { get; set; } = ScriptConsent.Publicidad;
        public bool Active { get; set; } = true;
    }

    public static AdvertisingForm From(AdvertisingConfig config)
    {
        var form = new AdvertisingForm
        {
            PublisherId = config.PublisherId,
            AdSenseOnAllPages = config.AdSenseOnAllPages,
            GtmContainerId = config.GtmContainerId,
            AnalyticsId = config.AnalyticsId,
            Regions = string.Join(", ", config.ExtraConsentRegions),
            AdsTxt = string.Join('\n', config.AdsTxtLines),
            Csp = config.Csp
        };
        form.Units.AddRange(config.Units.Select(u => new UnitRow
        {
            Name = u.Name, Slot = u.Slot, Placement = u.Placement, AfterParagraph = u.AfterParagraph, Devices = u.Devices, Active = u.Active
        }));
        form.Verifications.AddRange(config.Verifications.Select(v => new VerificationRow { Name = v.Name, Content = v.Content }));
        form.Scripts.AddRange(config.Scripts.Select(s => new ScriptRow
        {
            Name = s.Name, Url = s.Url, InHead = s.InHead, Consent = s.Consent, Active = s.Active
        }));
        return form;
    }

    public AdvertisingConfig ToConfig() => new()
    {
        PublisherId = PublisherId ?? string.Empty,
        AdSenseOnAllPages = AdSenseOnAllPages,
        GtmContainerId = GtmContainerId,
        AnalyticsId = AnalyticsId,
        ExtraConsentRegions = (Regions ?? string.Empty).Split([',', ' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries),
        AdsTxtLines = (AdsTxt ?? string.Empty).Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries),
        Csp = Csp,
        Units = Units.Select(u => new AdUnit
        {
            Name = u.Name ?? string.Empty, Slot = u.Slot ?? string.Empty, Placement = u.Placement,
            AfterParagraph = u.AfterParagraph, Devices = u.Devices, Active = u.Active
        }).ToList(),
        Verifications = Verifications.Select(v => new SiteVerification(v.Name, v.Content ?? string.Empty)).ToList(),
        Scripts = Scripts.Select(s => new CustomScript
        {
            Name = s.Name ?? string.Empty, Url = s.Url ?? string.Empty, InHead = s.InHead, Consent = s.Consent, Active = s.Active
        }).ToList()
    };
}
