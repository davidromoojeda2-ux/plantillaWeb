"""Resuelve aparte los cuatro hogares de HogaresDeReferenciaTests, sin usar el motor.

Aritmética exacta con fracciones y los datos redondos de Ejemplos.cs: 8 horas de sol (9 a 17 h) con
0,2, 0,5 y 0,8 kWh por kWp y hora, un tercio de los días cada una, y consumo igual a todas horas.

    python tests/Solar.Tests/Precision/hogares.py
"""

from fractions import Fraction as F

DIAS = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]
PRECIO, PAGO = F("0.20"), F("0.06")
KWP_PLACA = F("0.45")


def ahorro_del_dia(sol, consumo_hora, bateria):
    """(energía propia, excedentes, red) de un día: 8 horas con sol seguidas de 16 sin él."""
    directo = 8 * min(sol, consumo_hora)
    sobra, falta_de_dia = 8 * max(sol - consumo_hora, 0), 8 * max(consumo_hora - sol, 0)
    noche = 16 * consumo_hora
    guardado = F(0)
    if bateria:
        # Carga útil: lo que cabe, lo que deja la potencia y lo que se gastará esa noche. Con consumo
        # constante y muchas horas de noche, la batería siempre vuelve a cero antes de amanecer si su
        # capacidad no supera el consumo nocturno.
        assert 5 <= noche, "el caso no vale para esta solución cerrada"
        guardado = min(F(5), 8 * min(max(sol - consumo_hora, 0), F("2.5")) * F("0.9"))
    return directo + guardado, sobra - guardado / F("0.9"), falta_de_dia + noche - guardado


def hogar(kwh, placas, bateria, sombras=F(0), presupuesto=None):
    consumo_hora = F(kwh) / 365 / 24
    kwp = placas * KWP_PLACA
    ahorro = F(0)
    for dias in DIAS:
        propia = excedentes = red = F(0)
        for sol in (F("0.2"), F("0.5"), F("0.8")):
            p, e, r = ahorro_del_dia(sol * kwp * (1 - sombras), consumo_hora, bateria)
            propia, excedentes, red = propia + p * F(dias, 3), excedentes + e * F(dias, 3), red + r * F(dias, 3)
        ahorro += propia * PRECIO + min(excedentes * PAGO, red * PRECIO)

    inversion = F(presupuesto) if presupuesto else 1000 + 1000 * kwp + (4000 if bateria else 0)
    saldo, amortizacion = -inversion, None
    for ano in range(1, 26):
        flujo = ahorro * F("0.995") ** (ano - 1) - 30
        if ano == 13:
            flujo -= 150 * kwp + (3000 if bateria else 0)
        anterior, saldo = saldo, saldo + flujo
        if saldo < 0:
            amortizacion = None
        elif amortizacion is None:
            amortizacion = ano - 1 - anterior / flujo
    return inversion, ahorro, saldo, amortizacion


for nombre, datos in {
    "piso pequeño, 3 placas": (2000, 3, False),
    "casa media, 5 placas": (3600, 5, False),
    "casa con batería, 8 placas": (6000, 8, True),
    "negocio con sombras y presupuesto, 12 placas": (9000, 12, False, F("0.1"), 7500),
}.items():
    inversion, ahorro, saldo, amortizacion = hogar(*datos)
    anos = "no se recupera" if amortizacion is None else f"{float(amortizacion):.4f} años"
    print(f"{nombre}: {float(inversion):.2f} € | {float(ahorro):.2f} €/año | {float(saldo):.2f} € | {anos}")
