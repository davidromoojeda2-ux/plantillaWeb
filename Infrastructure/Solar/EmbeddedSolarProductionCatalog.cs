using System.Text.Json;
using Application.Solar;
using Domain.Solar;

namespace Infrastructure.Solar;

/// <summary>
/// Datos de PVGIS incrustados en el ensamblado. Se leen en la primera consulta y no se llama a PVGIS.
/// Los genera <c>tools/solar/generar_produccion.py</c>; no se editan a mano.
/// </summary>
public sealed class EmbeddedSolarProductionCatalog : ISolarProductionCatalog
{
    private const string ResourceName = "Infrastructure.Solar.Data.produccion-solar.json";

    private readonly Lazy<Content> _content = new(Load);

    public SolarDataSource Source => _content.Value.Source;

    public IReadOnlyList<SolarLocation> Locations => _content.Value.Locations;

    public SolarProduction? Find(string locationId, RoofSurface surface) =>
        _content.Value.Surfaces.TryGetValue((locationId, Key(surface)), out var data) ? data.Production : null;

    /// <summary>Producción anual que declara PVGIS, para comprobar los días tipo.</summary>
    internal double PvgisAnnualKwh(string locationId, RoofSurface surface) =>
        _content.Value.Surfaces[(locationId, Key(surface))].Annual;

    internal static Stream OpenData() => EmbeddedData.Open(ResourceName);

    private static string Key(RoofSurface surface) => surface.Pitch == RoofPitch.Flat
        ? "plana"
        : $"{Orientation(surface.Orientation)}-{(surface.Pitch == RoofPitch.Normal ? 30 : 45)}";

    private static string Orientation(RoofOrientation orientation) => orientation switch
    {
        RoofOrientation.South => "sur",
        RoofOrientation.SouthEast => "sureste",
        RoofOrientation.SouthWest => "suroeste",
        RoofOrientation.East => "este",
        RoofOrientation.West => "oeste",
        _ => throw new ArgumentOutOfRangeException(nameof(orientation))
    };

    private static Content Load()
    {
        using var stream = OpenData();
        var file = JsonSerializer.Deserialize<DataFile>(stream, EmbeddedData.Json)
            ?? throw new InvalidDataException("Los datos solares están vacíos.");

        return new Content(
            new SolarDataSource(file.Version, file.Fuente.Nombre, file.Fuente.Atribucion, file.Fuente.Url, file.Fuente.Fecha),
            file.Localidades
                .Select(l => new SolarLocation(l.Id, l.Provincia, l.Localidad, l.Latitud, l.Longitud))
                .ToList(),
            file.Localidades
                .SelectMany(l => l.Superficies.Select(s => (Key: (l.Id, s.Key), s.Value)))
                .ToDictionary(s => s.Key, s => (s.Value.Anual, ToProduction(s.Value))));
    }

    private static SolarProduction ToProduction(Surface surface) => new(surface.Meses
        .Select(month => (IReadOnlyList<TypicalDay>)month.Select(ToDay).ToList())
        .ToList());

    private static TypicalDay ToDay(Day day)
    {
        var hours = new double[SolarProduction.HoursPerDay];
        for (var i = 0; i < day.Wh.Length; i++)
            hours[day.Desde + i] = day.Wh[i] / 1000;
        return new TypicalDay(day.Dias, hours);
    }

    private sealed record Content(
        SolarDataSource Source,
        IReadOnlyList<SolarLocation> Locations,
        IReadOnlyDictionary<(string Location, string Surface), (double Annual, SolarProduction Production)> Surfaces);

    private sealed record DataFile(string Version, SourceInfo Fuente, List<Location> Localidades);

    private sealed record SourceInfo(string Nombre, string Atribucion, string Url, DateOnly Fecha);

    private sealed record Location(
        string Id, string Provincia, string Localidad, double Latitud, double Longitud, Dictionary<string, Surface> Superficies);

    private sealed record Surface(double Anual, Day[][] Meses);

    private sealed record Day(double Dias, int Desde, double[] Wh);
}
