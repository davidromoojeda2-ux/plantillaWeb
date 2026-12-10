using System.Text;
using System.Text.Json.Nodes;
using Application.Solar;
using Infrastructure.Solar;

namespace Solar.Tests.Datos;

public class ParametrosTests
{
    private static JsonNode Archivo()
    {
        using var datos = EmbeddedSolarParametersSource.OpenData();
        return JsonNode.Parse(datos)!;
    }

    private static SolarParameterSet Leer(JsonNode json) =>
        EmbeddedSolarParametersSource.Parse(new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString())));

    private static string ErrorAlLeer(Action<JsonNode> cambio)
    {
        var json = Archivo();
        cambio(json);
        return Assert.Throws<InvalidDataException>(() => Leer(json)).Message;
    }

    [Fact]
    public void El_archivo_del_repositorio_es_valido()
    {
        var conjunto = new EmbeddedSolarParametersSource().Get();

        Assert.Equal(3, conjunto.Profiles.Count);
        Assert.NotEmpty(conjunto.Values.Aids);
        Assert.Contains(conjunto.Assumptions, a => a.Id == SolarAssumptionIds.EnergyPrice);
        Assert.Contains(conjunto.Assumptions, a => a.Id == SolarAssumptionIds.SurplusPrice);
        Assert.Contains(conjunto.Assumptions, a => a.Id == SolarAssumptionIds.ContractedKw);
        Assert.All(conjunto.Assumptions, a => Assert.False(string.IsNullOrWhiteSpace(a.SourceName)));
    }

    [Theory]
    [InlineData("fuente")]
    [InlineData("unidad")]
    [InlineData("etiqueta")]
    [InlineData("consultado")]
    public void Un_valor_sin_dato_obligatorio_falla_con_su_nombre(string campo) =>
        Assert.Contains("precioEnergia", ErrorAlLeer(j => j["valores"]!["precioEnergia"]!.AsObject().Remove(campo)));

    [Fact]
    public void Un_importe_sin_indicar_el_IVA_falla() =>
        Assert.Contains("costeBateria", ErrorAlLeer(j => j["valores"]!["costeBateria"]!.AsObject().Remove("ivaIncluido")));

    [Fact]
    public void Un_importe_sin_IVA_incluido_falla() =>
        Assert.Contains("costeBateria", ErrorAlLeer(j => j["valores"]!["costeBateria"]!["ivaIncluido"] = false));

    [Fact]
    public void Un_valor_ausente_falla_con_su_nombre() =>
        Assert.Contains("precioExcedentes", ErrorAlLeer(j => j["valores"]!.AsObject().Remove("precioExcedentes")));

    [Fact]
    public void Un_valor_desconocido_falla_con_su_nombre() =>
        Assert.Contains("precioLuna", ErrorAlLeer(j => j["valores"]!["precioLuna"] = j["valores"]!["precioEnergia"]!.DeepClone()));

    // Un error típico: escribir céntimos en lugar de euros.
    [Fact]
    public void Un_valor_fuera_de_rango_falla_con_su_nombre() =>
        Assert.Contains("precioEnergia", ErrorAlLeer(j => j["valores"]!["precioEnergia"]!["valor"] = 20));

    [Fact]
    public void Una_ayuda_sin_fecha_de_fin_falla_con_su_nombre()
    {
        var id = (string)Archivo()["ayudas"]![0]!["id"]!;
        Assert.Contains(id, ErrorAlLeer(j => j["ayudas"]![0]!.AsObject().Remove("hasta")));
    }

    [Fact]
    public void Un_escenario_prudente_mejor_que_el_central_falla() =>
        Assert.Contains("prudente", ErrorAlLeer(j => j["escenarios"]!["prudente"]!["precio"] = 1.2));

    [Fact]
    public void Una_curva_incompleta_falla_con_su_nombre() =>
        Assert.Contains("repartido", ErrorAlLeer(j => j["curvas"]!["repartido"]!["horas"]!.AsArray().RemoveAt(0)));

    [Theory]
    [InlineData(null, null, false)]
    [InlineData("Nombre Apellido", null, false)]
    [InlineData(null, "2026-12-10", false)]
    [InlineData(" ", "2026-12-10", false)]
    [InlineData("Nombre Apellido", "2026-12-10", true)]
    public void Solo_constan_revisados_con_persona_y_fecha(string? persona, string? fecha, bool revisados)
    {
        var json = Archivo();
        json["revisadoPor"] = persona;
        json["fechaRevision"] = fecha;

        Assert.Equal(revisados, Leer(json).IsReviewed);
    }
}
