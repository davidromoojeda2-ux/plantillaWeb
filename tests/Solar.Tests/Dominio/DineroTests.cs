using Domain.Solar;

namespace Solar.Tests.Dominio;

public class DineroTests
{
    private static readonly CashFlowAssumptions SinGastos = new(Years: 25, Degradation: 0m, YearlyMaintenance: 0m, []);

    [Fact]
    public void La_compensacion_paga_los_excedentes_por_debajo_del_limite() =>
        Assert.Equal(26.00m, Liquidar(autoconsumo: 100, excedentes: 100, red: 50).Total);

    [Fact]
    public void La_compensacion_no_supera_la_energia_de_red_del_mes()
    {
        var mes = Liquidar(autoconsumo: 100, excedentes: 300, red: 50);

        Assert.Equal(10.00m, mes.Compensation);
        Assert.Equal(30.00m, mes.Total);
    }

    [Fact]
    public void Amortizacion_simple() =>
        Assert.Equal(8, CashFlow.Project(4000m, 500m, SinGastos).PaybackYears!.Value, 9);

    [Fact]
    public void La_amortizacion_interpola_dentro_del_ano() =>
        Assert.Equal(7.5, CashFlow.Project(3750m, 500m, SinGastos).PaybackYears!.Value, 9);

    [Fact]
    public void Sin_recuperacion_no_hay_anos()
    {
        var flujo = CashFlow.Project(4000m, 100m, SinGastos);

        Assert.Null(flujo.PaybackYears);
        Assert.Equal(-1500m, flujo.NetBenefit);
    }

    [Fact]
    public void Un_cambio_de_bateria_que_hunde_el_saldo_retrasa_la_amortizacion()
    {
        // A los 8 años saldo 0; en el 10 sería 1.000 y el cambio de 3.000 lo deja en -2.000: 4 años más.
        var flujo = CashFlow.Project(4000m, 500m, SinGastos with { Replacements = [new Replacement(10, 3000m)] });

        Assert.Equal(14, flujo.PaybackYears!.Value, 9);
        Assert.Equal(8, flujo.FirstPaybackYears!.Value, 9);
        Assert.Equal(10, flujo.SetbackYear);
    }

    [Fact]
    public void Sin_retroceso_la_primera_recuperacion_es_la_definitiva()
    {
        var flujo = CashFlow.Project(4000m, 500m, SinGastos);

        Assert.Equal(flujo.PaybackYears, flujo.FirstPaybackYears);
        Assert.Null(flujo.SetbackYear);
    }

    [Fact]
    public void Si_nunca_se_recupera_no_hay_primera_recuperacion_ni_retroceso()
    {
        var flujo = CashFlow.Project(4000m, 100m, SinGastos);

        Assert.Null(flujo.FirstPaybackYears);
        Assert.Null(flujo.SetbackYear);
    }

    [Fact]
    public void La_degradacion_y_el_mantenimiento_reducen_el_flujo()
    {
        var flujo = CashFlow.Project(1000m, 500m, new CashFlowAssumptions(2, 0.01m, 50m, []));

        Assert.Equal([-550m, -105m], flujo.Years.Select(y => y.Balance));
    }

    [Theory]
    [InlineData("2026-12-31", true)]
    [InlineData("2027-01-01", false)]
    [InlineData("2025-12-31", false)]
    public void La_ayuda_solo_vale_dentro_de_su_vigencia(string fecha, bool vigente) =>
        Assert.Equal(vigente, Ayuda().AppliesTo(PropertyType.House, DateOnly.Parse(fecha)));

    [Fact]
    public void La_ayuda_solo_vale_para_sus_inmuebles() =>
        Assert.False(Ayuda().AppliesTo(PropertyType.Business, new DateOnly(2026, 6, 1)));

    [Theory]
    [InlineData(3000, 300)]
    [InlineData(8000, 500)]
    public void La_ayuda_respeta_la_base_maxima(int inversion, int importe) =>
        Assert.Equal(importe, Ayuda().AmountFor(inversion));

    private static MonthSaving Liquidar(double autoconsumo, double excedentes, double red) =>
        MonthlySettlement.Settle(new MonthEnergy(autoconsumo + excedentes, autoconsumo, excedentes, red, 0), 0.20m, 0.06m);

    private static SolarAid Ayuda() =>
        new("irpf", "Deducción", 0.10m, 5000m, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), [PropertyType.House]);
}
