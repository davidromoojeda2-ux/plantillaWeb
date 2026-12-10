using Domain.Solar;

namespace Solar.Tests.Precision;

/// <summary>Hogares resueltos aparte con fracciones exactas en <c>hogares.py</c>, sin usar el motor.</summary>
public class HogaresDeReferenciaTests
{
    [Theory]
    [InlineData(PropertyType.Flat, 2000, 3, false, 0, null, 2350.00, 211.59, 1681.78, 14.6252)]
    [InlineData(PropertyType.House, 3600, 5, false, 0, null, 3250.00, 365.10, 4262.78, 9.9375)]
    [InlineData(PropertyType.House, 6000, 8, true, 0, null, 8600.00, 761.68, 5052.06, 17.3087)]
    [InlineData(PropertyType.Business, 9000, 12, false, 0.1, 7500, 7500.00, 838.19, 10684.30, 9.4868)]
    public void Coincide_con_el_calculo_aparte(
        PropertyType inmueble, double kwh, int placas, bool bateria, double sombras, int? presupuesto,
        decimal inversion, decimal ahorro, decimal beneficio, double anos)
    {
        var propuesta = SolarEstimator.Estimate(
            Ejemplos.Peticion() with
            {
                Property = inmueble,
                AnnualKwh = kwh,
                Panels = placas,
                Battery = bateria ? BatteryChoice.With : BatteryChoice.Without,
                ShadeLoss = sombras,
                Quote = presupuesto
            },
            Ejemplos.Parametros())[0];

        Assert.InRange(propuesta.Central.Investment, inversion - 0.01m, inversion + 0.01m);
        Assert.InRange(propuesta.Central.AnnualSaving, ahorro - 0.01m, ahorro + 0.01m);
        Assert.InRange(propuesta.Central.NetBenefit, beneficio - 0.01m, beneficio + 0.01m);
        Assert.Equal(anos, propuesta.Central.PaybackYears!.Value, tolerance: 0.0001);
    }
}
