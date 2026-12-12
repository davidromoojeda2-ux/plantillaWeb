using System.Text.Json;

namespace Infrastructure.Solar;

/// <summary>Lectura de los JSON incrustados de la calculadora solar.</summary>
internal static class EmbeddedData
{
    public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static Stream Open(string resourceName) =>
        typeof(EmbeddedData).Assembly.GetManifestResourceStream(resourceName)
        ?? throw new InvalidDataException($"Falta el recurso incrustado «{resourceName}».");
}
