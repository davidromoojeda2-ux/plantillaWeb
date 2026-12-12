using Domain.Solar;

namespace Application.Solar;

public enum ConsumptionPattern
{
    Daytime,
    Spread,
    Night
}

public enum RoofPitch
{
    Flat,
    Normal,
    Steep
}

public enum RoofOrientation
{
    South,
    SouthEast,
    SouthWest,
    East,
    West
}

/// <summary>Superficie donde van las placas. La cubierta plana no tiene orientación: las placas miran al sur.</summary>
public readonly record struct RoofSurface(RoofPitch Pitch, RoofOrientation Orientation)
{
    public static readonly RoofSurface FlatRoof = new(RoofPitch.Flat, RoofOrientation.South);

    /// <summary>Todas las superficies que ofrece la calculadora.</summary>
    public static IReadOnlyList<RoofSurface> All { get; } =
    [
        FlatRoof,
        .. from pitch in new[] { RoofPitch.Normal, RoofPitch.Steep }
           from orientation in Enum.GetValues<RoofOrientation>()
           select new RoofSurface(pitch, orientation)
    ];
}

/// <summary>Localidad con datos solares: la capital representa a su provincia.</summary>
public sealed record SolarLocation(string Id, string Province, string Town, double Latitude, double Longitude);

/// <summary>Origen de los datos solares. La atribución debe verse donde se muestren los resultados.</summary>
public sealed record SolarDataSource(string Version, string Name, string Attribution, string Url, DateOnly ObtainedOn);

/// <summary>Producción solar por localidad y superficie. No llama a servicios externos.</summary>
public interface ISolarProductionCatalog
{
    SolarDataSource Source { get; }

    IReadOnlyList<SolarLocation> Locations { get; }

    /// <returns><c>null</c> si la localidad no existe.</returns>
    SolarProduction? Find(string locationId, RoofSurface surface);
}

/// <summary>Precios, costes y curvas vigentes, con su fuente y su revisión.</summary>
public interface ISolarParametersSource
{
    SolarParameterSet Get();
}

public sealed record SolarParameterSet(
    string Version,
    string? ReviewedBy,
    DateOnly? ReviewedOn,
    SolarParameters Values,
    IReadOnlyDictionary<ConsumptionPattern, ConsumptionProfile> Profiles,
    IReadOnlyList<SolarAssumption> Assumptions)
{
    /// <summary>Solo cuenta como revisado si constan la persona y la fecha.</summary>
    public bool IsReviewed => !string.IsNullOrWhiteSpace(ReviewedBy) && ReviewedOn is not null;
}

/// <summary>Supuesto del cálculo. Si lo aporta el visitante, no lleva fuente.</summary>
public sealed record SolarAssumption(
    string Id, string Label, decimal Value, string Unit, bool? VatIncluded,
    string? SourceName, string? SourceUrl, DateOnly? CheckedOn, bool ProvidedByVisitor = false);

/// <summary>Supuestos que el visitante puede sustituir o que dependen de sus datos, y años de cambio que explican el saldo.</summary>
public static class SolarAssumptionIds
{
    public const string EnergyPrice = "precioEnergia";
    public const string SurplusPrice = "precioExcedentes";
    public const string ContractedKw = "potenciaContratada";
    public const string InverterReplacementYear = "anoCambioInversor";
    public const string BatteryReplacementYear = "anoCambioBateria";
    public const string BatteryCost = "costeBateria";
    public const string BatteryCapacity = "capacidadBateria";
    public const string BatteryPower = "potenciaBateria";
    public const string BatteryEfficiency = "rendimientoBateria";
    public const string BatteryReplacementCost = "costeCambioBateria";

    /// <summary>Supuestos que solo cuentan si hay batería.</summary>
    public static readonly IReadOnlySet<string> BatteryOnly = new HashSet<string>
    {
        BatteryCost, BatteryCapacity, BatteryPower, BatteryEfficiency, BatteryReplacementYear, BatteryReplacementCost
    };
}
