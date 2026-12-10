using Application.Common;
using Application.Interfaces;
using Application.Redirects;
using Application.Security;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CasosDeUso.Tests.Redirecciones;

public class RedirectTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IRedirectRepository> _repo = new();

    private Task<Result<RedirectDto>> CreateAsync(string from, string to) =>
        new CreateRedirectHandler(_repo.Object, Mock.Of<IAuditTrail>(), new FixedClock(Now))
            .HandleAsync(new CreateRedirectCommand(from, to));

    private void Existing(string from, string to) =>
        _repo.Setup(r => r.GetByFromAsync(from, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Redirect.Create(from, to, automatic: false, Now));

    [Fact]
    public void Normaliza_mayusculas_y_barra_final()
    {
        var redirect = Redirect.Create(" /Articulos/Viejo/ ", "/articulos/nuevo", false, Now);
        Assert.Equal("/articulos/viejo", redirect.FromPath);
    }

    [Theory]
    [InlineData("/", "/articulos/nuevo")]
    [InlineData("/admin/usuarios", "/articulos/nuevo")]
    [InlineData("/ads.txt", "/articulos/nuevo")]
    [InlineData("/viejo", "https://otro.example")]
    [InlineData("/viejo", "//otro.example")]
    [InlineData("/viejo", "/\\otro.example")]
    [InlineData("/viejo", "/admin")]
    [InlineData("/viejo", "/viejo/")]
    [InlineData("/viejo?a=1", "/nuevo")]
    [InlineData("sin-barra", "/nuevo")]
    [InlineData(null, "/nuevo")]
    public void Rechaza_origenes_y_destinos_no_validos(string? from, string to) =>
        Assert.Throws<DomainValidationException>(() => Redirect.Create(from, to, false, Now));

    [Fact]
    public async Task El_destino_encadenado_se_resuelve_al_final()
    {
        Existing("/b", "/c");
        Assert.Equal("/c", (await CreateAsync("/a", "/b")).Value.ToPath);
    }

    [Fact]
    public async Task No_admite_bucles_ni_origenes_repetidos()
    {
        Existing("/b", "/a");
        Assert.Equal(ErrorType.Conflict, (await CreateAsync("/a", "/b")).Error!.Type);
        Assert.Equal(ErrorType.Conflict, (await CreateAsync("/b", "/c")).Error!.Type);
    }

    [Fact]
    public async Task El_alta_automatica_ignora_cambios_que_no_cambian_la_direccion()
    {
        var registrar = new RedirectRegistrar(
            _repo.Object, Mock.Of<IAuditTrail>(), new FixedClock(Now), NullLogger<RedirectRegistrar>.Instance);

        await registrar.SlugChangedAsync("/articulos/a", "/articulos/A");
        _repo.Verify(r => r.SaveFlattenedAsync(It.IsAny<Redirect>(), It.IsAny<CancellationToken>()), Times.Never);

        await registrar.SlugChangedAsync("/articulos/a", "/articulos/b");
        _repo.Verify(r => r.SaveFlattenedAsync(
            It.Is<Redirect>(x => x.Automatic && x.FromPath == "/articulos/a" && x.ToPath == "/articulos/b"),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
