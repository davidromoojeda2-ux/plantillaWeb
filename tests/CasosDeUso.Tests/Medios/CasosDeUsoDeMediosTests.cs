using System.Reflection;
using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Application.Media;
using Application.Realtime;
using Application.Security;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.Exceptions;
using Domain.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CasosDeUso.Tests.Medios;

/// <summary>Casos de uso de la biblioteca de medios (cambio <c>fase-7-biblioteca-medios</c>).</summary>
public class CasosDeUsoDeMediosTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);
    private const string ImageId = "a1b2c3d4e5f6a1b2c3d4e5f6";
    private const string OtherId = "b1b2c3d4e5f6a1b2c3d4e5f6";
    private const string DocumentId = "d1b2c3d4e5f6a1b2c3d4e5f6";

    private readonly Mock<IImageMetadataRepository> _images = new();
    private readonly Mock<IDocumentRepository> _documents = new();
    private readonly Mock<IArticleRepository> _articles = new();
    private readonly Mock<IMediaUsageSource> _usage = new();
    private readonly Mock<IImageService> _imageFiles = new();
    private readonly Mock<IDocumentService> _documentFiles = new();
    private readonly Mock<IAuditTrail> _audit = new();
    private readonly Mock<ICmsChangePublisher> _changes = new();
    private readonly List<string> _calls = [];
    private readonly List<ImageMetadata> _imageStore = [];
    private readonly List<DocumentMetadata> _documentStore = [];
    private MediaUsageData _data = new([], [], [], []);

    public CasosDeUsoDeMediosTests()
    {
        _images.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync((string id) => _imageStore.FirstOrDefault(i => i.Id == id));
        _images.Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync((IEnumerable<string> ids) => _imageStore.Where(i => ids.Contains(i.Id)).ToList());
        _images.Setup(r => r.ListAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => [.. _imageStore]);
        _images.Setup(r => r.DeleteAsync(It.IsAny<string>())).Callback((string id) => _calls.Add("metadatos")).Returns(Task.CompletedTask);
        _documents.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync((string id) => _documentStore.FirstOrDefault(d => d.Id == id));
        _documents.Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync((IEnumerable<string> ids) => _documentStore.Where(d => ids.Contains(d.Id)).ToList());
        _documents.Setup(r => r.ListAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => [.. _documentStore]);
        _documents.Setup(r => r.DeleteAsync(It.IsAny<string>())).Callback((string id) => _calls.Add("metadatos")).Returns(Task.CompletedTask);
        _articles.Setup(r => r.RemoveImageReferenceAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => _calls.Add("pull")).Returns(Task.CompletedTask);
        _articles.Setup(r => r.RemoveDocumentReferenceAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => _calls.Add("pull")).Returns(Task.CompletedTask);
        _usage.Setup(s => s.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => _data);
        _imageFiles.Setup(s => s.DeleteFilesAsync(It.IsAny<ImageMetadata>(), It.IsAny<CancellationToken>()))
            .Callback(() => _calls.Add("archivos")).Returns(Task.CompletedTask);
        _documentFiles.Setup(s => s.DeleteFileAsync(It.IsAny<DocumentMetadata>(), It.IsAny<CancellationToken>()))
            .Callback(() => _calls.Add("archivos")).Returns(Task.CompletedTask);
    }

    private ImageMetadata StoredImage(string id = ImageId, string name = "foto.jpg", string alt = "Paneles en un tejado", string[]? tags = null)
    {
        var image = new ImageMetadata
        {
            Id = id, OriginalFileName = name, Alt = alt, Tags = [.. tags ?? []], UploadedAt = Now,
            Variants = [new ImageVariant { Width = 400, Key = $"images/2025/03/{name.Replace('.', '-')}-aa11bb22-400.webp", PublicUrl = $"/uploads/images/2025/03/{name.Replace('.', '-')}-aa11bb22-400.webp" }]
        };
        _imageStore.Add(image);
        return image;
    }

    private DocumentMetadata StoredDocument(string id = DocumentId, string name = "Guía", bool isPublic = false, string[]? tags = null)
    {
        var document = new DocumentMetadata
        {
            Id = id, DisplayName = name, OriginalFileName = "guia.pdf", Extension = ".pdf", IsPublic = isPublic, Tags = [.. tags ?? []], Storage = "local", Key = "documents/g.pdf"
        };
        _documentStore.Add(document);
        return document;
    }

    private void UsedByArticleCover(ImageMetadata image, string status = "Publicado") =>
        _data = new MediaUsageData(
            [new ArticleUsageRow("art1", "Guía solar", status, null, image.Variants[0].PublicUrl, [], [])], [], [], []);

    private Task<Result<ImageMetadataResponseDto>> UpdateImage(UpdateImageDetailsCommand command) =>
        new DomainExceptionCommandDecorator<UpdateImageDetailsCommand, ImageMetadataResponseDto>(
            new UpdateImageDetailsHandler(_images.Object, _audit.Object, new FixedClock(Now), _changes.Object)).HandleAsync(command);

    private Task<Result<IReadOnlyList<MediaDeleteResult>>> Delete(MediaKind kind, params string[] ids) =>
        new DeleteMediaHandler(_images.Object, _documents.Object, _articles.Object, _usage.Object, _imageFiles.Object,
            _documentFiles.Object, _audit.Object, NullLogger<DeleteMediaHandler>.Instance, _changes.Object)
            .HandleAsync(new DeleteMediaCommand(kind, ids));

    // ─── Editar imagen ───────────────────────────────────────────────────────

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("foto.jpg")]
    [InlineData("foto")]
    [InlineData("Foto")]
    public async Task Guardar_una_imagen_sin_texto_alternativo_o_con_el_nombre_del_archivo_se_rechaza_y_se_explica(string alt)
    {
        StoredImage();

        var result = await UpdateImage(new UpdateImageDetailsCommand(ImageId, "foto.jpg", alt, [], null));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal("Alt", result.Error.Field);
        Assert.Contains("texto alternativo", result.Error.Message);
        _images.Verify(r => r.UpdateDetailsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(),
            It.IsAny<FocalPoint?>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Cambiar_el_nombre_no_deja_pasar_el_nombre_viejo_como_texto_alternativo()
    {
        StoredImage(name: "foto.jpg");

        var result = await UpdateImage(new UpdateImageDetailsCommand(ImageId, "portada.jpg", "foto", [], null));

        Assert.Equal("Alt", result.Error!.Field);
    }

    [Fact]
    public async Task El_nombre_con_el_que_se_subio_una_imagen_ya_renombrada_no_vale_como_texto_alternativo()
    {
        StoredImage(name: "placas-tejado.jpg").Variants[0].Key = "images/2025/03/img_2034-ab12cd34-400.webp";

        var result = await UpdateImage(new UpdateImageDetailsCommand(ImageId, "placas-tejado.jpg", "IMG_2034", [], null));

        Assert.Equal("Alt", result.Error!.Field);
    }

    [Fact]
    public async Task Editar_guarda_etiquetas_normalizadas_punto_focal_aviso_de_cambios_y_auditoria()
    {
        StoredImage();

        var result = await UpdateImage(new UpdateImageDetailsCommand(
            ImageId, "foto-nueva", "  Paneles solares en un tejado  ", [" Solar ", "TEJADO", "solar"], new FocalPoint(30, 20)));

        Assert.True(result.IsSuccess, result.Error?.Message);
        _images.Verify(r => r.UpdateDetailsAsync(
            ImageId, "foto-nueva.jpg", "Paneles solares en un tejado", It.Is<IReadOnlyList<string>>(t => t.SequenceEqual(new[] { "solar", "tejado" })),
            new FocalPoint(30, 20), Now, It.IsAny<CancellationToken>()), Times.Once);
        _changes.Verify(c => c.Publish(CmsModule.Media, ImageId, CmsChangeOperation.Updated), Times.Once);
        _audit.Verify(a => a.RecordAsync(AuditAction.ImageEdited, ImageId, "foto-nueva.jpg", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Un_punto_focal_fuera_de_rango_se_rechaza()
    {
        StoredImage();

        var result = await UpdateImage(new UpdateImageDetailsCommand(ImageId, "foto.jpg", "Un texto descriptivo", [], new FocalPoint(120, 20)));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }

    [Fact]
    public async Task Renombrar_a_un_nombre_que_ya_existe_es_un_conflicto()
    {
        StoredImage();
        _images.Setup(r => r.ExistsByNameAsync("otra.jpg", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await UpdateImage(new UpdateImageDetailsCommand(ImageId, "otra.jpg", "Un texto descriptivo", [], null));

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
    }

    [Fact]
    public async Task Editar_una_imagen_que_no_existe_es_un_404() =>
        Assert.Equal(ErrorType.NotFound, (await UpdateImage(new UpdateImageDetailsCommand(ImageId, "a.jpg", "Texto", [], null))).Error!.Type);

    // ─── Editar documento ────────────────────────────────────────────────────

    [Fact]
    public async Task Cambiar_la_visibilidad_de_un_documento_se_audita_y_avisa()
    {
        StoredDocument(isPublic: false);
        var handler = new UpdateDocumentDetailsHandler(_documents.Object, _audit.Object, new FixedClock(Now), _changes.Object);

        var result = await handler.HandleAsync(new UpdateDocumentDetailsCommand(DocumentId, "Guía rápida", "  ", true));

        Assert.True(result.IsSuccess, result.Error?.Message);
        _documents.Verify(r => r.UpdateDetailsAsync(DocumentId, "Guía rápida", null, true, null, Now, It.IsAny<CancellationToken>()), Times.Once);
        _audit.Verify(a => a.RecordAsync(AuditAction.DocumentEdited, DocumentId, "Guía rápida: ahora es público", It.IsAny<CancellationToken>()), Times.Once);
        _changes.Verify(c => c.Publish(CmsModule.Media, DocumentId, CmsChangeOperation.Updated), Times.Once);
    }

    [Fact]
    public async Task Un_nombre_visible_con_barra_se_guarda_entero()
    {
        StoredDocument();
        var handler = new UpdateDocumentDetailsHandler(_documents.Object, _audit.Object, new FixedClock(Now), _changes.Object);

        var result = await handler.HandleAsync(new UpdateDocumentDetailsCommand(DocumentId, "RD 244/2019", null, false));

        Assert.True(result.IsSuccess, result.Error?.Message);
        _documents.Verify(r => r.UpdateDetailsAsync(DocumentId, "RD 244/2019", null, false, null, Now, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("/")]
    [InlineData("../")]
    public async Task Un_nombre_visible_vacio_se_rechaza_en_el_campo_del_nombre(string name)
    {
        StoredDocument();
        var handler = new UpdateDocumentDetailsHandler(_documents.Object, _audit.Object, new FixedClock(Now), _changes.Object);

        var result = await handler.HandleAsync(new UpdateDocumentDetailsCommand(DocumentId, name, null, false));

        Assert.Equal("DisplayName", result.Error!.Field);
        _documents.Verify(r => r.UpdateDetailsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Una_descripcion_de_mas_de_1000_caracteres_se_rechaza()
    {
        StoredDocument();
        var handler = new UpdateDocumentDetailsHandler(_documents.Object, _audit.Object, new FixedClock(Now), _changes.Object);

        var result = await handler.HandleAsync(new UpdateDocumentDetailsCommand(DocumentId, "Guía", new string('a', 1001), false));

        Assert.Equal("Description", result.Error!.Field);
    }

    // ─── Etiquetar ───────────────────────────────────────────────────────────

    private TagMediaHandler Tagger() => new(_images.Object, _documents.Object, _audit.Object, new FixedClock(Now), _changes.Object);

    [Fact]
    public async Task Etiquetar_en_lote_añade_quita_y_solo_toca_lo_que_cambia()
    {
        StoredImage(ImageId, "a.jpg", tags: ["viejo", "solar"]);
        StoredImage(OtherId, "b.jpg", tags: ["solar"]);

        var result = await Tagger().HandleAsync(new TagMediaCommand(MediaKind.Image, [ImageId, OtherId], ["Solar", "tejado"], ["viejo"]));

        Assert.Equal(2, result.Value);
        _images.Verify(r => r.UpdateTagsAsync(ImageId, It.Is<IReadOnlyList<string>>(t => t.SequenceEqual(new[] { "solar", "tejado" })), Now, It.IsAny<CancellationToken>()));
        _images.Verify(r => r.UpdateTagsAsync(OtherId, It.Is<IReadOnlyList<string>>(t => t.SequenceEqual(new[] { "solar", "tejado" })), Now, It.IsAny<CancellationToken>()));
        _audit.Verify(a => a.RecordAsync(AuditAction.MediaTagged, null, "2 imágenes: +solar +tejado -viejo", It.IsAny<CancellationToken>()));
        _changes.Verify(c => c.Publish(CmsModule.Media, null, CmsChangeOperation.Updated), Times.Once);
    }

    [Fact]
    public async Task Etiquetar_lo_que_ya_tiene_la_etiqueta_no_cambia_nada_ni_audita()
    {
        StoredDocument(tags: ["guía"]);

        var result = await Tagger().HandleAsync(new TagMediaCommand(MediaKind.Document, [DocumentId], ["guía"], []));

        Assert.Equal(0, result.Value);
        _documents.Verify(r => r.UpdateTagsAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
        _audit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Si_un_medio_pasaria_de_20_etiquetas_no_se_guarda_ninguno()
    {
        StoredImage(ImageId, "a.jpg", tags: [.. Enumerable.Range(1, 20).Select(i => $"e{i}")]);
        StoredImage(OtherId, "b.jpg");
        var tagging = new DomainExceptionCommandDecorator<TagMediaCommand, int>(Tagger());

        var result = await tagging.HandleAsync(new TagMediaCommand(MediaKind.Image, [OtherId, ImageId], ["nueva"], []));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        _images.Verify(r => r.UpdateTagsAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ─── Borrar ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Una_imagen_en_un_articulo_no_se_borra_y_se_dice_donde_esta()
    {
        UsedByArticleCover(StoredImage());

        var result = await Delete(MediaKind.Image, ImageId);

        var item = Assert.Single(result.Value);
        Assert.Equal(MediaDeleteStatus.InUse, item.Status);
        Assert.Equal("el artículo «Guía solar» (portada)", MediaUseText.Describe(item.Uses));
        Assert.Empty(_calls);
        _audit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Una_imagen_libre_se_borra_en_el_orden_seguro_uso_pull_metadatos_y_archivos()
    {
        StoredImage();

        var result = await Delete(MediaKind.Image, ImageId);

        Assert.True(Assert.Single(result.Value).Deleted);
        Assert.Equal(["pull", "metadatos", "archivos"], _calls);
        _audit.Verify(a => a.RecordAsync(AuditAction.ImageDeleted, ImageId, "foto.jpg", It.IsAny<CancellationToken>()), Times.Once);
        _changes.Verify(c => c.Publish(CmsModule.Media, null, CmsChangeOperation.Deleted), Times.Once);
    }

    [Fact]
    public async Task El_borrado_masivo_borra_las_libres_e_informa_de_las_demas_una_por_una()
    {
        var used = StoredImage(ImageId, "usada.jpg");
        StoredImage(OtherId, "libre.jpg");
        UsedByArticleCover(used);

        var result = await Delete(MediaKind.Image, ImageId, OtherId, "c1b2c3d4e5f6a1b2c3d4e5f6", "no-es-un-id");

        Assert.Equal(
            [MediaDeleteStatus.InUse, MediaDeleteStatus.Deleted, MediaDeleteStatus.NotFound, MediaDeleteStatus.NotFound],
            result.Value.Select(r => r.Status));
        _images.Verify(r => r.DeleteAsync(OtherId), Times.Once);
        _images.Verify(r => r.DeleteAsync(ImageId), Times.Never);
    }

    [Fact]
    public async Task Si_falla_el_borrado_de_un_archivo_el_resultado_es_el_mismo_y_los_metadatos_ya_no_estan()
    {
        StoredImage();
        _imageFiles.Setup(s => s.DeleteFilesAsync(It.IsAny<ImageMetadata>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("R2 no responde"));

        var result = await Delete(MediaKind.Image, ImageId);

        Assert.True(Assert.Single(result.Value).Deleted);
        _images.Verify(r => r.DeleteAsync(ImageId), Times.Once);
    }

    [Fact]
    public async Task Un_documento_enlazado_desde_una_pagina_no_se_borra()
    {
        StoredDocument();
        var block = new ContentParagraphBlock { Text = RichText.Create($"<a href=\"/documentos/descargar/{DocumentId}/guia\">Guía</a>", "Guía") };
        _data = new MediaUsageData([], [new PageUsageRow("p1", "Recursos", [block])], [], []);

        var item = Assert.Single((await Delete(MediaKind.Document, DocumentId)).Value);

        Assert.Equal(MediaDeleteStatus.InUse, item.Status);
        Assert.Equal("la página «Recursos» (enlace)", MediaUseText.Describe(item.Uses));
        Assert.Empty(_calls);
    }

    [Fact]
    public async Task Un_documento_libre_se_borra_en_el_orden_seguro()
    {
        StoredDocument();

        var item = Assert.Single((await Delete(MediaKind.Document, DocumentId)).Value);

        Assert.True(item.Deleted);
        Assert.Equal(["pull", "metadatos", "archivos"], _calls);
        _audit.Verify(a => a.RecordAsync(AuditAction.DocumentDeleted, DocumentId, "Guía", It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── Biblioteca ──────────────────────────────────────────────────────────

    private GetImageLibraryHandler ImageLibrary() => new(_images.Object, _usage.Object);

    [Fact]
    public async Task La_biblioteca_filtra_por_etiqueta_uso_y_falta_de_texto_alternativo()
    {
        var used = StoredImage(ImageId, "usada.jpg", tags: ["solar"]);
        StoredImage(OtherId, "libre.jpg", alt: "libre", tags: ["baterías"]);
        UsedByArticleCover(used);

        async Task<string[]> Ids(ImageLibraryFilter filter) =>
            [.. (await ImageLibrary().HandleAsync(new GetImageLibraryQuery(filter))).Value.Items.Select(i => i.Image.Id)];

        Assert.Equal([ImageId], await Ids(new ImageLibraryFilter(Tag: " Solar ")));
        Assert.Equal([ImageId], await Ids(new ImageLibraryFilter(Usage: MediaUsageFilter.Used)));
        Assert.Equal([OtherId], await Ids(new ImageLibraryFilter(Usage: MediaUsageFilter.Unused)));
        Assert.Equal([OtherId], await Ids(new ImageLibraryFilter(MissingAlt: true)));
        Assert.Equal([ImageId, OtherId], await Ids(new ImageLibraryFilter()));
        Assert.Equal([OtherId], await Ids(new ImageLibraryFilter(Text: "LIBRE")));
    }

    [Fact]
    public async Task Una_imagen_renombrada_con_el_texto_del_nombre_antiguo_sale_en_sin_texto_alternativo()
    {
        var renamed = StoredImage(ImageId, "placas-tejado.jpg", alt: "foto");
        renamed.Variants[0].Key = "images/2025/03/foto-aa11bb22-400.webp";
        StoredImage(OtherId, "otra.jpg", alt: "Placas sobre un tejado");

        var page = (await ImageLibrary().HandleAsync(new GetImageLibraryQuery(new ImageLibraryFilter(MissingAlt: true)))).Value;

        Assert.Equal(ImageId, Assert.Single(page.Items).Image.Id);
        Assert.True(page.Items[0].MissingAlt);
    }

    [Fact]
    public async Task La_biblioteca_pagina_de_24_en_24_y_ofrece_las_etiquetas_que_existen()
    {
        foreach (var i in Enumerable.Range(1, 30)) StoredImage($"{i:x24}", $"foto{i}.jpg", tags: [i == 1 ? "primera" : "otra"]);

        var page2 = (await ImageLibrary().HandleAsync(new GetImageLibraryQuery(new ImageLibraryFilter(), 2))).Value;

        Assert.Equal((30, 6, 2, 24), (page2.Total, page2.Items.Count, page2.Page, page2.PageSize));
        Assert.Equal(["otra", "primera"], page2.Tags);
    }

    [Fact]
    public async Task El_selector_encuentra_una_imagen_por_el_titulo_del_articulo_que_la_usa()
    {
        UsedByArticleCover(StoredImage());
        StoredImage(OtherId, "otra.jpg");

        var found = (await new SearchImagesHandler(_images.Object, _usage.Object).HandleAsync(new SearchImagesQuery("guía solar"))).Value;

        Assert.Equal(ImageId, Assert.Single(found).Image.Id);
    }

    [Fact]
    public async Task La_biblioteca_de_documentos_filtra_por_visibilidad_y_extension()
    {
        StoredDocument(DocumentId, "Pública", isPublic: true);
        StoredDocument(OtherId, "Privada", isPublic: false);
        var library = new GetDocumentLibraryHandler(_documents.Object, _usage.Object);

        var publicOnes = (await library.HandleAsync(new GetDocumentLibraryQuery(new DocumentLibraryFilter(IsPublic: true)))).Value;
        var pdfs = (await library.HandleAsync(new GetDocumentLibraryQuery(new DocumentLibraryFilter(Extension: "PDF")))).Value;

        Assert.Equal(DocumentId, Assert.Single(publicOnes.Items).Document.Id);
        Assert.Equal(2, pdfs.Total);
    }

    [Fact]
    public async Task El_uso_historico_se_cuenta_aparte_y_no_impide_borrar()
    {
        var image = StoredImage();
        _usage.Setup(s => s.CountVersionsAsync(It.IsAny<IReadOnlyCollection<MediaTarget>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, int> { [ImageId] = 3 });

        var detail = (await new GetMediaUsageHandler(_images.Object, _documents.Object, _usage.Object)
            .HandleAsync(new GetMediaUsageQuery(MediaKind.Image, image.Id))).Value;
        var deleted = Assert.Single((await Delete(MediaKind.Image, ImageId)).Value);

        Assert.Equal((0, 3), (detail.Uses.Count, detail.HistoricalVersions));
        Assert.True(deleted.Deleted);
    }

    [Fact]
    public async Task Un_medio_en_uso_no_cuenta_versiones_del_historial()
    {
        UsedByArticleCover(StoredImage());

        var detail = (await new GetMediaUsageHandler(_images.Object, _documents.Object, _usage.Object)
            .HandleAsync(new GetMediaUsageQuery(MediaKind.Image, ImageId))).Value;

        Assert.Equal((1, 0), (detail.Uses.Count, detail.HistoricalVersions));
        _usage.Verify(s => s.CountVersionsAsync(It.IsAny<IReadOnlyCollection<MediaTarget>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private GetMediaInHistoryCountHandler HistoryCount() => new(_images.Object, _documents.Object, _usage.Object);

    [Fact]
    public async Task Antes_de_borrar_en_lote_se_cuenta_cuantos_aparecen_en_versiones_antiguas_con_una_sola_lectura()
    {
        StoredImage(ImageId, "a.jpg");
        StoredImage(OtherId, "b.jpg");
        StoredImage("c1b2c3d4e5f6a1b2c3d4e5f6", "c.jpg");
        IReadOnlyCollection<MediaTarget>? asked = null;
        _usage.Setup(s => s.CountVersionsAsync(It.IsAny<IReadOnlyCollection<MediaTarget>>(), It.IsAny<CancellationToken>()))
            .Callback((IReadOnlyCollection<MediaTarget> t, CancellationToken _) => asked = t)
            .ReturnsAsync(new Dictionary<string, int> { [ImageId] = 3, [OtherId] = 0, ["c1b2c3d4e5f6a1b2c3d4e5f6"] = 1 });

        var count = await HistoryCount().HandleAsync(new GetMediaInHistoryCountQuery(MediaKind.Image, [ImageId, OtherId, "c1b2c3d4e5f6a1b2c3d4e5f6", "no-es-un-id"]));

        Assert.Equal(2, count.Value);
        Assert.Equal(3, asked!.Count);
        _usage.Verify(s => s.CountVersionsAsync(It.IsAny<IReadOnlyCollection<MediaTarget>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task El_aviso_del_historial_no_cuenta_los_medios_que_estan_en_uso_porque_no_se_borran()
    {
        UsedByArticleCover(StoredImage(ImageId, "a.jpg"));
        StoredImage(OtherId, "b.jpg");
        IReadOnlyCollection<MediaTarget>? asked = null;
        _usage.Setup(s => s.CountVersionsAsync(It.IsAny<IReadOnlyCollection<MediaTarget>>(), It.IsAny<CancellationToken>()))
            .Callback((IReadOnlyCollection<MediaTarget> t, CancellationToken _) => asked = t)
            .ReturnsAsync(new Dictionary<string, int> { [OtherId] = 2 });

        var count = await HistoryCount().HandleAsync(new GetMediaInHistoryCountQuery(MediaKind.Image, [ImageId, OtherId]));

        Assert.Equal(1, count.Value);
        Assert.Equal(OtherId, Assert.Single(asked!).Id);
    }

    [Fact]
    public async Task Si_todo_lo_seleccionado_esta_en_uso_no_se_lee_el_historial()
    {
        UsedByArticleCover(StoredImage());

        var count = await HistoryCount().HandleAsync(new GetMediaInHistoryCountQuery(MediaKind.Image, [ImageId]));

        Assert.Equal(0, count.Value);
        _usage.Verify(s => s.CountVersionsAsync(It.IsAny<IReadOnlyCollection<MediaTarget>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task El_aviso_del_historial_tambien_vale_para_documentos()
    {
        StoredDocument();
        _usage.Setup(s => s.CountVersionsAsync(It.IsAny<IReadOnlyCollection<MediaTarget>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, int> { [DocumentId] = 1 });

        var count = await HistoryCount().HandleAsync(new GetMediaInHistoryCountQuery(MediaKind.Document, [DocumentId]));

        Assert.Equal(1, count.Value);
    }

    // ─── Borrado en lote ─────────────────────────────────────────────────────

    private static string Id(int i) => $"{i:x24}";

    [Fact]
    public async Task Borrar_en_lote_no_relee_el_indice_por_cada_elemento()
    {
        foreach (var i in Enumerable.Range(1, 12)) StoredImage(Id(i), $"f{i}.jpg");

        var results = (await Delete(MediaKind.Image, [.. Enumerable.Range(1, 12).Select(Id)])).Value;

        Assert.All(results, r => Assert.True(r.Deleted));
        _usage.Verify(s => s.LoadAsync(It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Fact]
    public async Task Borrar_en_lote_descarta_los_que_estan_en_uso_con_una_sola_lectura()
    {
        UsedByArticleCover(StoredImage(Id(1), "f1.jpg"));
        StoredImage(Id(2), "f2.jpg");
        StoredImage(Id(3), "f3.jpg");

        var results = (await Delete(MediaKind.Image, Id(1), Id(2), Id(3))).Value;

        Assert.Equal([MediaDeleteStatus.InUse, MediaDeleteStatus.Deleted, MediaDeleteStatus.Deleted], results.Select(r => r.Status));
        _usage.Verify(s => s.LoadAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Borrar_en_lote_vuelve_a_comprobar_el_uso_cada_pocos_elementos()
    {
        foreach (var i in Enumerable.Range(1, 8)) StoredImage(Id(i), $"f{i}.jpg");
        var deleted = 0;
        _images.Setup(r => r.DeleteAsync(It.IsAny<string>())).Callback((string id) =>
        {
            _calls.Add("metadatos");
            // Tras el tercero, alguien usa la sexta imagen como portada.
            if (++deleted == 3) UsedByArticleCover(_imageStore.First(i => i.Id == Id(6)));
        }).Returns(Task.CompletedTask);

        var results = (await Delete(MediaKind.Image, [.. Enumerable.Range(1, 8).Select(Id)])).Value;

        Assert.Equal(MediaDeleteStatus.InUse, results[5].Status);
        Assert.Equal(7, results.Count(r => r.Deleted));
    }

    // ─── Permisos ────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(typeof(GetImageLibraryQuery))]
    [InlineData(typeof(GetDocumentLibraryQuery))]
    [InlineData(typeof(GetMediaUsageQuery))]
    [InlineData(typeof(GetMediaInHistoryCountQuery))]
    [InlineData(typeof(UpdateImageDetailsCommand))]
    [InlineData(typeof(UpdateDocumentDetailsCommand))]
    [InlineData(typeof(TagMediaCommand))]
    [InlineData(typeof(DeleteMediaCommand))]
    public void Gestionar_los_medios_exige_MediaManage_y_el_Autor_no_lo_tiene(Type request)
    {
        var required = request.GetCustomAttribute<RequiresPermissionAttribute>()!.Permission;

        Assert.Equal(Permission.MediaManage, required);
        Assert.DoesNotContain(required, RolePermissions.For(AdminRole.Autor));
        Assert.Contains(required, RolePermissions.For(AdminRole.Editor));
    }

    [Theory]
    [InlineData(typeof(SearchImagesQuery))]
    [InlineData(typeof(SearchDocumentsQuery))]
    [InlineData(typeof(GetMediaUsesQuery))]
    public void El_selector_basta_con_tener_sesion(Type request) =>
        Assert.Null(request.GetCustomAttribute<RequiresPermissionAttribute>());

    // ─── Caminos antiguos (servicios protegidos) ─────────────────────────────

    private GuardedImageService GuardedImages(AdminRole role) =>
        new(_imageService.Object, new AccessGuard(FakeActor.User(role), _audit.Object), _changes.Object);

    private readonly Mock<IImageService> _imageService = new();

    [Fact]
    public async Task Subir_una_imagen_avisa_de_que_hay_cambios_en_los_medios()
    {
        _imageService.Setup(s => s.ProcessAndStoreDtoAsync("a.jpg", It.IsAny<Stream>(), "", null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImageMetadataResponseDto { Id = ImageId });

        await GuardedImages(AdminRole.Autor).ProcessAndStoreDtoAsync("a.jpg", Stream.Null, "");

        _changes.Verify(c => c.Publish(CmsModule.Media, ImageId, CmsChangeOperation.Created), Times.Once);
    }

    [Fact]
    public async Task Renombrar_por_el_camino_antiguo_se_audita_y_avisa_y_un_autor_no_puede()
    {
        _imageService.Setup(s => s.RenameAsync(ImageId, "nueva.jpg", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImageMetadataResponseDto { Id = ImageId, OriginalFileName = "nueva.jpg" });

        await GuardedImages(AdminRole.Editor).RenameAsync(ImageId, "nueva.jpg");
        await Assert.ThrowsAsync<Application.Exceptions.PermissionDeniedException>(() => GuardedImages(AdminRole.Autor).RenameAsync(ImageId, "x.jpg"));

        _audit.Verify(a => a.RecordAsync(AuditAction.ImageEdited, ImageId, "nueva.jpg", It.IsAny<CancellationToken>()), Times.Once);
        _changes.Verify(c => c.Publish(CmsModule.Media, ImageId, CmsChangeOperation.Updated), Times.Once);
    }
}
