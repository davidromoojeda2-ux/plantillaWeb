using System.Text.Json;
using Application.Solar;
using Domain.Solar;

namespace Infrastructure.Solar;

/// <summary>
/// Precios, costes, curvas y ayudas incrustados en el ensamblado: la versión 0 de las cifras (ADR-011, ADR-013).
/// Las versiones aprobadas en el admin se superponen a este archivo y se validan igual. La lectura falla si
/// falta un dato o no es creíble, y dice cuál.
/// </summary>
public sealed class EmbeddedSolarParametersFile : ISolarParametersFile
{
    private const string ResourceName = "Infrastructure.Solar.Data.parametros-solares.json";

    private static readonly Dictionary<string, ConsumptionPattern> Patterns = new()
    {
        ["dia"] = ConsumptionPattern.Daytime,
        ["repartido"] = ConsumptionPattern.Spread,
        ["noche"] = ConsumptionPattern.Night
    };

    private static readonly Dictionary<string, PropertyType> Properties = new()
    {
        ["casa"] = PropertyType.House,
        ["piso"] = PropertyType.Flat,
        ["negocio"] = PropertyType.Business
    };

    private readonly Lazy<ParametersFile> _file = new(() =>
    {
        using var stream = OpenData();
        return Deserialize(stream);
    });

    private readonly Lazy<SolarParameterSet> _parameters;
    private readonly Lazy<SolarFigureVersion> _initial;

    public EmbeddedSolarParametersFile()
    {
        _parameters = new(() => Build(_file.Value));
        _initial = new(() =>
        {
            _ = _parameters.Value; // solo un archivo válido da una versión 0
            return InitialOf(_file.Value);
        });
    }

    /// <summary>Las cifras del archivo, sin ninguna versión encima.</summary>
    public SolarParameterSet Get() => _parameters.Value;

    public SolarFigureVersion Initial => _initial.Value;

    /// <summary>
    /// Toma del archivo todo lo que la versión no cambia. Lo que la versión trae y el archivo ya no tiene se
    /// ignora; lo que el archivo trae nuevo vale lo del archivo.
    /// </summary>
    public SolarParameterSet Compose(SolarFigureVersion version)
    {
        var file = _file.Value;
        var values = file.Valores?.ToDictionary(v => v.Key, v => version.Values.TryGetValue(v.Key, out var figure)
            ? v.Value with { Valor = figure.Value, Fuente = figure.Source, Url = figure.Url, Consultado = figure.ConsultedOn }
            : v.Value);
        var aids = file.Ayudas?.Select(a => a.Id is not null && version.Aids.TryGetValue(a.Id, out var figure)
                ? a with
                {
                    Porcentaje = figure.Percent, BaseMaxima = figure.MaxBase, Desde = figure.From, Hasta = figure.Until,
                    Fuente = figure.Source, Url = figure.Url, Consultado = figure.ConsultedOn
                }
                : a)
            .ToList();

        return Build(file with
        {
            Version = version.Number == 0 ? file.Version : $"{file.Version}-v{version.Number}",
            RevisadoPor = version.ReviewedBy,
            FechaRevision = version.ReviewedOn,
            Valores = values,
            Ayudas = aids
        });
    }

    internal static Stream OpenData() => EmbeddedData.Open(ResourceName);

    internal static SolarParameterSet Parse(Stream json) => Build(Deserialize(json));

    private static ParametersFile Deserialize(Stream json) =>
        JsonSerializer.Deserialize<ParametersFile>(json, EmbeddedData.Json)
        ?? throw new InvalidDataException("Los parámetros solares están vacíos.");

    /// <summary>Las cifras editables de un archivo ya validado.</summary>
    private static SolarFigureVersion InitialOf(ParametersFile file) => SolarFigureVersion.FromFile(
        file.Valores!.ToDictionary(
            v => v.Key, v => new SolarFigure(v.Value.Valor!.Value, v.Value.Fuente!, v.Value.Url, v.Value.Consultado!.Value)),
        file.Ayudas!.ToDictionary(
            a => a.Id!,
            a => new SolarAidFigure(a.Porcentaje!.Value, a.BaseMaxima!.Value, a.Desde!.Value, a.Hasta!.Value, a.Fuente!, a.Url!, a.Consultado!.Value)),
        file.RevisadoPor,
        file.FechaRevision);

