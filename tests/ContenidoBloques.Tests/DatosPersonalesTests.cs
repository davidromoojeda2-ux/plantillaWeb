using Domain.Content;

namespace ContenidoBloques.Tests;

/// <summary>Datos personales que no deben ir en un caso ni en un artículo (cambio redaccion-con-experiencia).</summary>
public class DatosPersonalesTests
{
    [Theory]
    [InlineData("Escribe a marta.lopez+solar@gmail.com para verlo.", "un correo electrónico")]
    [InlineData("Llama al 612345678.", "un teléfono")]
    [InlineData("Llama al 612 345 678.", "un teléfono")]
    [InlineData("Llama al 612 34 56 78.", "un teléfono")]
    [InlineData("Llama al 612.345.678.", "un teléfono")]
    [InlineData("Llama al +34 612-345-678.", "un teléfono")]
    [InlineData("Llama al 0034612345678.", "un teléfono")]
    [InlineData("Llama al 91 456 49 00.", "un teléfono")]
    [InlineData("Llama al 612\u00a0345\u00a0678.", "un teléfono")]
    [InlineData("Su DNI es 12345678Z.", "un DNI o NIE")]
    [InlineData("Su DNI es 12.345.678-Z.", "un DNI o NIE")]
    [InlineData("Su DNI es 12345678 Z.", "un DNI o NIE")]
    [InlineData("Su NIE es X1234567L.", "un DNI o NIE")]
    [InlineData("El CUPS es ES0021000000000000AA0F.", "un CUPS")]
    [InlineData("El CUPS es ES 0021 0000 0000 0000 AA.", "un CUPS")]
    [InlineData("Dato: 612 345678", "un teléfono")]
    [InlineData("Dato: 612345 678", "un teléfono")]
    [InlineData("Dato: 91 1234567", "un teléfono")]
    [InlineData("Dato: 91 123 4567", "un teléfono")]
    [InlineData("Dato: 6 12 34 56 78", "un teléfono")]
    [InlineData("Dato: 612  345  678", "un teléfono")]
    [InlineData("Dato: 612\u2013345\u2013678", "un teléfono")]
    [InlineData("Dato: 612 - 345 - 678", "un teléfono")]
    [InlineData("Dato: 612/345/678", "un teléfono")]
    [InlineData("Dato: 612\u200b345\u200b678", "un teléfono")]
    [InlineData("Dato: +34 (612) 345 678", "un teléfono")]
    [InlineData("Dato: 34612345678", "un teléfono")]
    [InlineData("Dato: https://wa.me/34612345678", "un teléfono")]
    [InlineData("Dato: 612 345 678 mil gracias", "un teléfono")]
    [InlineData("Dato: 612345678,3º", "un teléfono")]
    [InlineData("Dato: \u0666\u0661\u0662345678", "un teléfono")]
    [InlineData("Dato: 12 345 678 Z", "un DNI o NIE")]
    [InlineData("Dato: 12345678 - Z", "un DNI o NIE")]
    [InlineData("Dato: DNI12345678Z", "un DNI o NIE")]
    [InlineData("Dato: X 1234567 L", "un DNI o NIE")]
    [InlineData("Dato: x-1234567-l", "un DNI o NIE")]
    [InlineData("Dato: \u0661\u0662\u0663\u0664\u0665\u0666\u0667\u0668Z", "un DNI o NIE")]
    [InlineData("Dato: marta @ gmail.com", "un correo electrónico")]
    [InlineData("Dato: marta [at] gmail.com", "un correo electrónico")]
    [InlineData("Dato: marta(Arroba)gmail.com", "un correo electrónico")]
    [InlineData("Dato: 612345678/913456789", "un teléfono")]
    [InlineData("Dato: 612 345 678-913 456 789", "un teléfono")]
    [InlineData("Dato: 612·345·678", "un teléfono")]
    [InlineData("Dato: 12345678-z", "un DNI o NIE")]
    [InlineData("Dato: 12.345.678 z", "un DNI o NIE")]
    [InlineData("Dato: ES-0021-0000-0000-0000-AA-0F", "un CUPS")]
    public void Se_reconocen(string text, string kind) => Assert.Equal([kind], PersonalData.KindsIn(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Chalet en Getafe con 4 kWp y 18 € menos al mes.")]
    [InlineData("El plan reparte 600.000.000 € hasta 2027.")]
    [InlineData("Se generaron 912 345 678 kWh en 2025.")]
    [InlineData("Unos 700 000 000 millones de euros.")]
    [InlineData("Llama gratis al 900 123 456 o al 901 12 34 56.")]
    [InlineData("Del 8-12-2026 10:00 al 9-12-2026 11:30.")]
    [InlineData("Referencia 1612345678901.")]
    [InlineData("El expediente 12345678A no lleva la letra de un DNI.")]
    [InlineData("La norma UNE-EN 61215 y el Real Decreto 244/2019.")]
    [InlineData("Síguenos en @unautonomo.")]
    [InlineData("Síguenos en @unautonomo.com para más.")]
    [InlineData("Entre 6.000 - 10.000 € y 8.500-12.000 kWh.")]
    [InlineData("Unos 612.345.678,50 € en total.")]
    [InlineData("Se evitaron 689.123.456 toneladas en 912.345.678 habitantes.")]
    [InlineData("Unos 912.345.678 de kWh y 612345678 kVA.")]
    [InlineData("Placas de 600 650 700 vatios.")]
    [InlineData("Quedan 10 000 013 a repartir.")]
    [InlineData("7.500 - 10.500")]
    [InlineData("8.500 – 12.000")]
    [InlineData("8 500 / 12 000")]
    [InlineData("Vence el 6-12-2026 10 h, el 9/12/2026 11 h o el 16-9-2026 10 h.")]
    [InlineData("El expediente \u0661\u0662\u0663\u0664\u0665\u0666\u0667\u0668A no lleva la letra de un DNI.")]
    public void No_se_confunden_con_otras_cifras(string? text) => Assert.Empty(PersonalData.KindsIn(text));

    [Theory]
    [InlineData("6 ")]
    [InlineData("6 - ")]
    [InlineData("12.345.678 ")]
    [InlineData("a.")]
    [InlineData("a@a")]
    [InlineData("ES 0021 ")]
    public void Un_texto_hostil_se_mira_en_poco_tiempo(string piece)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        _ = PersonalData.KindsIn(string.Concat(Enumerable.Repeat(piece, 200_000 / piece.Length)));
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(2), $"Tardó {clock.Elapsed.TotalSeconds:0.0} s.");
    }

    [Fact]
    public void Dice_cada_tipo_una_sola_vez() =>
        Assert.Equal(["un correo electrónico", "un teléfono"], PersonalData.KindsIn("612345678, 612345679 y ana@example.com"));
}
