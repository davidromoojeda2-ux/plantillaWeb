using Domain.Solar;

namespace Solar.Tests.Dominio;

public class ConsumoTests
{
    [Fact]
    public void La_factura_se_pasa_a_kWh_sin_la_parte_fija()
    {
        var kwh = AnnualConsumption.FromMonthlyBill(monthlyBill: 80m, fixedCostPerYear: 240m, energyPrice: 0.20m);

        Assert.Equal(3600, kwh, 6);
    }

    [Fact]
    public void Una_factura_por_debajo_de_la_parte_fija_da_consumo_negativo_y_no_se_disimula() =>
        Assert.True(AnnualConsumption.FromMonthlyBill(10m, 240m, 0.20m) < 0);

    [Fact]
    public void La_curva_reparte_todo_el_consumo_del_ano()
    {
        var horas = Enumerable.Range(1, 24).Select(h => (double)h).ToArray();
        var meses = new double[] { 3, 1, 1, 1, 1, 1, 2, 2, 1, 1, 1, 3 };
        var curva = new ConsumptionProfile(horas, meses);

        var total = Enumerable.Range(0, 12).Sum(m => curva.DailyKwh(3600, m).Sum() * DateTime.DaysInMonth(2025, m + 1));

        Assert.Equal(3600, total, 6);
        Assert.Equal(3, curva.DailyKwh(3600, 0).Sum() / curva.DailyKwh(3600, 1).Sum(), 6);
        Assert.Equal(24, curva.DailyKwh(3600, 0)[23] / curva.DailyKwh(3600, 0)[0], 6);
    }
}