    private static SolarParameterSet Build(ParametersFile file)
    {
        Require(file.Version, "version", "version");

        var reader = new ValueReader(file.Valores ?? throw Missing("valores", "valores"));
        var values = new SolarParameters
        {
            EnergyPrice = reader.Money(SolarAssumptionIds.EnergyPrice, 0.05m, 0.60m),
            SurplusPrice = reader.Money(SolarAssumptionIds.SurplusPrice, 0m, 0.30m),
            FixedCostPerKwYear = reader.Money("costeFijoPorKw", 0m, 200m),
            DefaultContractedKw = reader.Number(SolarAssumptionIds.ContractedKw, 1m, 15m),
            InstallationFixedCost = reader.Money("costeFijoInstalacion", 0m, 5_000m),
            InstallationCostPerKwp = reader.Money("costeInstalacionPorKwp", 300m, 5_000m),
            BatteryCost = reader.Money(SolarAssumptionIds.BatteryCost, 100m, 20_000m),
            Battery = new Battery(
                (double)reader.Number(SolarAssumptionIds.BatteryCapacity, 1m, 30m),
                (double)reader.Number(SolarAssumptionIds.BatteryPower, 0.5m, 15m),
                (double)reader.Percent(SolarAssumptionIds.BatteryEfficiency, 50m, 100m)),
            PanelKwp = (double)reader.Number("potenciaPlaca", 200m, 800m) / 1000,
            PanelAreaM2 = (double)reader.Number("superficiePlaca", 1m, 5m),
            MaxKwp = (double)reader.Number("potenciaMaxima", 1m, 100m),
            MaxPanelsPerProperty = new Dictionary<PropertyType, int>
            {
                [PropertyType.Flat] = reader.Integer("placasMaximasPiso", SolarParameters.MinPanels, 50)
            },
            YearlyMaintenance = reader.Money("mantenimiento", 0m, 1_000m),
            Degradation = reader.Percent("degradacion", 0m, 3m),
            InverterReplacementYear = reader.Integer(SolarAssumptionIds.InverterReplacementYear, 1, SolarParameters.HorizonYears),
            InverterReplacementCostPerKwp = reader.Money("costeCambioInversor", 0m, 2_000m),
            BatteryReplacementYear = reader.Integer(SolarAssumptionIds.BatteryReplacementYear, 1, SolarParameters.HorizonYears),
            BatteryReplacementCost = reader.Money(SolarAssumptionIds.BatteryReplacementCost, 0m, 20_000m),
            Prudent = Scenario(file.Escenarios?.Prudente, "prudente", prudent: true),
            Favorable = Scenario(file.Escenarios?.Favorable, "favorable", prudent: false),
            Aids = (file.Ayudas ?? throw Missing("ayudas", "ayudas")).Select(Aid).ToList()
        };
        reader.RejectUnknown();

        return new SolarParameterSet(
            file.Version!, file.RevisadoPor, file.FechaRevision, values, Profiles(file.Curvas), reader.Assumptions);
    }

    private static ScenarioFactors Scenario(ScenarioInfo? info, string name, bool prudent)
    {
        if (info is null)
            throw Missing(name, "escenarios");

        // Los escenarios deben quedar a cada lado del central: si no, el rango que ve el visitante miente.
        var ordered = prudent
            ? info is { Produccion: > 0 and <= 1, Precio: > 0 and <= 1, Coste: >= 1 and < 3 }
            : info is { Produccion: >= 1 and < 2, Precio: >= 1 and < 3, Coste: > 0 and <= 1 };
        return ordered
            ? new ScenarioFactors(info.Produccion, info.Precio, info.Coste)
            : throw new InvalidDataException($"El escenario «{name}» está en el lado equivocado del central.");
    }

    private static Dictionary<ConsumptionPattern, ConsumptionProfile> Profiles(ProfilesInfo? info)
    {
        if (info is null)
            throw Missing("curvas", "curvas");
        Require(info.Fuente, "curvas", "fuente");

        return Patterns.ToDictionary(p => p.Value, p =>
        {
            var curve = p.Key switch { "dia" => info.Dia, "repartido" => info.Repartido, _ => info.Noche };
            try
            {
                return new ConsumptionProfile(
                    curve?.Horas ?? throw Missing(p.Key, "horas"), info.Meses ?? throw Missing("curvas", "meses"));
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException($"La curva «{p.Key}» no es válida: {ex.Message}", ex);
            }
        });
    }

