using Domain.Entities;

namespace Application.Advertising;

/// <summary>Explica en frases qué cambia entre dos configuraciones de publicidad.</summary>
public static class AdvertisingChanges
{
    public static IReadOnlyList<string> Describe(AdvertisingConfig before, AdvertisingConfig after)
    {
        var changes = new List<string>();

        Value("Editor de AdSense", before.PublisherId, after.PublisherId);
        if (before.AdSenseOnAllPages != after.AdSenseOnAllPages)
            changes.Add(after.AdSenseOnAllPages
                ? "AdSense se carga en todas las páginas."
                : "AdSense se carga solo en las páginas con unidades.");
        Value("Contenedor de GTM", before.GtmContainerId, after.GtmContainerId);
        Value("Identificador de GA4", before.AnalyticsId, after.AnalyticsId);
        Named("Unidad", before.Units, after.Units, u => u.Name);
        Named("Script", before.Scripts, after.Scripts, s => s.Name);
        Items("Regiones con consentimiento", before.ExtraConsentRegions, after.ExtraConsentRegions);
        Items("Verificaciones", before.Verifications.Select(Text), after.Verifications.Select(Text));
        Items("Líneas de ads.txt", before.AdsTxtLines, after.AdsTxtLines);
        if (before.Csp != after.Csp)
            changes.Add($"Política de seguridad (CSP): {CspLabel(before.Csp)} → {CspLabel(after.Csp)}.");

        return changes;

        void Value(string label, string? old, string? current)
        {
            if (old != current) changes.Add($"{label}: {old ?? "ninguno"} → {current ?? "ninguno"}.");
        }

        void Items(string label, IEnumerable<string> old, IEnumerable<string> current)
        {
            var (o, c) = (old.ToList(), current.ToList());
            var parts = c.Except(o).Select(x => $"añade {x}").Concat(o.Except(c).Select(x => $"quita {x}")).ToList();
            if (parts.Count > 0) changes.Add($"{label}: {string.Join("; ", parts)}.");
            else if (!o.SequenceEqual(c)) changes.Add($"{label}: cambia el orden.");
        }

        void Named<T>(string label, IReadOnlyList<T> old, IReadOnlyList<T> current, Func<T, string> name) where T : notnull
        {
            if (old.SequenceEqual(current)) return;

            // Por nombre y posición entre los del mismo nombre: los nombres pueden repetirse.
            var (o, c) = (Keyed(old, name), Keyed(current, name));
            var start = changes.Count;
            changes.AddRange(c.Keys.Except(o.Keys).Select(k => $"{label} nueva: {k.Name}."));
            changes.AddRange(o.Keys.Except(c.Keys).Select(k => $"{label} quitada: {k.Name}."));
            changes.AddRange(c.Keys.Intersect(o.Keys).Where(k => !c[k].Equals(o[k])).Select(k => $"{label} cambiada: {k.Name}."));
            if (changes.Count == start) changes.Add($"{label}: cambia el orden.");
        }
    }

    public static string CspLabel(CspMode mode) => mode switch
    {
        CspMode.SoloInforme => "solo informe",
        CspMode.Activa => "activa",
        _ => "desactivada"
    };

    private static string Text(SiteVerification v) => $"{v.Name}={v.Content}";

    private static Dictionary<(string Name, int Index), T> Keyed<T>(IReadOnlyList<T> items, Func<T, string> name) =>
        items.GroupBy(name).SelectMany(g => g.Select((item, i) => ((g.Key, i), item))).ToDictionary(p => p.Item1, p => p.item);
}
