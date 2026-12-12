using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Punto de cálculo de la calculadora solar (cambio calculadora-solar-pagina).</summary>
[Collection(SiteCollection.Name)]
public sealed class SolarCalculatorEndpointTests(SiteFactory factory)
{
    private const string Ruta = "/calculadora-solar/estimacion";

    private static JsonObject Respuestas(params (string Campo, JsonNode? Valor)[] cambios)
    {
        var respuestas = new JsonObject
        {
            ["property"] = "house", ["monthlyBill"] = 80, ["pattern"] = "spread", ["locationId"] = "madrid",
            ["pitch"] = "normal", ["orientation"] = "south", ["battery"] = "without"
        };
        foreach (var (campo, valor) in cambios)
            respuestas[campo] = valor;
        return respuestas;
    }

    private static WebApplicationFactory<Program>? _sitio;

    private HttpClient Cliente() => (_sitio ??= factory.WithSolarCalculator()).CreatePublic();

    /// <summary>Los importes llevan espacio duro para no partirse en dos líneas.</summary>
    private static string? Texto(JsonNode? nodo) => ((string?)nodo)?.Replace('\u00A0', ' ');

    private static async Task<string> CampoConError(HttpResponseMessage respuesta)
    {
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        var problema = (await respuesta.Content.ReadFromJsonAsync<JsonObject>())!;
        return Assert.Single(problema["errors"]!.AsObject()).Key;
    }