    private static SolarAid Aid(AidInfo info)
    {
        var id = Require(info.Id, "ayuda", "id");
        Require(info.Fuente, id, "fuente");
        Require(info.Url, id, "url");
        var from = info.Desde ?? throw Missing(id, "desde");
        var until = info.Hasta ?? throw Missing(id, "hasta");
        if (info.Porcentaje is not (> 0 and <= 100) || info.BaseMaxima is not > 0 || until < from)
            throw new InvalidDataException($"La ayuda «{id}» tiene importes o fechas no válidos.");
        if (info.Consultado is null)
            throw Missing(id, "consultado");
        if (info.Inmuebles is not { Count: > 0 } properties || !properties.All(Properties.ContainsKey))
            throw new InvalidDataException($"La ayuda «{id}» no indica inmuebles conocidos.");

        return new SolarAid(
            id, Require(info.Nombre, id, "nombre"), info.Porcentaje.Value / 100, info.BaseMaxima.Value,
            from, until, properties.Select(p => Properties[p]).ToHashSet());
    }

    private static string Require(string? value, string name, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw Missing(name, field) : value;

    private static InvalidDataException Missing(string name, string field) =>
        new($"Al parámetro solar «{name}» le falta «{field}».");

    /// <summary>Lee cada valor por su nombre, comprueba sus datos obligatorios y lo publica como supuesto.</summary>
    private sealed class ValueReader(Dictionary<string, ValueInfo> values)
    {
        private readonly List<SolarAssumption> _assumptions = [];

        public IReadOnlyList<SolarAssumption> Assumptions => _assumptions;

        /// <summary>Importe. Debe declarar que lleva IVA: el motor calcula siempre con impuestos.</summary>
        public decimal Money(string id, decimal min, decimal max)
        {
            if (values.TryGetValue(id, out var info) && info.IvaIncluido != true)
                throw new InvalidDataException($"El importe «{id}» debe indicar que lleva el IVA incluido.");
            return Number(id, min, max);
        }

        public decimal Percent(string id, decimal min, decimal max) => Number(id, min, max) / 100;

        public int Integer(string id, int min, int max)
        {
            var value = Number(id, min, max);
            return value == decimal.Truncate(value)
                ? (int)value
                : throw new InvalidDataException($"El parámetro solar «{id}» debe ser un número entero.");
        }

        public decimal Number(string id, decimal min, decimal max)
        {
            if (!values.TryGetValue(id, out var info))
                throw Missing(id, "valor");

            var value = info.Valor ?? throw Missing(id, "valor");
            if (value < min || value > max)
                throw new InvalidDataException($"El parámetro solar «{id}» vale {value} y debe estar entre {min} y {max}.");

            _assumptions.Add(new SolarAssumption(
                id, Require(info.Etiqueta, id, "etiqueta"), value, Require(info.Unidad, id, "unidad"), info.IvaIncluido,
                Require(info.Fuente, id, "fuente"), info.Url, info.Consultado ?? throw Missing(id, "consultado")));
            return value;
        }

        /// <summary>Un nombre mal escrito no debe pasar inadvertido.</summary>
        public void RejectUnknown()
        {
            if (values.Keys.Except(_assumptions.Select(a => a.Id)).FirstOrDefault() is { } unknown)
                throw new InvalidDataException($"El parámetro solar «{unknown}» no se usa.");
        }
    }

    private sealed record ParametersFile(
        string? Version, string? RevisadoPor, DateOnly? FechaRevision, Dictionary<string, ValueInfo>? Valores,
        ScenariosInfo? Escenarios, ProfilesInfo? Curvas, List<AidInfo>? Ayudas);

    private sealed record ValueInfo(
        string? Etiqueta, decimal? Valor, string? Unidad, bool? IvaIncluido, string? Fuente, string? Url, DateOnly? Consultado);

    private sealed record ScenariosInfo(string? Fuente, ScenarioInfo? Prudente, ScenarioInfo? Favorable);

    private sealed record ScenarioInfo(double Produccion, decimal Precio, decimal Coste);

    private sealed record ProfilesInfo(string? Fuente, double[]? Meses, CurveInfo? Dia, CurveInfo? Repartido, CurveInfo? Noche);

    private sealed record CurveInfo(double[]? Horas);

    private sealed record AidInfo(
        string? Id, string? Nombre, decimal? Porcentaje, decimal? BaseMaxima, DateOnly? Desde, DateOnly? Hasta,
        List<string>? Inmuebles, string? Fuente, string? Url, DateOnly? Consultado);
}
