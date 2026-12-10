namespace Domain.Solar;

/// <summary>Ahorro de un mes: energía que no se compra y excedentes compensados, con impuestos.</summary>
public sealed record MonthSaving(decimal SelfConsumption, decimal Compensation)
{
    public decimal Total => SelfConsumption + Compensation;
}

/// <summary>
/// Compensación simplificada: el valor de los excedentes de un mes no supera el de la energía tomada de la
/// red ese mes, no pasa a otro mes y no reduce la parte fija de la factura.
/// </summary>
public static class MonthlySettlement
{
    public static MonthSaving Settle(MonthEnergy energy, decimal energyPrice, decimal surplusPrice) =>
        new((decimal)energy.SelfConsumption * energyPrice,
            Math.Min((decimal)energy.Surplus * surplusPrice, (decimal)energy.GridImport * energyPrice));
}
