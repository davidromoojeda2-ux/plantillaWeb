using Application.Common;
using Application.Configuration;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Pages;
using Application.Realtime;
using Application.Redirects;
using Application.Services;
using Domain.Entities;
using Microsoft.Extensions.Options;
using Moq;

namespace CasosDeUso.Tests.Paginas;

/// <summary>Guardar páginas informativas como caso de uso (cambio <c>fase-7-formularios-blazor</c>, tarea 2).</summary>
public class SavePageTests
{
    private readonly Dictionary<string, InformativePage> _store = [];
    private readonly Mock<IInformativePageRepository> _repo = new();
    private readonly Mock<IRedirectRegistrar> _redirects = new();
    private readonly Mock<ICmsChangePublisher> _changes = new();
    private readonly InMemoryVersions _versions = new();

    public SavePageTests()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync((string id) => _store.GetValueOrDefault(id));
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(() => [.. _store.Values]);
        _repo.Setup(r => r.InsertAsync(It.IsAny<InformativePage>())).Callback((InformativePage p) => _store[p.Id] = p).Returns(Task.CompletedTask);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<InformativePage>())).Callback((InformativePage p) =>
        {
            p.UpdatedAt = DateTime.UtcNow;
            _store[p.Id] = p;
        }).Returns(Task.CompletedTask);
        _repo.Setup(r => r.SlugExistsAsync(It.IsAny<string>(), It.IsAny<string?>()))
            .ReturnsAsync((string slug, string? exclude) => _store.Values.Any(p => p.Slug == slug && p.Id != exclude));
    }

    private IPageService Service()
    {
        var html = new Mock<IHtmlSanitizer>();
        html.Setup(h => h.Sanitize(It.IsAny<string?>())).Returns((string? s) => s ?? string.Empty);
        html.Setup(h => h.ToPlainText(It.IsAny<string?>())).Returns((string? s) => s ?? string.Empty);
        return new PageService(
            _repo.Object, new ContentBodySanitizer(html.Object, Options.Create(new ContentSecurityOptions())),
            FakeHistory.Create(_versions), _redirects.Object, _changes.Object);
    }

    private ICommandHandler<SavePageCommand, PageResponseDto> Save() =>
        new DomainExceptionCommandDecorator<SavePageCommand, PageResponseDto>(new SavePageHandler(Service()));

    private static PageDto Dto(Action<PageDto>? change = null)
    {
        var dto = new PageDto
        {
            Title = "Políticas de calidad", Slug = "politicas-de-calidad", Subtitle = "Cómo trabajamos.",
            Blocks = [new ContentParagraphBlockDto { Text = "Texto de la página." }]
        };
        change?.Invoke(dto);
        return dto;
    }

    private async Task<PageResponseDto> SavedAsync(PageDto? dto = null, string? id = null)
    {
        var result = await Save().HandleAsync(new SavePageCommand(id, dto ?? Dto()));
        Assert.True(result.IsSuccess, result.Error?.Message);
        return result.Value;
    }

    private void Fixed(string slug) =>
        _store["f1"] = new InformativePage { Id = "f1", Title = "Contacto", Slug = slug, Order = 1, ShowInFooter = true, Blocks = [new Domain.ContentBlocks.ContentParagraphBlock()] };

    [Fact]
    public async Task Crear_pone_la_pagina_al_final_del_orden()
    {
        await SavedAsync(Dto(d => { d.Slug = "una"; d.Order = 9; }));
        await SavedAsync(Dto(d => d.Slug = "otra"));

        Assert.Equal([1, 2], _store.Values.Select(p => p.Order).Order());
    }

    [Fact]
    public async Task Una_pagina_sin_subtitulo_se_guarda()
    {
        var saved = await SavedAsync(Dto(d => d.Subtitle = string.Empty));

        Assert.Equal(string.Empty, saved.Subtitle);
    }

    [Theory]
    [InlineData("Ab", "Title")]
    [InlineData("", "Title")]
    public async Task Crear_rechaza_un_titulo_fuera_de_limites(string title, string field)
    {
        var result = await Save().HandleAsync(new SavePageCommand(null, Dto(d => d.Title = title)));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(field, result.Error.Field);
        Assert.Empty(_store);
    }

    [Fact]
    public async Task Crear_rechaza_un_subtitulo_de_mas_de_300_caracteres()
    {
        var result = await Save().HandleAsync(new SavePageCommand(null, Dto(d => d.Subtitle = new string('a', 301))));

        Assert.Equal("Subtitle", result.Error!.Field);
    }

    [Theory]
    [InlineData("Mi Página")]
    [InlineData("mi/pagina")]
    [InlineData("página")]
    public async Task Crear_rechaza_una_direccion_con_formato_no_valido(string slug)
    {
        var result = await Save().HandleAsync(new SavePageCommand(null, Dto(d => d.Slug = slug)));

        Assert.Equal("Slug", result.Error!.Field);
        Assert.Empty(_store);
    }

    [Fact]
    public async Task Una_direccion_repetida_es_un_conflicto_en_Slug()
    {
        await SavedAsync();

        var result = await Save().HandleAsync(new SavePageCommand(null, Dto()));

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("Slug", result.Error.Field);
    }

    [Fact]
    public async Task Editar_conserva_una_direccion_antigua_que_no_cumple_el_formato_si_no_se_toca()
    {
        var page = await SavedAsync();
        _store[page.Id].Slug = "info/antigua";

        var result = await Save().HandleAsync(new SavePageCommand(page.Id, Dto(d => d.Slug = "info/antigua")));

        Assert.True(result.IsSuccess, result.Error?.Message);
    }

    [Fact]
    public async Task Editar_conserva_el_orden_y_deja_historial()
    {
        await SavedAsync(Dto(d => d.Slug = "una"));
        var page = await SavedAsync(Dto(d => d.Slug = "otra"));

        var result = await Save().HandleAsync(new SavePageCommand(page.Id, Dto(d => { d.Slug = "otra"; d.Title = "Otro título"; d.Order = 50; })));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(2, _store[page.Id].Order);
        Assert.Equal(2, (await _versions.GetAllAsync(VersionedContent.Pagina, page.Id)).Count);
    }

    [Fact]
    public async Task Cambiar_la_direccion_registra_una_redireccion_301()
    {
        var page = await SavedAsync();

        await Save().HandleAsync(new SavePageCommand(page.Id, Dto(d => d.Slug = "nueva-direccion")));

        _redirects.Verify(r => r.SlugChangedAsync("/info/politicas-de-calidad", "/info/nueva-direccion", It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Una_pagina_fija_no_cambia_de_direccion()
    {
        Fixed("contacto");

        var result = await Save().HandleAsync(new SavePageCommand("f1", Dto(d => d.Slug = "escribenos")));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal("Slug", result.Error.Field);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<InformativePage>()), Times.Never);
    }

    [Theory]
    [InlineData("politica-de-privacidad")]
    [InlineData("politica-de-cookies")]
    public async Task Las_paginas_de_privacidad_y_cookies_no_cambian_de_direccion_ni_se_borran_pero_el_pie_se_elige(string slug)
    {
        Fixed(slug);

        await Assert.ThrowsAsync<Domain.Exceptions.DomainValidationException>(() => Service().DeleteAsync("f1"));
        var moved = await Save().HandleAsync(new SavePageCommand("f1", Dto(d => d.Slug = "otra-direccion")));
        Assert.Equal("Slug", moved.Error!.Field);

        Fixed(slug);
        var saved = await Save().HandleAsync(new SavePageCommand("f1", Dto(d => { d.Slug = slug; d.ShowInFooter = true; })));
        Assert.True(saved.IsSuccess, saved.Error?.Message);
        Assert.True(_store["f1"].ShowInFooter);
    }

    [Fact]
    public async Task Una_pagina_fija_no_sale_en_el_pie_aunque_se_pida()
    {
        Fixed("contacto");

        var result = await Save().HandleAsync(new SavePageCommand("f1", Dto(d => { d.Slug = "contacto"; d.ShowInFooter = true; })));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.False(_store["f1"].ShowInFooter);
    }

    [Fact]
    public async Task Editar_una_pagina_que_no_existe_devuelve_no_encontrado()
    {
        var result = await Save().HandleAsync(new SavePageCommand("nope", Dto()));

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Guardar_sobre_una_version_mas_nueva_devuelve_conflicto_en_UpdatedAt()
    {
        var page = await SavedAsync();
        var opened = _store[page.Id].UpdatedAt;
        _store[page.Id].UpdatedAt = opened.AddMinutes(5);

        var result = await Save().HandleAsync(new SavePageCommand(page.Id, Dto(d => d.Title = "Otro título"), opened));

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("UpdatedAt", result.Error.Field);
        Assert.Equal("Políticas de calidad", _store[page.Id].Title);
    }

    [Fact]
    public async Task La_marca_de_version_se_compara_con_precision_de_milisegundos()
    {
        var page = await SavedAsync();
        var stored = new DateTime(2026, 12, 1, 9, 0, 0, 123, DateTimeKind.Utc);
        _store[page.Id].UpdatedAt = stored;

        var result = await Save().HandleAsync(new SavePageCommand(page.Id, Dto(), stored.AddTicks(4_567)));

        Assert.True(result.IsSuccess, result.Error?.Message);
    }

    [Fact]
    public async Task Guardar_o_borrar_una_pagina_avisa_al_modulo_de_paginas()
    {
        var page = await SavedAsync();
        await Save().HandleAsync(new SavePageCommand(page.Id, Dto(d => d.Title = "Otro título")));
        await Service().DeleteAsync(page.Id);

        _changes.Verify(c => c.Publish(CmsModule.Pages, page.Id, CmsChangeOperation.Created));
        _changes.Verify(c => c.Publish(CmsModule.Pages, page.Id, CmsChangeOperation.Updated));
        _changes.Verify(c => c.Publish(CmsModule.Pages, page.Id, CmsChangeOperation.Deleted));
    }

    [Fact]
    public async Task Abrir_una_pagina_fija_dice_que_es_fija_y_su_ruta_publica()
    {
        Fixed("contacto");

        var result = await new GetPageForEditHandler(Service()).HandleAsync(new GetPageForEditQuery("f1"));

        Assert.True(result.Value.IsFixed);
        Assert.Equal("/contacto", result.Value.PublicPath);
        Assert.Equal(ErrorType.NotFound, (await new GetPageForEditHandler(Service()).HandleAsync(new GetPageForEditQuery("nope"))).Error!.Type);
    }
}
