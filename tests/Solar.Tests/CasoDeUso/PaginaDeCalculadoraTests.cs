using Application.Common;
using Application.DTOs;
using Application.PublicSite;
using Application.Solar;
using Domain.Solar;
using Infrastructure.Solar;
using Microsoft.Extensions.Options;
using Moq;

namespace Solar.Tests.CasoDeUso;

/// <summary>Cuándo existe la calculadora y qué enseña su página (cambio calculadora-solar-pagina).</summary>
public class PaginaDeCalculadoraTests
{
    private static readonly SolarParameterSet SinFirmar = new EmbeddedSolarParametersSource().Get() with { ReviewedBy = null, ReviewedOn = null };
    private static readonly SolarParameterSet Firmadas = SinFirmar with { ReviewedBy = "Nombre Apellido", ReviewedOn = new DateOnly(2026, 12, 1) };

    private readonly Mock<IPublicContentReader> _reader = new();

    private static SolarCalculatorAvailability Disponibilidad(SolarParameterSet cifras, SolarCalculatorOptions opciones) =>
        new(Options.Create(opciones), Mock.Of<ISolarParametersSource>(s => s.Get() == cifras));

    private static async Task<SolarCalculatorStatus> Estado(SolarParameterSet cifras, SolarCalculatorOptions opciones) =>
        (await new GetSolarCalculatorStatusHandler(Disponibilidad(cifras, opciones)).HandleAsync(new())).Value;

    private Task<Result<SolarCalculatorPageData>> Pagina(
        SolarParameterSet cifras, SolarCalculatorOptions opciones, string ahora = "2026-12-10T10:00:00Z")
    {
        var fuente = Mock.Of<ISolarParametersSource>(s => s.Get() == cifras);
        var catalogo = new EmbeddedSolarProductionCatalog();
        var reloj = new Reloj(ahora);
        return new GetSolarCalculatorPageHandler(
                Disponibilidad(cifras, opciones), catalogo,
                new EstimateSolarSavingsHandler(catalogo, fuente, reloj), _reader.Object, Options.Create(opciones), fuente, reloj)
            .HandleAsync(new GetSolarCalculatorPageQuery());
    }

    [Theory]
    [InlineData(false, true, true, false)] // apagada, aunque las cifras estén firmadas
    [InlineData(true, true, true, true)]
    [InlineData(true, true, false, false)] // encendida sin firma
    [InlineData(true, false, false, true)] // vista previa de desarrollo
    public async Task Solo_existe_encendida_y_con_las_cifras_firmadas(bool encendida, bool exigeFirma, bool firmadas, bool disponible)
    {
        var estado = await Estado(firmadas ? Firmadas : SinFirmar, new() { Enabled = encendida, RequireReview = exigeFirma });

        Assert.Equal(disponible, estado.IsAvailable);
        Assert.Equal(disponible && !firmadas, estado.IsPreview);
    }

    [Fact]
    public void Por_defecto_esta_apagada_y_exige_la_firma()
    {
        Assert.False(new SolarCalculatorOptions().Enabled);
        Assert.True(new SolarCalculatorOptions().RequireReview);
    }

    [Fact]
    public void Apagada_no_lee_las_cifras()
    {
        var fuente = new Mock<ISolarParametersSource>(MockBehavior.Strict);
        Assert.False(new SolarCalculatorAvailability(Options.Create(new SolarCalculatorOptions()), fuente.Object).Current.IsAvailable);
    }

    [Fact]
    public async Task Si_no_esta_disponible_la_pagina_no_se_encuentra() =>
        Assert.Equal(ErrorType.NotFound, (await Pagina(SinFirmar, new() { Enabled = true })).Error!.Type);

    [Fact]
    public async Task La_pagina_lleva_las_provincias_en_orden_la_firma_y_un_ejemplo_del_propio_motor()
    {
        var pagina = (await Pagina(Firmadas, new() { Enabled = true })).Value;

        Assert.Equal(52, pagina.Locations.Count);
        Assert.Equal("Nombre Apellido", pagina.Status.ReviewedBy);
        // Orden del español: A Coruña, Álava, Albacete… y no Á al final.
        var provincias = pagina.Locations.Select(l => l.Province).ToList();
        Assert.True(provincias.IndexOf("Ávila") < provincias.IndexOf("Barcelona"));

        var directa = await new EstimateSolarSavingsHandler(
                new EmbeddedSolarProductionCatalog(), new EmbeddedSolarParametersSource(), TimeProvider.System)
            .HandleAsync(pagina.ExampleAnswers);
        Assert.Equal(directa.Value.Proposals[0].Central, pagina.Example.Proposals[0].Central);
        Assert.Null(pagina.Related);
    }

    [Theory]
    [InlineData("2026-12-31T22:30:00Z", true)] // todavía 31 de diciembre en Madrid
    [InlineData("2026-12-31T23:30:00Z", false)]
    public async Task La_pagina_dice_que_inmuebles_tienen_alguna_ayuda_hoy(string ahora, bool vigentes)
    {
        var pagina = (await Pagina(Firmadas, new() { Enabled = true }, ahora)).Value;

        Assert.Equal(vigentes ? [PropertyType.House, PropertyType.Flat] : [], pagina.PropertiesWithAid);
    }

    [Fact]
    public async Task Los_articulos_relacionados_salen_de_la_categoria_indicada()
    {
        _reader.Setup(r => r.GetCategoryBySlugAsync("ayudas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CategoryResponseDto { Id = "c1", Name = "Ayudas" });
        _reader.Setup(r => r.GetArticlesByCategoryAsync("c1", 1, 3, ArticleListOrder.Newest, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([new ArticleResponseDto { Id = "a1", CoverImageId = "i1" }], 1));
        _reader.Setup(r => r.GetImagesAsync(new[] { "i1" }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, ImageMetadataResponseDto> { ["i1"] = new() { Id = "i1" } });

        var pagina = (await Pagina(Firmadas, new() { Enabled = true, RelatedCategorySlug = "ayudas" })).Value;
        Assert.Equal("a1", Assert.Single(pagina.Related!.Articles).Id);
        Assert.Equal("Ayudas", pagina.Related.CategoryName);
        Assert.Contains("i1", pagina.Related.Images.Keys);

        Assert.Null((await Pagina(Firmadas, new() { Enabled = true, RelatedCategorySlug = "no-existe" })).Value.Related);
    }

    [Fact]
    public async Task El_marco_del_sitio_dice_si_hay_calculadora()
    {
        _reader.Setup(r => r.GetSiteChromeAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SiteChromeData([], [], [], [], [], []));

        Assert.True(await HayEnlace(Firmadas));
        Assert.False(await HayEnlace(SinFirmar));

        async Task<bool> HayEnlace(SolarParameterSet cifras) =>
            (await new GetSiteChromeHandler(_reader.Object, Disponibilidad(cifras, new() { Enabled = true }))
                .HandleAsync(new GetSiteChromeQuery())).Value.HasSolarCalculator;
    }
}
