using System.Net;
using Application.Common;
using Application.Security;
using Application.Solar;
using Application.Users;
using Domain.Entities;
using Domain.Solar;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using paginaWeb.Components.Admin;
using paginaWeb.Security;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>Pantalla de las cifras de la calculadora: una persona revisa, aprueba, rechaza y firma (ADR-013).</summary>
[Collection(SiteCollection.Name)]
public class SolarFiguresScreenTests(SiteFactory factory)
{
    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

    [Theory]
    [InlineData(AdminRole.Administrador, HttpStatusCode.OK)]
    [InlineData(AdminRole.Editor, HttpStatusCode.OK)]
    [InlineData(AdminRole.Autor, HttpStatusCode.Redirect)]
    [InlineData(AdminRole.Revisor, HttpStatusCode.Redirect)]
    public async Task Solo_la_abre_quien_puede_ver_las_cifras(AdminRole role, HttpStatusCode expected)
    {
        using var http = await AdminClient.SignInAsync(factory, role);
        using var response = await http.GetAsync("/admin/calculadora");

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.OK)
            Assert.Contains("Cifras de la calculadora", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Una_editora_revisa_aprueba_rechaza_y_firma_desde_la_pantalla()
    {
        var file = factory.Services.GetRequiredService<ISolarParametersFile>().Initial;
        var price = file.Values[SolarAssumptionIds.EnergyPrice];
        var surplus = file.Values[SolarAssumptionIds.SurplusPrice];
        var today = DateOnly.FromDateTime(DateTime.Today);
        var approve = await ProposeAsync(SolarAssumptionIds.EnergyPrice, price.Value + 0.01m, today, "OMIE, media de prueba");
        var reject = await ProposeAsync(SolarAssumptionIds.SurplusPrice, surplus.Value + 0.01m, today, "Excedentes de prueba");
        try
        {
            var user = await AdminClient.AddUserAsync(factory, AdminRole.Editor);
            using var scope = factory.Services.CreateScope();
            var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
            var principal = new AdminSession(user.Id, user.Username, user.DisplayName, user.Role, "sello", false).ToPrincipal();
            var screen = await FormHarness<SolarFiguresManager>.StartWithAsync(scope.ServiceProvider,
                before: () => accessor.HttpContext = new DefaultHttpContext { User = principal });
            await screen.UntilAsync(() => screen.Has($"[data-testid='proposal-{approve}']"), "sale la propuesta");

            var card = screen.Text($"[data-testid='proposal-{approve}']");
            Assert.Contains("OMIE, media de prueba", card);
            Assert.Contains("(agente)", card);
            Assert.Contains("ahorro al año", card);
            Assert.Contains("Versión 0", screen.Text("[data-testid='solar-signature']"));
            Assert.True(screen.Has("#signFigures[disabled]"));

            screen.Js.Confirm = true;
            await screen.ChangeAsync($"note-{reject}", "Fuente de otro año");
            await screen.ClickTextAsync("Rechazar", within: $"proposal-{reject}");
            await screen.ClickTextAsync("Aprobar", within: $"proposal-{approve}");

            var approved = await Db.SolarFigureProposals.Find(p => p.Id == approve).SingleAsync();
            var rejected = await Db.SolarFigureProposals.Find(p => p.Id == reject).SingleAsync();
            Assert.Equal((SolarProposalStatus.Approved, user.DisplayName), (approved.Status, approved.DecidedBy));
            Assert.Equal((SolarProposalStatus.Rejected, "Fuente de otro año"), (rejected.Status, rejected.DecisionNote));
            Assert.False(screen.Has($"[data-testid='proposal-{approve}']"));
            Assert.Contains("Versión 1", screen.Text("[data-testid='solar-signature']"));

            await screen.CheckAsync("solarConfirm", true);
            await screen.ClickAsync("signFigures");

            var signed = await Db.SolarFigures.Find(_ => true).SortByDescending(v => v.Number).FirstAsync();
            Assert.Equal((2, user.DisplayName), (signed.Number, signed.ReviewedBy));
            Assert.Contains($"Firmadas por {user.DisplayName}", screen.Text("[data-testid='solar-signature']"));
            Assert.Contains(screen.Js.Asked, q => q.StartsWith("¿Firmar las cifras de la versión 1?"));
        }
        finally
        {
            await Db.SolarFigureProposals.DeleteManyAsync(p => p.Id == approve || p.Id == reject);
            await Db.SolarFigures.DeleteManyAsync(_ => true);
            // Sin esperar a la caché: las pruebas siguientes deben ver las cifras del archivo.
            var parametersFile = factory.Services.GetRequiredService<ISolarParametersFile>();
            factory.Services.GetRequiredService<ISolarFiguresReader>().Use(
                new SolarFiguresSnapshot(parametersFile.Initial, parametersFile.Compose(parametersFile.Initial)));
        }
    }

    [Fact]
    public async Task Sin_permiso_la_pantalla_no_enseña_cifras_ni_acciones()
    {
        using var scope = factory.Services.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var screen = await FormHarness<SolarFiguresManager>.StartWithAsync(scope.ServiceProvider,
            before: () => accessor.HttpContext = new DefaultHttpContext
            {
                User = new AdminSession("b00000000000000000000009", "eva", "Eva", AdminRole.Autor, "sello", false).ToPrincipal()
            });

        await screen.UntilAsync(() => screen.Has("[role=alert]"), "avisa de que no tiene permiso");
        Assert.False(screen.Has("#solarValuesTitle"));
        Assert.False(screen.Has("#signFigures"));
        Assert.False(screen.Has("#solarTarget"));
    }

    /// <summary>
    /// Un céntimo más que el archivo. No sirve proponer el mismo valor con la consulta de hoy: el archivo puede
    /// estar consultado hoy mismo.
    /// </summary>
    private async Task<string> ProposeAsync(string id, decimal value, DateOnly consultedOn, string source)
    {
        using var scope = factory.CreateSystemScope();
        var propose = scope.ServiceProvider.GetRequiredService<ICommandHandler<ProposeSolarFigureCommand, SolarProposalView>>();
        var result = await propose.HandleAsync(new ProposeSolarFigureCommand(
            id, SolarFigureField.Value, value, null, source, "https://www.omie.es/prueba", consultedOn, "Subida de prueba"));
        Assert.True(result.IsSuccess, result.Error?.Message);
        await Db.SolarFigureProposals.UpdateOneAsync(
            p => p.Id == result.Value.Id, Builders<SolarFigureProposal>.Update.Set(p => p.ProposedByAgent, true));
        return result.Value.Id;
    }
}
