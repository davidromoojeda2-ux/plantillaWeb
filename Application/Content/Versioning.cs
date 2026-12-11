namespace Application.Content;

/// <summary>Marca de versión de un contenido: su fecha de actualización, con la precisión que guarda MongoDB.</summary>
internal static class Versioning
{
    public static bool SameInstant(DateTime a, DateTime b) =>
        Truncate(a) == Truncate(b);

    public static string StaleMessage(string content) =>
        $"Alguien ha guardado este {content} después de que lo abrieras. Revisa lo nuevo o guarda encima si quieres conservar tu versión.";

    private static long Truncate(DateTime value) =>
        (value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value).Ticks / TimeSpan.TicksPerMillisecond;
}
