using System.Text.RegularExpressions;
using Application.Articles;
using Application.Authors;
using Application.Common;
using Application.Configuration;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Redirects;
using Application.Security;
using Application.Services;
using Domain.Entities;
using Microsoft.Extensions.Options;
using Moq;

namespace CasosDeUso.Tests.Articulos;

/// <summary>Reglas de guardado de artículos (cambio <c>fase-7-formularios-blazor</c>, tarea 2).</summary>
public class ArticleSaveRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private const string ImageA = "a00000000000000000000001";
    private const string ImageB = "a00000000000000000000002";
    private const string ImageC = "a00000000000000000000003";

    private readonly Dictionary<string, Article> _store = [];
    private readonly Mock<IArticleRepository> _repo = new();
    private readonly Mock<IImageService> _images = new();
    private readonly InMemoryVersions _versions = new();
    private readonly FixedClock _clock = new(Now);

    public ArticleSaveRulesTests()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync((string id) => _store.GetValueOrDefault(id));
        _repo.Setup(r => r.InsertAsync(It.IsAny<Article>())).Callback((Article a) => _store[a.Id] = a).Returns(Task.CompletedTask);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Article>())).Callback((Article a) => _store[a.Id] = a).Returns(Task.CompletedTask);
        _repo.Setup(r => r.SlugExistsAsync(It.IsAny<string>(), It.IsAny<string?>()))
            .ReturnsAsync((string slug, string? exclude) => _store.Values.Any(a => a.Slug == slug && a.Id != exclude));

        Image(ImageA, "https://cdn.test/a-1200.webp");
        Image(ImageB, "https://cdn.test/b-1200.webp");
        Image(ImageC, "https://cdn.test/c-1200.webp");
    }

    private void Image(string id, string url) =>
        _images.Setup(i => i.GetByIdAsync(id)).ReturnsAsync(new ImageMetadataResponseDto
        {
            Id = id,
            Variants = [new ImageVariantDto { Width = 400, PublicUrl = url.Replace("1200", "400") }, new ImageVariantDto { Width = 1200, PublicUrl = url }]
        });

    private ArticleWriter Writer()
    {
        var html = new Mock<IHtmlSanitizer>();
        html.Setup(h => h.Sanitize(It.IsAny<string?>())).Returns((string? s) => s ?? string.Empty);
        html.Setup(h => h.ToPlainText(It.IsAny<string?>())).Returns((string? s) => Regex.Replace(s ?? string.Empty, "<[^>]+>", string.Empty));
        return new ArticleWriter(
            _repo.Object, Mock.Of<ICategoryRepository>(), Mock.Of<IAuthorRepository>(),
            new ContentBodySanitizer(html.Object, Options.Create(new ContentSecurityOptions())), images: _images.Object);
    }

    private CreateArticleHandler Create(ICurrentActor? actor = null) =>
        new(_repo.Object, Writer(), Mock.Of<IDomainEventPublisher>(), actor ?? FakeActor.System, Mock.Of<IAuditTrail>(), FakeHistory.Create(_versions), _clock);

    // Con el decorador que traduce las excepciones de negocio, como en la aplicación.
    private ICommandHandler<UpdateArticleCommand, ArticleResponseDto> Update(ICurrentActor? actor = null) =>
        new DomainExceptionCommandDecorator<UpdateArticleCommand, ArticleResponseDto>(
            new UpdateArticleHandler(_repo.Object, Writer(), Mock.Of<IDomainEventPublisher>(), Mock.Of<IRedirectRegistrar>(),
                actor ?? FakeActor.System, Mock.Of<IAuditTrail>(), FakeHistory.Create(_versions), _clock));

    private static ArticleDto Dto(Action<ArticleDto>? change = null)
    {
        var dto = new ArticleDto
        {
            Title = "Baterías para autoconsumo",
            Slug = "baterias-para-autoconsumo",
            Summary = "Resumen de prueba suficientemente largo.",
            Author = "Redacción",
            Blocks = [new ContentParagraphBlockDto { Text = "Texto del artículo." }]
        };
        change?.Invoke(dto);
        return dto;
    }

    private async Task<string> SavedAsync(ArticleDto? dto = null)
    {
        var created = await Create().HandleAsync(new CreateArticleCommand(dto ?? Dto()));
        Assert.True(created.IsSuccess, created.Error?.Message);
        return created.Value.Id;
    }

    private static ContentImageBlockDto Photo(string imageId, string url) =>
        new() { ImageId = imageId, Url = url, Alt = "Foto del tejado" };

    // ─── Límites y dirección ───────────────────────────────────────────────

    [Theory]
    [InlineData("Hola", "Title")]
    [InlineData("", "Title")]
    public async Task Crear_rechaza_un_titulo_fuera_de_limites(string title, string field)
    {
        var result = await Create().HandleAsync(new CreateArticleCommand(Dto(d => d.Title = title)));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(field, result.Error.Field);
        Assert.Empty(_store);
    }

    [Fact]
    public async Task Crear_rechaza_un_titulo_de_mas_de_250_caracteres()
    {
        var result = await Create().HandleAsync(new CreateArticleCommand(Dto(d => d.Title = new string('a', 251))));

        Assert.Equal("Title", result.Error!.Field);
        Assert.Contains("250", result.Error.Message);
    }

    [Theory]
    [InlineData("Corto")]
    [InlineData("Un resumen que se pasa de largo. ")]
    public async Task Crear_rechaza_un_resumen_fuera_de_limites(string summary)
    {
        var text = summary.StartsWith("Un resumen") ? string.Concat(Enumerable.Repeat(summary, 20)) : summary;

        var result = await Create().HandleAsync(new CreateArticleCommand(Dto(d => d.Summary = text)));

        Assert.Equal("Summary", result.Error!.Field);
    }

    [Theory]
    [InlineData("energía solar")]
    [InlineData("Energia-Solar")]
    [InlineData("energia/solar")]
    [InlineData("energia--solar")]
    [InlineData("-energia")]
    public async Task Crear_rechaza_una_direccion_con_espacios_mayusculas_barras_o_guiones_sobrantes(string slug)
    {
        var result = await Create().HandleAsync(new CreateArticleCommand(Dto(d => d.Slug = slug)));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal("Slug", result.Error.Field);
        Assert.Empty(_store);
    }

    [Fact]
    public async Task Crear_con_IA_no_aplica_los_limites_de_las_personas()
    {
        var dto = Dto(d => { d.Title = "IA"; d.Summary = "Corto"; d.Slug = "Con Mayúsculas"; });

        var result = await Create().HandleAsync(new CreateArticleCommand(dto, new AiProposal(null, false)));

        Assert.True(result.IsSuccess, result.Error?.Message);
    }

    [Fact]
    public async Task Editar_conserva_una_direccion_antigua_que_no_cumple_el_formato_si_no_se_toca()
    {
        var id = await SavedAsync();
        _store[id].Slug = "energia/solar-2024";

        var result = await Update().HandleAsync(new UpdateArticleCommand(id, Dto(d => d.Slug = "energia/solar-2024")));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal("energia/solar-2024", _store[id].Slug);
    }

    [Fact]
    public async Task Editar_rechaza_una_direccion_nueva_que_no_cumple_el_formato()
    {
        var id = await SavedAsync();

        var result = await Update().HandleAsync(new UpdateArticleCommand(id, Dto(d => d.Slug = "Otra dirección")));

        Assert.Equal("Slug", result.Error!.Field);
        Assert.Equal("baterias-para-autoconsumo", _store[id].Slug);
    }

    [Fact]
    public async Task Editar_solo_exige_el_limite_a_lo_que_cambia()
    {
        var id = await SavedAsync();
        _store[id].Summary = "Resumen antiguo"; // 15 caracteres: hoy no se aceptaría

        var unchanged = await Update().HandleAsync(new UpdateArticleCommand(id, Dto(d => d.Summary = "Resumen antiguo")));
        var changed = await Update().HandleAsync(new UpdateArticleCommand(id, Dto(d => d.Summary = "Otro resumen corto")));

        Assert.True(unchanged.IsSuccess, unchanged.Error?.Message);
        Assert.Equal("Summary", changed.Error!.Field);
    }

    [Fact]
    public async Task Restaurar_una_version_no_aplica_los_limites_de_hoy()
    {
        var id = await SavedAsync();

        var result = await Update().HandleAsync(new UpdateArticleCommand(
            id, Dto(d => { d.Title = "Hola"; d.Summary = "Corto"; d.Slug = "Vieja Dirección"; }), new VersionToRestore(1, false)));

        Assert.True(result.IsSuccess, result.Error?.Message);
    }

    // ─── Imágenes y portada ────────────────────────────────────────────────

    [Fact]
    public async Task ImageIds_sale_del_cuerpo_y_de_la_portada_y_no_del_DTO()
    {
        var id = await SavedAsync(Dto(d =>
        {
            d.ImageIds = [ImageC];
            d.CoverImageId = ImageA;
            d.Blocks = [Photo(ImageB, "/uploads/b.webp"), new ContentParagraphBlockDto { Text = "Texto." }];
        }));

        Assert.Equal([ImageB, ImageA], _store[id].ImageIds);
    }

    [Fact]
    public async Task Quitar_una_imagen_del_cuerpo_la_saca_de_ImageIds_y_el_orden_del_cuerpo_se_conserva()
    {
        var id = await SavedAsync(Dto(d => d.Blocks = [Photo(ImageB, "/uploads/b.webp"), Photo(ImageA, "/uploads/a.webp")]));
        Assert.Equal([ImageB, ImageA], _store[id].ImageIds);

        var result = await Update().HandleAsync(new UpdateArticleCommand(id, Dto(d => d.Blocks = [Photo(ImageA, "/uploads/a.webp")])));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal([ImageA], _store[id].ImageIds);
    }

    [Fact]
    public async Task Abrir_y_guardar_sin_tocar_deja_las_imagenes_y_la_portada_como_estaban()
    {
        var id = await SavedAsync(Dto(d =>
        {
            d.CoverImageId = ImageA;
            d.CoverImageUrl = "https://cdn.test/a-1200.webp";
            d.Blocks = [Photo(ImageB, "/uploads/b.webp")];
        }));
        var before = _store[id];
        var (cover, url, images) = (before.CoverImageId, before.CoverImageUrl, before.ImageIds.ToList());

        var result = await Update().HandleAsync(new UpdateArticleCommand(
            id, Application.Mappers.ArticleMapper.ToEditDto(Application.Mappers.ArticleMapper.ToDto(before)), ExpectedUpdatedAt: before.UpdatedAt));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal((cover, url), (_store[id].CoverImageId, _store[id].CoverImageUrl));
        Assert.Equal(images, _store[id].ImageIds);
    }

    [Fact]
    public async Task Una_URL_de_portada_de_otra_imagen_deja_vacio_el_id()
    {
        var id = await SavedAsync(Dto(d => { d.CoverImageId = ImageA; d.CoverImageUrl = "https://cdn.test/b-1200.webp"; }));

        Assert.Null(_store[id].CoverImageId);
        Assert.Equal("https://cdn.test/b-1200.webp", _store[id].CoverImageUrl);
        Assert.DoesNotContain(ImageA, _store[id].ImageIds);
    }

    [Fact]
    public async Task Una_URL_externa_con_id_de_biblioteca_deja_vacio_el_id()
    {
        var id = await SavedAsync(Dto(d => { d.CoverImageId = ImageA; d.CoverImageUrl = "https://otro.test/foto.jpg"; }));

        Assert.Null(_store[id].CoverImageId);
    }

    [Theory]
    [InlineData("https://cdn.test/a-400.webp")]
    [InlineData("https://CDN.test/a-1200.webp")]
    public async Task Cualquier_variante_de_la_imagen_vale_como_URL_de_portada(string url)
    {
        var id = await SavedAsync(Dto(d => { d.CoverImageId = ImageA; d.CoverImageUrl = url; }));

        Assert.Equal(ImageA, _store[id].CoverImageId);
    }

    [Fact]
    public async Task Una_portada_de_la_biblioteca_sin_URL_no_fija_ninguna_URL()
    {
        var id = await SavedAsync(Dto(d => d.CoverImageId = ImageA));
        var result = await Update().HandleAsync(new UpdateArticleCommand(
            id, Application.Mappers.ArticleMapper.ToEditDto(_store[id])));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(ImageA, _store[id].CoverImageId);
        Assert.Null(_store[id].CoverImageUrl);
    }

    // ─── Edición simultánea ────────────────────────────────────────────────

    [Fact]
    public async Task Guardar_sobre_una_version_mas_nueva_devuelve_conflicto_en_UpdatedAt()
    {
        var id = await SavedAsync();
        var opened = _store[id].UpdatedAt;
        _store[id].UpdatedAt = opened.AddMinutes(5); // alguien guardó después

        var result = await Update().HandleAsync(new UpdateArticleCommand(id, Dto(d => d.Title = "Un título nuevo"), ExpectedUpdatedAt: opened));

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("UpdatedAt", result.Error.Field);
        Assert.Equal("Baterías para autoconsumo", _store[id].Title);
    }

    [Fact]
    public async Task El_conflicto_de_version_se_distingue_del_de_direccion_repetida()
    {
        await SavedAsync(Dto(d => d.Slug = "ya-existe"));
        var id = await SavedAsync();
        var stale = _store[id].UpdatedAt.AddMinutes(-1);

        var duplicate = await Update().HandleAsync(new UpdateArticleCommand(id, Dto(d => d.Slug = "ya-existe")));
        var outdated = await Update().HandleAsync(new UpdateArticleCommand(id, Dto(), ExpectedUpdatedAt: stale));

        Assert.Equal(ErrorType.Conflict, duplicate.Error!.Type);
        Assert.Equal(ErrorType.Conflict, outdated.Error!.Type);
        Assert.Equal("Slug", duplicate.Error.Field);
        Assert.Equal("UpdatedAt", outdated.Error.Field);
        Assert.NotEqual(duplicate.Error.Message, outdated.Error.Message);
    }

    [Fact]
    public async Task La_marca_de_version_se_compara_con_precision_de_milisegundos()
    {
        var id = await SavedAsync();
        var stored = new DateTime(2026, 12, 1, 9, 0, 0, 123, DateTimeKind.Utc);
        _store[id].UpdatedAt = stored; // MongoDB guarda hasta el milisegundo

        var sameMillisecond = await Update().HandleAsync(
            new UpdateArticleCommand(id, Dto(), ExpectedUpdatedAt: stored.AddTicks(4_567)));
        _store[id].UpdatedAt = stored;
        var nextMillisecond = await Update().HandleAsync(
            new UpdateArticleCommand(id, Dto(), ExpectedUpdatedAt: stored.AddMilliseconds(1)));

        Assert.True(sameMillisecond.IsSuccess, sameMillisecond.Error?.Message);
        Assert.Equal(ErrorType.Conflict, nextMillisecond.Error!.Type);
    }

    [Fact]
    public async Task Sin_marca_de_version_se_guarda_encima_como_hasta_ahora()
    {
        var id = await SavedAsync();
        _store[id].UpdatedAt = _store[id].UpdatedAt.AddHours(1);

        var result = await Update().HandleAsync(new UpdateArticleCommand(id, Dto(d => d.Title = "Un título nuevo")));

        Assert.True(result.IsSuccess, result.Error?.Message);
    }

    // ─── Aprobación y reescritura ──────────────────────────────────────────

    private ApproveArticleHandler Approve(string reviewer = "revisora") => new(
        _repo.Object, new FakeActor(Actor.User("b00000000000000000000003", reviewer, AdminRole.Revisor)),
        Mock.Of<IDomainEventPublisher>(), Mock.Of<IAuditTrail>(), FakeHistory.Create(_versions), _clock);

    private async Task<string> InReviewAsync()
    {
        var created = await Create().HandleAsync(new CreateArticleCommand(Dto(), new AiProposal(null, true)));
        return created.Value.Id;
    }

    [Fact]
    public async Task Aprobar_sin_decision_no_publica_y_pide_elegir()
    {
        var id = await InReviewAsync();

        var result = await Approve().HandleAsync(new ApproveArticleCommand(id, null));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal("Decision", result.Error.Field);
        Assert.Equal(ArticleStatus.EnRevision, _store[id].Status);
        Assert.Null(_store[id].ReviewedAt);
    }

    [Fact]
    public async Task Aprobar_con_una_decision_que_no_existe_no_publica()
    {
        var id = await InReviewAsync();

        var result = await Approve().HandleAsync(new ApproveArticleCommand(id, (ApprovalDecision)99));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(ArticleStatus.EnRevision, _store[id].Status);
    }

    [Fact]
    public async Task Quien_revisa_es_quien_ejecuta_la_aprobacion()
    {
        var id = await InReviewAsync();

        var result = await Approve("lucia").HandleAsync(new ApproveArticleCommand(id, ApprovalDecision.Publish));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal("lucia", _store[id].ReviewedBy);
    }

    [Fact]
    public async Task Reescribir_con_IA_un_articulo_que_no_se_puede_editar_se_rechaza_sin_llamar_a_la_IA()
    {
        var id = await SavedAsync(); // creado por el sistema: un autor no puede abrirlo
        _store[id].CreatedById = "b00000000000000000000009";
        var rewriter = new Mock<IAiArticleRewriter>();
        var articles = new Mock<IArticleService>();
        articles.Setup(a => a.GetByIdAsync(id)).ReturnsAsync(Application.Mappers.ArticleMapper.ToDto(_store[id]));
        var handler = new RewriteArticleWithAiHandler(
            articles.Object, Mock.Of<IAutomationService>(), rewriter.Object,
            Mock.Of<ICommandHandler<CreateArticleCommand, ArticleResponseDto>>(), FakeActor.User(AdminRole.Autor), _clock);

        var result = await handler.HandleAsync(new RewriteArticleWithAiCommand(id));

        Assert.Equal(ErrorType.Forbidden, result.Error!.Type);
        rewriter.VerifyNoOtherCalls();
    }
}
