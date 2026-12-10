using System.IO.Compression;
using Application.Solar;
using Domain.Solar;
using Infrastructure.Solar;

namespace Solar.Tests.Precision;

/// <summary>
/// Compara el motor (tres días tipo por mes) con una simulación de las 43.824 horas de 2019 a 2023. La serie
/// es de PVGIS (seriescalc, sur, 30°, 1 kWp, pérdidas del 14 %; © Unión Europea, JRC), en Wh y hora UTC.
/// </summary>
public class DesviacionHorariaTests
{
    private const double ConsumoAnual = 3600;
    private const decimal Precio = 0.20m;
    private const decimal Excedentes = 0.06m;
    private static readonly Battery Bateria = new(5, 2.5, 0.9);
    private static readonly TimeZoneInfo Madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");
    private static readonly EmbeddedSolarProductionCatalog Catalogo = new();

    private static readonly double[] MesesIguales = Enumerable.Repeat(1.0, 12).ToArray();
    private static readonly ConsumptionProfile[] Curvas =
    [
        new([2, 2, 2, 2, 2, 2, 3, 4, 4, 4, 4, 4, 5, 6, 6, 5, 4, 4, 5, 6, 8, 8, 6, 3], MesesIguales),
        new([2, 2, 2, 2, 2, 2, 4, 4, 2, 2, 2, 2, 2, 2, 2, 2, 3, 5, 8, 10, 12, 12, 8, 4], MesesIguales)
    ];

    public static TheoryData<string, double, bool, int> Casos()
    {
        var casos = new TheoryData<string, double, bool, int>();
        foreach (var localidad in new[] { "madrid", "bizkaia" })
            foreach (var kwp in new[] { 1.8, 2.7, 3.6, 4.5 })
                foreach (var bateria in new[] { false, true })
                    for (var curva = 0; curva < Curvas.Length; curva++)
                        casos.Add(localidad, kwp, bateria, curva);
        return casos;
    }

    [Theory]
    [MemberData(nameof(Casos))]
    public void El_ahorro_se_desvia_un_5_por_ciento_como_maximo(string localidad, double kwp, bool conBateria, int curva)
    {
        var produccion = Catalogo.Find(localidad, new RoofSurface(RoofPitch.Normal, RoofOrientation.South))!;
        var bateria = conBateria ? Bateria : null;

        var motor = produccion.Months
            .Select((dias, mes) => HourlyBalance.Month(dias, kwp, Curvas[curva].DailyKwh(ConsumoAnual, mes), bateria))
            .Sum(energia => MonthlySettlement.Settle(energia, Precio, Excedentes).Total);
        var referencia = SimularHoraAHora(localidad, produccion, kwp, Curvas[curva], bateria);

        var desviacion = (double)(motor / referencia - 1);
        Assert.True(Math.Abs(desviacion) <= 0.05, $"Motor {motor:F2} €, hora a hora {referencia:F2} € ({desviacion:P1}).");
    }

    /// <summary>Ahorro medio anual. No usa el balance del motor, para no repetir sus errores.</summary>
    private static decimal SimularHoraAHora(
        string localidad, SolarProduction produccion, double kwp, ConsumptionProfile curva, Battery? bateria)
    {
        var horas = LeerSerie(localidad);

        // El catálogo usa la producción mensual de la serie larga; se iguala aquí para medir solo el efecto
        // de resumir cada mes en tres días.
        var escala = Enumerable.Range(0, 12).Select(mes =>
            produccion.Months[mes].Sum(d => d.Days * d.KwhPerKwp.Sum())
            / (horas.Where(h => h.Local.Month == mes + 1).Sum(h => h.Kwh) / 5)).ToArray();
        var consumoPorMes = Enumerable.Range(0, 12).Select(mes => curva.DailyKwh(ConsumoAnual, mes)).ToArray();

        var carga = 0.0;
        var ahorro = 0m;
        foreach (var mes in horas.GroupBy(h => (h.Local.Year, h.Local.Month)))
        {
            double evitada = 0, vertida = 0, comprada = 0;
            foreach (var (local, kwh) in mes)
            {
                var neto = kwh * escala[local.Month - 1] * kwp - consumoPorMes[local.Month - 1][local.Hour];
                var consumo = consumoPorMes[local.Month - 1][local.Hour];
                if (neto >= 0)
                {
                    var entra = bateria is null
                        ? 0
                        : Math.Min(neto, Math.Min(bateria.PowerKw, (bateria.CapacityKwh - carga) / bateria.RoundTripEfficiency));
                    carga += entra * (bateria?.RoundTripEfficiency ?? 0);
                    evitada += consumo;
                    vertida += neto - entra;
                }
                else
                {
                    var sale = bateria is null ? 0 : Math.Min(-neto, Math.Min(bateria.PowerKw, carga));
                    carga -= sale;
                    evitada += consumo + neto + sale;
                    comprada += -neto - sale;
                }
            }

            ahorro += (decimal)evitada * Precio + Math.Min((decimal)vertida * Excedentes, (decimal)comprada * Precio);
        }

        return ahorro / 5;
    }

    private static List<(DateTime Local, double Kwh)> LeerSerie(string localidad)
    {
        using var archivo = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Precision", "Series", $"{localidad}.csv.gz"));
        using var texto = new StreamReader(new GZipStream(archivo, CompressionMode.Decompress));
        var inicio = new DateTime(2019, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        return texto.ReadToEnd().Split(',')
            .Select((wh, hora) => (TimeZoneInfo.ConvertTimeFromUtc(inicio.AddHours(hora), Madrid), double.Parse(wh) / 1000))
            .ToList();
    }
}
