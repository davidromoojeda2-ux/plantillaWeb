using Domain.Exceptions;
using Domain.Solar;

namespace Solar.Tests.Dominio;

/// <summary>Versiones, firma y propuestas de las cifras (ADR-013).</summary>
public class CifrasVersionadasTests
{
    private static readonly DateTime Ahora = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Hoy = new(2026, 12, 12);
    private const string Boe = "https://www.boe.es/eli/es/rdl/2026/03/20/7/con";

    private static SolarFigureVersion Archivo(string? firma = null) => SolarFigureVersion.FromFile(
        new Dictionary<string, SolarFigure>
        {
            ["precioEnergia"] = new(0.20m, "Maqueta", null, new DateOnly(2026, 12, 10)),
            ["mantenimiento"] = new(100m, "Maqueta", null, new DateOnly(2026, 12, 10))
        },
        new Dictionary<string, SolarAidFigure>
        {
            ["irpf"] = new(10m, 5000m, new DateOnly(2026, 3, 22), new DateOnly(2026, 12, 31), "RDL 7/2026", Boe, new DateOnly(2026, 12, 10))
        },
        firma, firma is null ? null : new DateOnly(2026, 12, 1));

    private static SolarFigureChange Precio(decimal valor, string url = "https://www.ree.es/precio") =>
        new(new SolarFigureTarget("precioEnergia", SolarFigureField.Value), valor, null, "REE", url, Hoy);

    [Fact]
    public void Aplicar_un_dato_crea_la_version_siguiente_con_su_fuente_y_sin_tocar_lo_demas()
    {
        var archivo = Archivo();
        var siguiente = archivo.Apply(Precio(0.18m), "Ana", Ahora, Hoy, "p1");

        Assert.Equal(1, siguiente.Number);
        Assert.Equal(new SolarFigure(0.18m, "REE", "https://www.ree.es/precio", Hoy), siguiente.Values["precioEnergia"]);
        Assert.Equal(archivo.Values["mantenimiento"], siguiente.Values["mantenimiento"]);
        Assert.Equal(0.20m, archivo.Values["precioEnergia"].Value);
        Assert.Equal(("Ana", "p1", Ahora), (siguiente.CreatedBy, siguiente.ProposalId, siguiente.CreatedAt));
    }

    [Fact]
    public void Aprobar_sobre_cifras_sin_firmar_no_las_firma() =>
        Assert.False(Archivo().Apply(Precio(0.18m), "Ana", Ahora, Hoy, null).IsReviewed);

    [Fact]
    public void Aprobar_sobre_cifras_firmadas_las_firma_quien_aprueba()
    {
        var siguiente = Archivo(firma: "Luis").Apply(Precio(0.18m), "Ana", Ahora, Hoy, null);

        Assert.Equal(("Ana", Hoy), (siguiente.ReviewedBy, siguiente.ReviewedOn));
    }

    [Fact]
    public void Cambiar_el_fin_de_una_ayuda_solo_cambia_esa_fecha_y_su_fuente()
    {
        var cambio = new SolarFigureChange(
            new SolarFigureTarget("irpf", SolarFigureField.AidUntil), null, new DateOnly(2027, 12, 31), "BOE", Boe, Hoy);

        var ayuda = Archivo().Apply(cambio, "Ana", Ahora, Hoy, null).Aids["irpf"];

        Assert.Equal(new SolarAidFigure(10m, 5000m, new DateOnly(2026, 3, 22), new DateOnly(2027, 12, 31), "BOE", Boe, Hoy), ayuda);
    }

    [Fact]
    public void Un_dato_que_no_existe_no_se_aplica() =>
        Assert.Throws<DomainValidationException>(() => Archivo().Apply(
            new SolarFigureChange(new SolarFigureTarget("precioGas", SolarFigureField.Value), 1m, null, "X", Boe, Hoy), "Ana", Ahora, Hoy, null));

    [Fact]
    public void Firmar_deja_las_mismas_cifras_con_quien_firma_y_la_fecha()
    {
        var archivo = Archivo();
        var firmada = archivo.Sign("Ana", Ahora, Hoy);

        Assert.True(firmada.IsReviewed);
        Assert.Equal((1, "Ana", Hoy), (firmada.Number, firmada.ReviewedBy, firmada.ReviewedOn));
        Assert.Equal(archivo.Values, firmada.Values);
    }

    [Theory]
    [InlineData("http://www.ree.es/precio")]
    [InlineData("/precio")]
    [InlineData("www.ree.es")]
    public void La_fuente_de_una_propuesta_es_una_direccion_https(string url) =>
        Assert.Equal("Url", Assert.Throws<DomainValidationException>(() => Proponer(Precio(0.18m, url))).PropertyName);

    [Fact]
    public void La_consulta_no_puede_ser_futura_ni_de_hace_mas_de_un_ano()
    {
        Assert.Throws<DomainValidationException>(() => Proponer(Precio(0.18m) with { ConsultedOn = Hoy.AddDays(1) }));
        Assert.Throws<DomainValidationException>(() => Proponer(Precio(0.18m) with { ConsultedOn = Hoy.AddYears(-1).AddDays(-1) }));
    }

    [Fact]
    public void Una_propuesta_explica_por_que_y_lleva_valor_o_fecha_segun_el_dato()
    {
        Assert.Equal("Reason", Assert.Throws<DomainValidationException>(() => Proponer(Precio(0.18m), motivo: " ")).PropertyName);
        Assert.Equal("Number", Assert.Throws<DomainValidationException>(() => Proponer(Precio(0.18m) with { Number = null })).PropertyName);
        Assert.Equal("Date", Assert.Throws<DomainValidationException>(() => Proponer(
            new SolarFigureChange(new SolarFigureTarget("irpf", SolarFigureField.AidUntil), 3m, null, "BOE", Boe, Hoy))).PropertyName);
    }

    [Fact]
    public void Una_propuesta_resuelta_no_se_vuelve_a_resolver()
    {
        var propuesta = Proponer(Precio(0.18m));
        propuesta.Reject("Ana", Ahora, "  Fuente sin fecha  ");

        Assert.Equal((SolarProposalStatus.Rejected, "Fuente sin fecha"), (propuesta.Status, propuesta.DecisionNote));
        Assert.Throws<DomainValidationException>(() => propuesta.Approve("Ana", Ahora, 2));
        Assert.Throws<DomainValidationException>(() => propuesta.Supersede("Ana", Ahora, 2));
    }

    private static SolarFigureProposal Proponer(SolarFigureChange cambio, string motivo = "Bajada de la tarifa regulada") =>
        SolarFigureProposal.Create(cambio, motivo, 0, "Agente", byAgent: true, Ahora, Hoy);
}
