using System.Net.Http.Headers;
using System.Text.Json;
using Application.ApiKeys;
using Application.Common;
using Application.Interfaces;
using Application.Solar;
using Domain.Entities;
using Domain.Solar;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Mcp;

/// <summary>Un agente vigila y propone las cifras de la calculadora; no aprueba ni firma (ADR-013).</summary>
[Collection(SiteCollection.Name)]
public class SolarFiguresMcpTests(SiteFactory factory)
{
    private static readonly Uri Endpoint = new(SiteFactory.BaseUrl + "/mcp");
    private static readonly string Today = DateTime.Today.ToString("yyyy-MM-dd");

    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

    private async Task<McpClient> ConnectAsync(params string[] scopes)
    {
        using var scope = factory.CreateSystemScope();
        var create = scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateApiKeyCommand, CreatedApiKey>>();
        var secret = (await create.HandleAsync(new CreateApiKeyCommand($"cifras-{Guid.NewGuid():N}", scopes, null))).Value.Secret;

        var http = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(SiteFactory.BaseUrl) });
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        return await McpClient.CreateAsync(new HttpClientTransport(
            new HttpClientTransportOptions { Endpoint = Endpoint, TransportMode = HttpTransportMode.StreamableHttp }, http, ownsHttpClient: true));
    }

    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));

    private static async Task<JsonElement> CallAsync(McpClient client, string tool, Dictionary<string, object?>? args = null)
    {
        var result = await client.CallToolAsync(tool, args);
        Assert.True(result.IsError != true, $"{tool}: {TextOf(result)}");
        return JsonDocument.Parse(TextOf(result)).RootElement;
    }

    [Fact]
    public async Task Cada_ambito_de_la_calculadora_da_solo_sus_herramientas()
    {
        await using var read = await ConnectAsync(ApiScopes.SolarRead);
        Assert.Equal(["solar_parameters_get", "solar_parameters_health"], (await read.ListToolsAsync()).Select(t => t.Name).Order());

        await using var propose = await ConnectAsync(ApiScopes.SolarPropose);
        Assert.Equal("solar_parameters_propose", Assert.Single(await propose.ListToolsAsync()).Name);

        await using var all = await ConnectAsync([.. ApiScopes.All]);
        Assert.DoesNotContain(await all.ListToolsAsync(), t => t.Name.Contains("approve") || t.Name.Contains("sign"));
    }

    [Fact]
    public async Task Un_agente_lee_las_cifras_y_los_avisos()
    {
        await using var client = await ConnectAsync(ApiScopes.SolarRead);

        var figures = await CallAsync(client, "solar_parameters_get");
        var price = figures.GetProperty("values").EnumerateArray().Single(v => v.GetProperty("id").GetString() == SolarAssumptionIds.EnergyPrice);
        Assert.Equal("€/kWh", price.GetProperty("unit").GetString());
        Assert.Equal(60, price.GetProperty("reviewEveryDays").GetInt32());
        Assert.Contains(figures.GetProperty("aids").EnumerateArray(), a => a.GetProperty("id").GetString() == "irpf-autoconsumo-vivienda");

        var health = await CallAsync(client, "solar_parameters_health");
        Assert.Equal("/admin/calculadora", health.GetProperty("reviewPath").GetString());
        Assert.Equal(JsonValueKind.Array, health.GetProperty("warnings").ValueKind);
    }

    [Fact]
    public async Task Una_propuesta_queda_pendiente_con_su_efecto_y_no_cambia_la_calculadora()
    {
        await using var client = await ConnectAsync(ApiScopes.SolarRead, ApiScopes.SolarPropose);
        var versions = await Db.SolarFigures.CountDocumentsAsync(_ => true);

        var proposal = await CallAsync(client, "solar_parameters_propose", new()
        {
            ["target"] = "irpf-autoconsumo-vivienda",
            ["field"] = "hasta",
            ["date"] = "2027-12-31",
            ["source"] = "Prórroga en el BOE (prueba)",
            ["url"] = "https://www.boe.es/prueba",
            ["consultedOn"] = Today,
            ["reason"] = "La deducción se prorroga un año."
        });

        var id = proposal.GetProperty("id").GetString()!;
        try
        {
            Assert.Equal(("pendiente", "2027-12-31", "/admin/calculadora"),
                (proposal.GetProperty("status").GetString(), proposal.GetProperty("proposed").GetString(), proposal.GetProperty("reviewPath").GetString()));
            Assert.Equal(JsonValueKind.Object, proposal.GetProperty("impact").ValueKind);

            var stored = await Db.SolarFigureProposals.Find(p => p.Id == id).SingleAsync();
            Assert.Equal((SolarProposalStatus.Pending, true), (stored.Status, stored.ProposedByAgent));
            Assert.Equal(versions, await Db.SolarFigures.CountDocumentsAsync(_ => true));

            var pending = (await CallAsync(client, "solar_parameters_get")).GetProperty("pending").EnumerateArray();
            Assert.Contains(pending, p => p.GetProperty("id").GetString() == id);
        }
        finally
        {
            await Db.SolarFigureProposals.DeleteOneAsync(p => p.Id == id);
        }
    }

    [Fact]
    public async Task Una_cifra_imposible_devuelve_un_error_que_se_entiende()
    {
        await using var client = await ConnectAsync(ApiScopes.SolarPropose);

        var result = await client.CallToolAsync("solar_parameters_propose", new Dictionary<string, object?>
        {
            ["target"] = SolarAssumptionIds.EnergyPrice,
            ["field"] = "valor",
            ["value"] = 20,
            ["source"] = "Céntimos por error",
            ["url"] = "https://www.omie.es/",
            ["consultedOn"] = Today,
            ["reason"] = "Prueba de un valor fuera de rango."
        });

        Assert.True(result.IsError);
        Assert.Contains("debe estar entre", TextOf(result));
        Assert.Equal(0, await Db.SolarFigureProposals.CountDocumentsAsync(p => p.Source == "Céntimos por error"));
    }

    [Fact]
    public async Task Las_versiones_y_las_propuestas_se_guardan_y_se_leen_igual()
    {
        using var scope = factory.CreateSystemScope();
        var repository = scope.ServiceProvider.GetRequiredService<ISolarFigureRepository>();
        var initial = scope.ServiceProvider.GetRequiredService<ISolarParametersFile>().Initial;
        var now = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var today = new DateOnly(2026, 12, 12);
        var change = new SolarFigureChange(
            new SolarFigureTarget("irpf-autoconsumo-vivienda", SolarFigureField.AidUntil), null, new DateOnly(2027, 12, 31),
            "BOE", "https://www.boe.es/prueba", today);
        var version = initial.Apply(change, "Ana", now, today, null).Sign("Ana", now, today);
        var proposal = SolarFigureProposal.Create(change, "Prórroga", 0, "Agente", true, now, today);

        try
        {
            Assert.True(await repository.TryAppendVersionAsync(version));
            Assert.False(await repository.TryAppendVersionAsync(initial.Apply(change, "Luis", now, today, null).Sign("Luis", now, today)));
            await repository.AddProposalAsync(proposal);

            var read = (await repository.GetLatestVersionAsync())!;
            Assert.Equal(version.Values, read.Values);
            Assert.Equal(version.Aids, read.Aids);
            Assert.Equal((2, "Ana", today), (read.Number, read.ReviewedBy, read.ReviewedOn));

            var stored = (await repository.GetProposalAsync(proposal.Id))!;
            Assert.Equal((change.Target, change.Date, SolarProposalStatus.Pending), (stored.Target, stored.Date, stored.Status));
            Assert.Null(await repository.GetProposalAsync("no-es-un-id"));
        }
        finally
        {
            await Db.SolarFigures.DeleteOneAsync(v => v.Id == version.Id);
            await Db.SolarFigureProposals.DeleteOneAsync(p => p.Id == proposal.Id);
        }
    }
}