    [Fact]
    public async Task Apagada_el_calculo_no_existe()
    {
        using var client = factory.CreatePublicClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(Ruta, Respuestas())).StatusCode);
    }

    [Fact]
    public async Task Devuelve_las_cifras_del_caso_de_uso_con_formato_espanol()
    {
        using var client = Cliente();
        var respuesta = await client.PostAsJsonAsync(Ruta, Respuestas());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("no-store", respuesta.Headers.CacheControl!.ToString());
        Assert.False(respuesta.Headers.Contains("Set-Cookie"));

        var propuesta = (await respuesta.Content.ReadFromJsonAsync<JsonObject>())!["proposals"]!.AsArray().Single()!;
        Assert.Equal("3.363 €", Texto(propuesta["investment"]));
        Assert.Equal("5 placas", Texto(propuesta["panels"]));
        Assert.Equal("Caso central: 460 € al año", Texto(propuesta["savingNote"]));
        Assert.Equal("De 7,5 a 16 años", Texto(propuesta["payback"]));
        Assert.Equal("Caso central: 9,5 años", Texto(propuesta["paybackNote"]));
        Assert.Equal(12, propuesta["months"]!.AsArray().Count);
        Assert.Equal(26, propuesta["years"]!.AsArray().Count);
        // Con las cifras de 2026 este caso se recupera antes del cambio de inversor; el texto lo prueba SolarCalculatorTextTests.
        Assert.Null(propuesta["paybackDelay"]);
        Assert.StartsWith("Lo que más pesa es ", Texto(propuesta["sensitivity"]!["headline"]));
        Assert.Equal(4, propuesta["sensitivity"]!["rows"]!.AsArray().Count);
        Assert.Null(propuesta["quote"]);
        Assert.Null(propuesta["batteryBreakEven"]);
    }

    [Fact]
    public async Task Con_presupuesto_y_bateria_valora_el_presupuesto_y_dice_cuando_compensa_la_bateria()
    {
        using var client = Cliente();
        var respuesta = await client.PostAsJsonAsync(Ruta, Respuestas(
            ("battery", "with"), ("panels", 4), ("quote", 9000), ("batteryCost", 4000), ("batteryCapacityKwh", 5)));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var propuesta = (await respuesta.Content.ReadFromJsonAsync<JsonObject>())!["proposals"]!.AsArray().Single()!;
        Assert.StartsWith("Tu presupuesto: 9.000 € por 1,8 kWp", Texto(propuesta["quote"]!["price"]));
        Assert.StartsWith("Está ", Texto(propuesta["quote"]!["verdict"]));
        Assert.EndsWith("la tuya cuesta 4.000 €.", Texto(propuesta["batteryBreakEven"]));
    }

    [Fact]
    public async Task La_capacidad_de_la_bateria_sin_su_precio_senala_el_precio()
    {
        using var client = Cliente();
        var respuesta = await client.PostAsJsonAsync(Ruta, Respuestas(("battery", "with"), ("batteryCapacityKwh", 10)));
        Assert.Equal("batteryCost", await CampoConError(respuesta));
    }

    [Fact]
    public async Task Al_comparar_devuelve_las_dos_propuestas()
    {
        using var client = Cliente();
        var json = await (await client.PostAsJsonAsync(Ruta, Respuestas(("battery", "compare")))).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal([false, true], json!["proposals"]!.AsArray().Select(p => (bool)p!["hasBattery"]!));
    }

    [Theory]
    [InlineData("monthlyBill", "5")]
    [InlineData("orientation", "\"norte\"")]
    [InlineData("orientation", "\"0\"")]
    [InlineData("property", "\"castillo\"")]
    [InlineData("locationId", "\"atlantida\"")]
    [InlineData("pattern", "null")]
    [InlineData("panels", "\"muchas\"")]
    [InlineData("panels", "4.5")]
    public async Task Un_dato_no_valido_senala_su_campo(string campo, string valor)
    {
        using var client = Cliente();
        Assert.Equal(campo, await CampoConError(await client.PostAsJsonAsync(Ruta, Respuestas((campo, JsonNode.Parse(valor))))));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("")]
    public async Task Un_cuerpo_que_no_se_entiende_es_un_400_sin_detalles_internos(string cuerpo)
    {
        using var client = Cliente();
        var respuesta = await client.PostAsync(Ruta, new StringContent(cuerpo, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.DoesNotContain("System.", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Solo_acepta_JSON_y_cuerpos_pequenos()
    {
        using var client = Cliente();
        var formulario = await client.PostAsync(Ruta, new FormUrlEncodedContent([new("property", "house")]));
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, formulario.StatusCode);

        var enorme = await client.PostAsync(Ruta, new StringContent(
            Respuestas(("relleno", new string('a', 5000))).ToJsonString(), Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, enorme.StatusCode);
    }

    [Fact]
    public async Task Al_pasar_del_limite_pide_esperar()
    {
        using var client = factory.WithSolarCalculator(("SolarCalculator:EstimatesPerMinute", "2")).CreatePublic();
        await client.PostAsJsonAsync(Ruta, Respuestas());
        await client.PostAsJsonAsync(Ruta, Respuestas());
        var tercera = await client.PostAsJsonAsync(Ruta, Respuestas());

        Assert.Equal(HttpStatusCode.TooManyRequests, tercera.StatusCode);
        Assert.Contains("minuto", (string?)(await tercera.Content.ReadFromJsonAsync<JsonObject>())!["title"]);
    }

    [Fact]
    public async Task Los_registros_no_contienen_las_respuestas()
    {
        var registros = new LogRecorder();
        using var client = factory.WithSolarCalculator()
            .WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddLogging(l => l.AddProvider(registros).AddFilter<LogRecorder>((_, nivel) => nivel >= LogLevel.Debug))))
            .CreatePublic();

        await client.PostAsJsonAsync(Ruta, Respuestas(("monthlyBill", 83.17)));
        await client.PostAsJsonAsync(Ruta, Respuestas(("monthlyBill", 1383.17)));

        Assert.Contains(registros.Lines, l => l.Contains(Ruta));
        Assert.DoesNotContain(registros.Lines, l => l.Contains("83.17") || l.Contains("83,17"));
    }

    /// <summary>
    /// El navegador prueba su contrato con este archivo. Si cambia la respuesta, la prueba lo reescribe y
    /// falla: revisa la diferencia y adapta <c>contract.ts</c> (lo exige <c>pnpm run check:js</c>).
    /// </summary>
    [Fact]
    public async Task El_ejemplo_que_usa_el_navegador_coincide_con_la_respuesta()
    {
        var archivo = Path.Combine(RaizDelRepositorio(), "paginaWeb", "Scripts", "calculadora", "estimate.sample.json");
        var guardado = await File.ReadAllTextAsync(archivo);
        var peticion = JsonNode.Parse(guardado)!["request"]!;

        using var client = factory.WithSolarCalculator()
            .WithFixedClock()
            .CreatePublic();
        var respuesta = await client.PostAsJsonAsync(Ruta, peticion);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var actual = new JsonObject { ["request"] = peticion.DeepClone(), ["response"] = await respuesta.Content.ReadFromJsonAsync<JsonNode>() }
            .ToJsonString(new JsonSerializerOptions { WriteIndented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n";
        if (guardado.Replace("\r\n", "\n") != actual)
        {
            await File.WriteAllTextAsync(archivo, actual);
            Assert.Fail("La respuesta ha cambiado: se ha reescrito estimate.sample.json.");
        }
    }

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(carpeta!.FullName, "paginaWeb.slnx")))
            carpeta = carpeta.Parent;
        return carpeta.FullName;
    }
}
