using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UglyToad.PdfPig;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Descarga del informe en PDF (cambio calculadora-solar-pdf).</summary>
[Collection(SiteCollection.Name)]
public sealed class SolarReportEndpointTests(SiteFactory factory)
{
    private const string Ruta = "/calculadora-solar/informe";
    private const string Estimacion = "/calculadora-solar/estimacion";

    private static JsonObject Respuestas(params (string Campo, JsonNode? Valor)[] cambios)
    {
        var respuestas = new JsonObject
        {
            ["property"] = "house", ["monthlyBill"] = 80, ["pattern"] = "spread", ["locationId"] = "madrid",
            ["pitch"] = "normal", ["orientation"] = "south", ["battery"] = "compare"
        };
        foreach (var (campo, valor) in cambios)
            respuestas[campo] = valor;
        return respuestas;
    }

    private static async Task<string> Texto(HttpResponseMessage respuesta)
    {
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var pdf = PdfDocument.Open(await respuesta.Content.ReadAsByteArrayAsync());
        return SinEspacios(string.Concat(pdf.GetPages().SelectMany(p => p.Letters).Select(l => l.Value)));
    }

    private static string SinEspacios(string texto) => string.Concat(texto.Where(c => !char.IsWhiteSpace(c)));

    [Fact]
    public async Task Descarga_un_PDF_que_no_se_guarda_en_ningun_sitio()
    {
        using var client = factory.WithSolarCalculator().CreatePublic();
        var respuesta = await client.PostAsJsonAsync(Ruta, Respuestas());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("application/pdf", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", respuesta.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Matches(@"^estimacion-solar-\d{4}-\d{2}-\d{2}\.pdf$", respuesta.Content.Headers.ContentDisposition?.FileName);
        Assert.Contains("no-store", respuesta.Headers.CacheControl!.ToString());
        Assert.False(respuesta.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Dice_lo_mismo_que_la_estimacion_e_ignora_las_cifras_que_le_manden()
    {
        using var client = factory.WithSolarCalculator().CreatePublic();
        var pagina = (await (await client.PostAsJsonAsync(Estimacion, Respuestas())).Content.ReadFromJsonAsync<JsonObject>())!;
        var texto = await Texto(await client.PostAsJsonAsync(Ruta, Respuestas(("saving", "De 9.999 € a 9.999 €"), ("annualSaving", 98765), ("payback", "1 año"))));

        foreach (var propuesta in pagina["proposals"]!.AsArray())
            foreach (var campo in new[] { "saving", "savingNote", "payback", "paybackNote", "investment", "size", "panels", "coverage" })
                Assert.Contains(SinEspacios((string)propuesta![campo]!), texto);
        Assert.DoesNotContain("9.999", texto);
        Assert.DoesNotContain("98765", texto);
        Assert.Contains($"{SiteFactory.BaseUrl.TrimEnd('/')}/calculadora-solar", texto);
    }

    [Fact]
    public async Task Un_dato_no_valido_senala_su_campo_sin_generar_nada()
    {
        using var client = factory.WithSolarCalculator().CreatePublic();
        var respuesta = await client.PostAsJsonAsync(Ruta, Respuestas(("monthlyBill", 5)));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Equal("monthlyBill", Assert.Single((await respuesta.Content.ReadFromJsonAsync<JsonObject>())!["errors"]!.AsObject()).Key);
    }

    [Fact]
    public async Task Apagada_o_sin_firma_no_existe()
    {
        using var apagada = factory.CreatePublicClient();
        using var sinFirma = factory.WithSolarCalculator(signed: false).CreatePublic();

        Assert.Equal(HttpStatusCode.NotFound, (await apagada.PostAsJsonAsync(Ruta, Respuestas())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sinFirma.PostAsJsonAsync(Ruta, Respuestas())).StatusCode);
    }

    [Fact]
    public async Task Su_limite_no_impide_seguir_calculando()
    {
        using var client = factory.WithSolarCalculator(("SolarCalculator:ReportsPerMinute", "1")).CreatePublic();
        await client.PostAsJsonAsync(Ruta, Respuestas());
        var segundo = await client.PostAsJsonAsync(Ruta, Respuestas());

        Assert.Equal(HttpStatusCode.TooManyRequests, segundo.StatusCode);
        Assert.Contains("informes", (string?)(await segundo.Content.ReadFromJsonAsync<JsonObject>())!["title"]);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(Estimacion, Respuestas())).StatusCode);
    }

    [Fact]
    public async Task Los_registros_no_contienen_las_respuestas()
    {
        var registros = new LogRecorder();
        using var client = factory.WithSolarCalculator()
            .WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddLogging(l => l.AddProvider(registros).AddFilter<LogRecorder>((_, nivel) => nivel >= LogLevel.Debug))))
            .CreatePublic();

        await client.PostAsJsonAsync(Ruta, Respuestas(("monthlyBill", 83.17)));

        Assert.Contains(registros.Lines, l => l.Contains(Ruta));
        Assert.DoesNotContain(registros.Lines, l => l.Contains("83.17") || l.Contains("83,17"));
    }
}
