using Application.Solar;
using Domain.Solar;
using Infrastructure.Solar;

namespace Solar.Tests.Datos;

/// <summary>Una versión aprobada se superpone al archivo y se valida igual que él (ADR-013).</summary>
public class VersionesSobreElArchivoTests
{
    private static readonly DateTime Ahora = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Hoy = new(2026, 12, 12);
    private readonly EmbeddedSolarParametersFile _archivo = new();

    private SolarFigureVersion Con(string id, SolarFigureField campo, decimal? valor = null, DateOnly? fecha = null) =>
        _archivo.Initial.Apply(
            new SolarFigureChange(new SolarFigureTarget(id, campo), valor, fecha, "Fuente de prueba", "https://example.test/fuente", Hoy),
            "Ana", Ahora, Hoy, null);

    [Fact]
    public void La_version_0_son_las_cifras_del_archivo()
    {
        var inicial = _archivo.Initial;
        var compuestas = _archivo.Compose(inicial);
        var delArchivo = _archivo.Get();

        Assert.Equal(0, inicial.Number);
        Assert.Equal(delArchivo.Version, compuestas.Version);
        Assert.Equal(
            delArchivo.Values.Aids.Select(a => (a.Id, a.Rate, a.MaxBase, a.ValidFrom, a.ValidUntil)),
            compuestas.Values.Aids.Select(a => (a.Id, a.Rate, a.MaxBase, a.ValidFrom, a.ValidUntil)));
        Assert.Equal(delArchivo.Assumptions, compuestas.Assumptions);
        Assert.Equal(delArchivo.Values.Aids.Count, inicial.Aids.Count);
        Assert.Equal(delArchivo.Assumptions.Count, inicial.Values.Count);
    }

    [Fact]
    public void Un_valor_aprobado_cambia_el_calculo_y_su_fuente()
    {
        var cifras = _archivo.Compose(Con(SolarAssumptionIds.EnergyPrice, SolarFigureField.Value, 0.18m));

        Assert.Equal(0.18m, cifras.Values.EnergyPrice);
        Assert.Equal($"{_archivo.Get().Version}-v1", cifras.Version);
        var supuesto = cifras.Assumptions.Single(a => a.Id == SolarAssumptionIds.EnergyPrice);
        Assert.Equal(("Fuente de prueba", "https://example.test/fuente", Hoy), (supuesto.SourceName, supuesto.SourceUrl, supuesto.CheckedOn));
        Assert.Equal("Precio de la energía", supuesto.Label);
    }

    [Fact]
    public void Un_valor_fuera_de_rango_falla_igual_que_en_el_archivo() =>
        Assert.Contains("entre 0,05 y 0,60", Assert.Throws<InvalidDataException>(
            () => _archivo.Compose(Con(SolarAssumptionIds.EnergyPrice, SolarFigureField.Value, 2m))).Message.Replace('.', ','));

    [Fact]
    public void La_prorroga_de_una_ayuda_cambia_su_fin_y_sigue_su_porcentaje()
    {
        var id = _archivo.Get().Values.Aids[0].Id;
        var ayuda = _archivo.Compose(Con(id, SolarFigureField.AidUntil, fecha: new DateOnly(2027, 12, 31))).Values.Aids[0];

        Assert.Equal(new DateOnly(2027, 12, 31), ayuda.ValidUntil);
        Assert.Equal(_archivo.Get().Values.Aids[0].Rate, ayuda.Rate);
    }

    [Fact]
    public void Una_ayuda_que_termina_antes_de_empezar_no_se_acepta()
    {
        var id = _archivo.Get().Values.Aids[0].Id;
        Assert.Contains(id, Assert.Throws<InvalidDataException>(
            () => _archivo.Compose(Con(id, SolarFigureField.AidUntil, fecha: new DateOnly(2025, 1, 1)))).Message);
    }

    [Fact]
    public void La_firma_es_la_de_la_version_y_no_la_del_archivo()
    {
        var firmada = _archivo.Compose(_archivo.Initial.Sign("Ana", Ahora, Hoy));

        Assert.True(firmada.IsReviewed);
        Assert.Equal(("Ana", Hoy), (firmada.ReviewedBy, firmada.ReviewedOn));
    }
}
