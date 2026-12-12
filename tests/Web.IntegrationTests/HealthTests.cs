using System.Net;
using Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

[Collection(SiteCollection.Name)]
public sealed class HealthTests(SiteFactory factory)
{
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Los_endpoints_de_salud_responden_healthy(string path)
    {
        using var client = factory.CreatePublicClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task La_comprobacion_de_MongoDB_falla_sin_servidor_y_sin_exponer_detalles()
    {
        // Puerto sin servidor y selección de servidor corta: la comprobación debe fallar rápido.
        var context = new MongoDbContext(Options.Create(new MongoDbSettings
        {
            ConnectionString = "mongodb://127.0.0.1:1/?serverSelectionTimeoutMS=500&connectTimeoutMS=500",
            DatabaseName = "sin_servidor"
        }));
        var check = new MongoDbHealthCheck(context);
        var registration = new HealthCheckRegistration("mongodb", check, HealthStatus.Unhealthy, ["ready"]);

        var result = await check.CheckHealthAsync(new HealthCheckContext { Registration = registration });

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Equal("MongoDB no responde.", result.Description);
    }
}
