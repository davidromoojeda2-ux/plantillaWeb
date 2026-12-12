using Domain.Solar;

namespace Solar.Tests.Dominio;

public class BalanceDeEnergiaTests
{
    private static readonly Battery BateriaDe5 = new(CapacityKwh: 5, PowerKw: 10, RoundTripEfficiency: 0.9);

    [Fact]
    public void Sin_bateria_el_deficit_viene_de_la_red()
    {
        var mes = HourlyBalance.Month([Dia(1, (12, 2))], kwp: 1, Horas((12, 3)), battery: null);

        Assert.Equal(2, mes.SelfConsumption, 9);
        Assert.Equal(1, mes.GridImport, 9);
        Assert.Equal(0, mes.Surplus, 9);
    }

    [Fact]
    public void La_bateria_devuelve_lo_guardado_menos_la_perdida()
    {
        var mes = HourlyBalance.Month([Dia(1, (12, 2))], 1, Horas((20, 3)), BateriaDe5);

        Assert.Equal(1.8, mes.SelfConsumption, 9);
        Assert.Equal(1.2, mes.GridImport, 9);
        Assert.Equal(0.2, mes.BatteryLoss, 9);
    }

    [Fact]
    public void La_potencia_limita_la_carga_y_la_descarga()
    {
        var mes = HourlyBalance.Month([Dia(1, (12, 4))], 1, Horas((20, 4)), BateriaDe5 with { PowerKw = 1 });

        Assert.Equal(0.9, mes.SelfConsumption, 9);
        Assert.Equal(3, mes.Surplus, 9);
    }

    [Fact]
    public void La_capacidad_limita_lo_guardado()
    {
        var mes = HourlyBalance.Month([Dia(1, (12, 50))], 1, Horas((20, 20)), BateriaDe5 with { PowerKw = 100 });

        Assert.Equal(5, mes.SelfConsumption, 9);
    }

    [Fact]
    public void La_potencia_instalada_y_los_dias_escalan_la_produccion()
    {
        var mes = HourlyBalance.Month([Dia(10, (12, 1)), Dia(20, (12, 2))], kwp: 3, Horas(), null);

        Assert.Equal(150, mes.Production, 9);
    }

    // La energía guardada por la noche para la madrugada siguiente no puede salir de la nada.
    [Fact]
    public void La_carga_de_madrugada_procede_del_dia_anterior()
    {
        var mes = HourlyBalance.Month([Dia(1, (12, 2))], 1, Horas((3, 3)), BateriaDe5);

        Assert.Equal(1.8, mes.SelfConsumption, 9);
        Assert.Equal(1.2, mes.GridImport, 9);
    }

    // Sobra un poco cada día: la batería acaba llena y no acumula energía sin fin.
    [Fact]
    public void Con_sobrante_pequeno_y_continuo_el_dia_tambien_cuadra()
    {
        var mes = HourlyBalance.Month([Dia(1, (12, 1))], 1, Horas((20, 0.8)), BateriaDe5);

        Assert.Equal(0.8, mes.SelfConsumption, 9);
        Assert.Equal(mes.Production, mes.SelfConsumption + mes.Surplus + mes.BatteryLoss, 9);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void La_energia_cuadra_con_cualquier_entrada(int semilla)
    {
        var azar = new Random(semilla);
        for (var caso = 0; caso < 500; caso++)
        {
            var dias = Enumerable.Range(0, 3)
                .Select(_ => new TypicalDay(azar.NextDouble() * 15, Aleatorias(azar, 1.5)))
                .ToList();
            var consumo = Aleatorias(azar, 1);
            var bateria = new Battery(azar.NextDouble() * 10, azar.NextDouble() * 4, 0.7 + azar.NextDouble() * 0.3);

            var mes = HourlyBalance.Month(dias, azar.NextDouble() * 5, consumo, bateria);

            var consumido = consumo.Sum() * dias.Sum(d => d.Days);
            Assert.Equal(mes.Production, mes.SelfConsumption + mes.Surplus + mes.BatteryLoss, 6);
            Assert.Equal(consumido, mes.SelfConsumption + mes.GridImport, 6);
            Assert.All(new[] { mes.Surplus, mes.GridImport, mes.BatteryLoss }, v => Assert.True(v >= -1e-9));
        }
    }

    private static TypicalDay Dia(double dias, params (int Hora, double Kwh)[] horas) => new(dias, Horas(horas));

    private static double[] Horas(params (int Hora, double Kwh)[] horas)
    {
        var dia = new double[24];
        foreach (var (hora, kwh) in horas)
            dia[hora] = kwh;
        return dia;
    }

    private static double[] Aleatorias(Random azar, double maximo) =>
        Enumerable.Range(0, 24).Select(_ => Math.Max(0, azar.NextDouble() * 2 - 1) * maximo).ToArray();
}
