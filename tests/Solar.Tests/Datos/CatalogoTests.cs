using Application.Solar;
using Infrastructure.Solar;

namespace Solar.Tests.Datos;

public class CatalogoTests
{
    private static readonly EmbeddedSolarProductionCatalog Catalogo = new();

    [Fact]
    public void Cubre_las_52_localidades_y_las_11_superficies()
    {
        Assert.Equal(52, Catalogo.Locations.Count);
        Assert.Equal(52, Catalogo.Locations.Select(l => l.Id).Distinct().Count());
        Assert.Equal(11, RoofSurface.All.Count);
        Assert.All(Catalogo.Locations, l => Assert.All(RoofSurface.All, s => Assert.NotNull(Catalogo.Find(l.Id, s))));
    }

    [Fact]
    public void Los_dias_de_cada_mes_son_los_del_calendario()
    {
        int[] dias = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];
        foreach (var localidad in Catalogo.Locations)
        {
            var meses = Catalogo.Find(localidad.Id, RoofSurface.FlatRoof)!.Months;
            Assert.All(meses, m => Assert.Equal(3, m.Count));
            Assert.All(meses.Select((m, i) => m.Sum(d => d.Days) - dias[i]), diferencia => Assert.Equal(0, diferencia, 6));
        }
    }

    [Fact]
    public void La_produccion_anual_coincide_con_PVGIS()
    {
        foreach (var localidad in Catalogo.Locations)
            foreach (var superficie in RoofSurface.All)
            {
                var pvgis = Catalogo.PvgisAnnualKwh(localidad.Id, superficie);
                var suma = Catalogo.Find(localidad.Id, superficie)!.AnnualKwhPerKwp;
                Assert.InRange(suma / pvgis, 0.99, 1.01);
            }
    }

    // Valores consultados a mano el 10-12-2026 (sur, 30°, pérdidas del 14 %).
    [Theory]
    [InlineData("madrid", 1610)]
    [InlineData("bizkaia", 1165)]
    [InlineData("sevilla", 1667)]
    [InlineData("las-palmas", 1609)]
    public void Valores_de_referencia(string localidad, double kwh) =>
        Assert.InRange(Sur(localidad).AnnualKwhPerKwp / kwh, 0.99, 1.01);

    // En julio y en hora local, el centro del día solar cae hacia las 14:15 en ambas zonas (Canarias va una hora por
    // detrás del reloj peninsular). Con horas UTC saldría antes y con hora peninsular, después.
    [Theory]
    [InlineData("madrid")]
    [InlineData("las-palmas")]
    public void Las_horas_son_locales(string localidad)
    {
        var julio = Sur(localidad).Months[6][2].KwhPerKwp;
        var centro = julio.Select((v, h) => v * (h + 0.5)).Sum() / julio.Sum();
        Assert.InRange(centro, 13.8, 14.8);
    }

    [Fact]
    public void El_este_produce_antes_que_el_oeste()
    {
        double Manana(RoofOrientation o) =>
            Catalogo.Find("madrid", new RoofSurface(RoofPitch.Normal, o))!.Months[5][2].KwhPerKwp.Take(13).Sum();

        Assert.True(Manana(RoofOrientation.East) > 1.5 * Manana(RoofOrientation.West));
    }

    [Fact]
    public void Una_localidad_desconocida_no_tiene_datos() => Assert.Null(Catalogo.Find("atlantida", RoofSurface.FlatRoof));

    [Fact]
    public void La_fuente_lleva_atribucion_version_y_fecha()
    {
        Assert.Contains("PVGIS", Catalogo.Source.Name);
        Assert.Contains("Centro Común de Investigación", Catalogo.Source.Attribution);
        Assert.StartsWith("https://", Catalogo.Source.Url);
        Assert.True(Catalogo.Source.ObtainedOn >= new DateOnly(2026, 12, 10));
        Assert.False(string.IsNullOrWhiteSpace(Catalogo.Source.Version));
    }

    [Fact]
    public void Los_datos_ocupan_menos_de_3_MB()
    {
        using var datos = EmbeddedSolarProductionCatalog.OpenData();
        Assert.True(datos.Length < 3_000_000, $"Ocupan {datos.Length} bytes.");
    }

    private static Domain.Solar.SolarProduction Sur(string localidad) =>
        Catalogo.Find(localidad, new RoofSurface(RoofPitch.Normal, RoofOrientation.South))!;
}
