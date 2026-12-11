using Application.Media;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;

namespace CasosDeUso.Tests.Medios;

/// <summary>Dónde se usa un medio (cambio <c>fase-7-biblioteca-medios</c>, requisito «Dónde se usa»).</summary>
public class UsoDeMediosTests
{
    private const string ImageId = "a1b2c3d4e5f6a1b2c3d4e5f6";
    private const string OtherImageId = "b1b2c3d4e5f6a1b2c3d4e5f6";
    private const string DocumentId = "d1b2c3d4e5f6a1b2c3d4e5f6";
    private const string Folder = "images/2025/03/foto-ab12cd34";

    private static ImageMetadata Image(string id = ImageId, string folder = Folder) => new()
    {
        Id = id,
        OriginalFileName = "foto.jpg",
        Variants =
        [
            new ImageVariant { Width = 400, Key = $"{folder}-400.webp", PublicUrl = $"https://cdn.example.com/{folder}-400.webp" },
            new ImageVariant { Width = 800, Key = $"{folder}-800.webp", PublicUrl = $"https://cdn.example.com/{folder}-800.webp" },
            new ImageVariant { Width = 1600, Key = $"{folder}-1600.webp", PublicUrl = $"https://cdn.example.com/{folder}-1600.webp" }
        ]
    };

    private static MediaUsageIndex Index(
        ArticleUsageRow[]? articles = null, PageUsageRow[]? pages = null,
        AuthorUsageRow[]? authors = null, RedirectUsageRow[]? redirects = null) =>
        MediaUsageIndex.Build(new MediaUsageData(articles ?? [], pages ?? [], authors ?? [], redirects ?? []));

    private static ArticleUsageRow Article(
        string id = "art1", string status = "Publicado", string? coverId = null, string? coverUrl = null,
        string[]? documentIds = null, params ContentBlock[] blocks) =>
        new(id, $"Artículo {id}", status, coverId, coverUrl, documentIds ?? [], blocks);

    private static ContentParagraphBlock Paragraph(string html) =>
        new() { Text = RichText.Create(html, "texto") };

    private static ContentImageBlock ImageBlock(string? id = null, string? url = null) => new()
    {
        ImageId = id,
        Url = url is null ? null : SafeUrl.CreateImageUrl(url),
        Alt = PlainText.Create("Un texto")
    };

    private static IReadOnlyList<MediaUse> UsesOfImage(MediaUsageIndex index, string id = ImageId) => index.ForImage(Image(id));

    // ─── Imágenes ────────────────────────────────────────────────────────────

    [Fact]
    public void Una_imagen_en_el_cuerpo_de_una_pagina_aparece_como_usada_en_esa_pagina()
    {
        var index = Index(pages: [new PageUsageRow("p1", "Quiénes somos", [ImageBlock(id: ImageId)])]);

        var use = Assert.Single(UsesOfImage(index));

        Assert.Equal(new MediaUse(MediaOwner.Pagina, "p1", "Quiénes somos", null, MediaPlace.Cuerpo), use);
    }

    [Fact]
    public void Una_pagina_migrada_con_el_bloque_solo_por_url_se_detecta_por_la_url()
    {
        var index = Index(pages: [new PageUsageRow("p1", "Aviso", [ImageBlock(url: $"/uploads/{Folder}-800.webp")])]);

        Assert.Equal(MediaPlace.Cuerpo, Assert.Single(UsesOfImage(index)).Place);
    }

    [Theory]
    [InlineData("https://cdn.example.com/images/2025/03/foto-ab12cd34-400.webp")]
    [InlineData("https://cdn.example.com/images/2025/03/foto-ab12cd34-800.webp")]
    [InlineData("https://cdn.example.com/images/2025/03/foto-ab12cd34-1600.webp")]
    [InlineData("/uploads/images/2025/03/foto-ab12cd34-1600.webp")]
    [InlineData("https://otro-dominio.example.net/images/2025/03/foto-ab12cd34-800.webp")]
    [InlineData("https://cdn.example.com/images/2025/03/foto-ab12cd34-800.webp?v=3&w=200")]
    [InlineData("https://cdn.example.com/images/2025/03/foto-ab12cd34-800.webp#zona")]
    [InlineData("https://CDN.Example.com/Images/2025/03/FOTO-AB12CD34-800.WEBP")]
    [InlineData("https://cdn.example.com/images/2025/03/foto%2Dab12cd34-800.webp")]
    public void La_portada_puesta_por_url_de_cualquier_variante_y_de_cualquier_forma_cuenta(string url)
    {
        var index = Index(articles: [Article(coverUrl: url)]);

        var use = Assert.Single(UsesOfImage(index));

        Assert.Equal((MediaOwner.Articulo, "art1", MediaPlace.Portada), (use.Owner, use.OwnerId, use.Place));
    }

    [Fact]
    public void La_portada_por_id_cuenta_aunque_el_id_este_en_mayusculas()
    {
        var index = Index(articles: [Article(coverId: ImageId.ToUpperInvariant())]);

        Assert.Equal(MediaPlace.Portada, Assert.Single(UsesOfImage(index)).Place);
    }

    [Fact]
    public void Una_portada_con_el_id_de_una_imagen_y_la_url_de_otra_cuenta_para_las_dos()
    {
        var other = "images/2025/04/otra-11223344";
        var index = Index(articles: [Article(coverId: ImageId, coverUrl: $"https://cdn.example.com/{other}-800.webp")]);

        Assert.Single(UsesOfImage(index, ImageId));
        Assert.Single(index.ForImage(Image(OtherImageId, other)));
    }

    [Fact]
    public void Un_bloque_con_el_id_de_una_imagen_y_la_url_de_otra_cuenta_para_las_dos()
    {
        var other = "images/2025/04/otra-11223344";
        var block = ImageBlock(id: ImageId, url: $"https://cdn.example.com/{other}-800.webp");
        var index = Index(articles: [Article(blocks: block)]);

        Assert.Single(UsesOfImage(index, ImageId));
        Assert.Single(index.ForImage(Image(OtherImageId, other)));
    }

    [Fact]
    public void Un_articulo_que_no_es_publico_cuenta_y_enseña_su_estado()
    {
        var index = Index(articles: [Article(status: "Borrador", blocks: ImageBlock(id: ImageId))]);

        Assert.Equal("Borrador", Assert.Single(UsesOfImage(index)).Status);
    }

    [Fact]
    public void La_misma_imagen_dos_veces_en_el_mismo_lugar_sale_una_vez()
    {
        var index = Index(articles: [Article(blocks: [ImageBlock(id: ImageId), ImageBlock(url: $"/uploads/{Folder}-800.webp")])]);

        Assert.Single(UsesOfImage(index));
    }

    [Fact]
    public void La_foto_del_autor_en_cualquier_variante_aparece_como_usada_en_el_autor()
    {
        var index = Index(authors: [new AuthorUsageRow("au1", "Ana Pérez", $"https://cdn.example.com/{Folder}-400.webp", [])]);

        var use = Assert.Single(UsesOfImage(index));

        Assert.Equal((MediaOwner.Autor, "Ana Pérez", MediaPlace.Foto), (use.Owner, use.Title, use.Place));
    }

    [Fact]
    public void Un_perfil_del_autor_que_apunta_a_un_archivo_propio_cuenta_como_enlace()
    {
        var index = Index(authors: [new AuthorUsageRow("au1", "Ana", null, [$"https://cdn.example.com/{Folder}-1600.webp", "https://linkedin.com/in/ana"])]);

        Assert.Equal(MediaPlace.Enlace, Assert.Single(UsesOfImage(index)).Place);
    }

    [Fact]
    public void Una_redireccion_a_una_imagen_cuenta_aunque_la_ruta_vaya_en_minusculas()
    {
        var index = Index(redirects: [new RedirectUsageRow("r1", "/foto-vieja", $"/uploads/{Folder}-800.webp")]);

        var use = Assert.Single(UsesOfImage(index));

        Assert.Equal((MediaOwner.Redireccion, "/foto-vieja"), (use.Owner, use.Title));
    }

    [Fact]
    public void Un_enlace_del_texto_a_una_variante_cuenta_como_enlace()
    {
        var html = $"<p>Mira <a href=\"https://cdn.example.com/{Folder}-1600.webp\" title=\"x\">la foto</a>.</p>";
        var index = Index(articles: [Article(blocks: Paragraph(html))]);

        Assert.Equal(MediaPlace.Enlace, Assert.Single(UsesOfImage(index)).Place);
    }

    [Fact]
    public void Una_url_con_el_ampersand_codificado_en_el_html_se_lee_bien()
    {
        var html = $"<p><a href=\"/uploads/{Folder}-800.webp?a=1&amp;b=2\">foto</a></p>";
        var index = Index(articles: [Article(blocks: Paragraph(html))]);

        Assert.Single(UsesOfImage(index));
    }

    [Fact]
    public void La_fuente_de_una_cita_y_el_boton_cuentan_como_enlace()
    {
        var quote = new ContentQuoteBlock { Text = RichText.Create("<p>x</p>", "x"), SourceUrl = SafeUrl.CreateLinkUrl($"https://cdn.example.com/{Folder}-800.webp") };
        var button = new ContentCtaBlock { ButtonText = PlainText.Create("Ver"), Url = SafeUrl.CreateLinkUrl($"/uploads/{Folder}-400.webp") };
        var index = Index(articles: [Article("a", blocks: quote), Article("b", blocks: button)]);

        Assert.All(UsesOfImage(index), u => Assert.Equal(MediaPlace.Enlace, u.Place));
        Assert.Equal(["a", "b"], UsesOfImage(index).Select(u => u.OwnerId));
    }

    [Fact]
    public void Las_imagenes_de_otro_almacenamiento_no_se_confunden()
    {
        var index = Index(articles: [Article(coverUrl: "https://example.org/foto.jpg", blocks: ImageBlock(url: "https://example.org/images/otra.png"))]);

        Assert.Empty(UsesOfImage(index));
    }

    [Fact]
    public void ImageIds_del_articulo_no_cuenta_como_uso()
    {
        // La fila de uso ni siquiera lleva ImageIds: se deriva del cuerpo y puede quedar atrasado.
        Assert.DoesNotContain(typeof(ArticleUsageRow).GetProperties(), p => p.Name == "ImageIds");
    }

    [Fact]
    public void El_articulo_mas_antiguo_de_cientos_aparece_igual()
    {
        var articles = Enumerable.Range(1, 400).Select(i => Article($"art{i:D3}", blocks: Paragraph("<p>nada</p>")))
            .Append(Article("antiguo", coverUrl: $"/uploads/{Folder}-800.webp"))
            .ToArray();

        Assert.Equal("antiguo", Assert.Single(UsesOfImage(Index(articles: articles))).OwnerId);
    }

    [Fact]
    public void Una_imagen_sin_usos_no_tiene_ninguno() => Assert.Empty(UsesOfImage(Index()));

    // ─── Documentos ──────────────────────────────────────────────────────────

    [Fact]
    public void Un_documento_adjunto_a_un_articulo_cuenta_como_adjunto()
    {
        var index = Index(articles: [Article(documentIds: [DocumentId.ToUpperInvariant()])]);

        Assert.Equal(MediaPlace.Adjunto, Assert.Single(index.ForDocument(DocumentId)).Place);
    }

    [Fact]
    public void Un_bloque_documento_en_una_pagina_cuenta_como_cuerpo()
    {
        var index = Index(pages: [new PageUsageRow("p1", "Recursos", [new ContentDocumentBlock { DocumentId = DocumentId }])]);

        var use = Assert.Single(index.ForDocument(DocumentId));

        Assert.Equal((MediaOwner.Pagina, MediaPlace.Cuerpo), (use.Owner, use.Place));
    }

    [Theory]
    [InlineData("/documentos/descargar/" + DocumentId)]
    [InlineData("/documentos/descargar/" + DocumentId + "/guia-del-autoconsumo")]
    [InlineData("/documentos/descargar/" + DocumentId + "/")]
    [InlineData("/admin/documentos/descargar/" + DocumentId)]
    [InlineData("https://unautonomo.com/documentos/descargar/" + DocumentId + "/guia.pdf")]
    [InlineData("https://unautonomo.com/Documentos/Descargar/" + "D1B2C3D4E5F6A1B2C3D4E5F6")]
    [InlineData("/documentos/descargar/" + DocumentId + "?utm=1")]
    public void El_enlace_de_texto_a_la_descarga_de_un_documento_cuenta_con_y_sin_nombre_en_la_ruta(string href)
    {
        var index = Index(articles: [Article(blocks: Paragraph($"<p><a href=\"{href}\">Descárgala</a></p>"))]);

        Assert.Equal(MediaPlace.Enlace, Assert.Single(index.ForDocument(DocumentId)).Place);
    }

    [Theory]
    [InlineData("documentos/descargar/" + DocumentId)]
    [InlineData("./documentos/descargar/" + DocumentId)]
    [InlineData("../documentos/descargar/" + DocumentId)]
    [InlineData("../../documentos/descargar/" + DocumentId + "/guia")]
    [InlineData("admin/documentos/descargar/" + DocumentId)]
    public void Un_enlace_relativo_sin_barra_inicial_a_un_documento_cuenta_como_uso(string href)
    {
        var index = Index(articles: [Article(blocks: Paragraph($"<p><a href=\"{href}\">Descárgala</a></p>"))]);

        Assert.Equal(MediaPlace.Enlace, Assert.Single(index.ForDocument(DocumentId)).Place);
    }

    [Theory]
    [InlineData("uploads/" + Folder + "-800.webp")]
    [InlineData("../uploads/" + Folder + "-800.webp")]
    [InlineData("./uploads/" + Folder + "-800.webp")]
    public void Un_enlace_relativo_sin_barra_inicial_a_una_imagen_cuenta_como_uso(string href)
    {
        var index = Index(articles: [Article(blocks: Paragraph($"<p><a href=\"{href}\">Mira</a></p>"))]);

        Assert.Equal(MediaPlace.Enlace, Assert.Single(UsesOfImage(index)).Place);
    }

    [Theory]
    [InlineData("mailto:a@b.es?subject=documentos/descargar/" + DocumentId)]
    [InlineData("tel:+34900000000")]
    [InlineData("#documentos/descargar/" + DocumentId)]
    [InlineData("javascript:void(0)")]
    public void Un_enlace_con_otro_esquema_o_un_ancla_no_cuenta_como_uso(string href)
    {
        var index = Index(articles: [Article(blocks: Paragraph($"<p><a href=\"{href}\">x</a></p>"))]);

        Assert.Empty(index.ForDocument(DocumentId));
        Assert.Empty(UsesOfImage(index));
    }

    [Fact]
    public void Un_documento_enlazado_desde_una_lista_una_pregunta_una_cita_y_un_boton_cuenta()
    {
        var href = $"/documentos/descargar/{DocumentId}";
        var list = new ContentBulletListBlock { Items = [RichText.Create($"<a href=\"{href}\">a</a>", "a")] };
        var faq = new ContentFaqBlock { Questions = [new ContentFaqItem { Question = PlainText.Create("¿Dónde?"), Answer = RichText.Create($"<a href=\"{href}\">aquí</a>", "aquí") }] };
        var quote = new ContentQuoteBlock { Text = RichText.Create("<p>x</p>", "x"), SourceUrl = SafeUrl.CreateLinkUrl(href) };
        var button = new ContentCtaBlock { ButtonText = PlainText.Create("Bajar"), Url = SafeUrl.CreateLinkUrl(href) };
        var index = Index(articles: [Article("l", blocks: list), Article("f", blocks: faq), Article("q", blocks: quote), Article("b", blocks: button)]);

        Assert.Equal(["l", "f", "q", "b"], index.ForDocument(DocumentId).Select(u => u.OwnerId));
    }

    [Fact]
    public void Una_redireccion_a_la_descarga_de_un_documento_cuenta()
    {
        var index = Index(redirects: [new RedirectUsageRow("r1", "/guia", $"/documentos/descargar/{DocumentId}")]);

        Assert.Equal(MediaOwner.Redireccion, Assert.Single(index.ForDocument(DocumentId)).Owner);
    }

    [Fact]
    public void Un_documento_no_se_confunde_con_otro_ni_con_una_imagen()
    {
        var index = Index(articles: [Article(documentIds: ["e1b2c3d4e5f6a1b2c3d4e5f6"], blocks: ImageBlock(id: DocumentId))]);

        Assert.Empty(index.ForDocument(DocumentId));
    }

    // ─── Texto y exhaustividad ───────────────────────────────────────────────

    [Fact]
    public void Describe_dice_donde_esta_y_se_corta_a_los_primeros_usos()
    {
        var uses = new[]
        {
            new MediaUse(MediaOwner.Articulo, "1", "Guía", "Publicado", MediaPlace.Portada),
            new MediaUse(MediaOwner.Pagina, "2", "Aviso", null, MediaPlace.Cuerpo),
            new MediaUse(MediaOwner.Autor, "3", "Ana", null, MediaPlace.Foto),
            new MediaUse(MediaOwner.Articulo, "4", "Otra", "Borrador", MediaPlace.Adjunto)
        };

        Assert.Equal(
            "el artículo «Guía» (portada), la página «Aviso» (cuerpo), el autor «Ana» (foto) y 1 uso más",
            MediaUseText.Describe(uses));
        Assert.Equal("el artículo «Otra» (adjunto, borrador)", MediaUseText.Describe(uses[3]));
    }

    [Fact]
    public void Describe_usa_el_plural_correcto_para_los_usos_que_se_cortan()
    {
        var uses = Enumerable.Range(1, 5)
            .Select(i => new MediaUse(MediaOwner.Pagina, i.ToString(), $"P{i}", null, MediaPlace.Cuerpo)).ToList();

        Assert.EndsWith("y 2 usos más", MediaUseText.Describe(uses));
    }

    [Theory]
    [InlineData("EnRevision", "En revisión")]
    [InlineData("Borrador", "Borrador")]
    [InlineData("Programado", "Programado")]
    [InlineData("Publicado", "Publicado")]
    [InlineData("Otro", "Otro")]
    public void StatusLabel_traduce_el_estado_del_articulo(string status, string label) =>
        Assert.Equal(label, MediaUseText.StatusLabel(status));

    [Theory]
    [InlineData(1, "De la selección, 1 aparece en versiones antiguas del historial. Si restauras esas versiones, faltará.")]
    [InlineData(3, "De la selección, 3 aparecen en versiones antiguas del historial. Si restauras esas versiones, faltarán.")]
    public void HistoryWarning_concuerda_en_numero(int count, string expected) =>
        Assert.Equal(expected, MediaUseText.HistoryWarning(count));

    [Fact]
    public void Describe_escribe_en_revision_con_tilde_y_espacio()
    {
        var use = new MediaUse(MediaOwner.Articulo, "1", "Guía", "EnRevision", MediaPlace.Cuerpo);

        Assert.Equal("el artículo «Guía» (cuerpo, en revisión)", MediaUseText.Describe(use));
    }

    [Fact]
    public void MediaReferences_trata_de_forma_explicita_cada_tipo_de_bloque()
    {
        var blockTypes = typeof(ContentBlock).Assembly.GetTypes()
            .Where(t => typeof(ContentBlock).IsAssignableFrom(t) && t is { IsAbstract: false, IsClass: true })
            .ToList();

        var sinTratar = blockTypes.Except(MediaReferences.HandledBlockTypes).Select(t => t.Name).ToList();

        Assert.True(sinTratar.Count == 0,
            "Bloques que MediaReferences no trata (añádelos aunque no mencionen medios): " + string.Join(", ", sinTratar));
        Assert.Empty(MediaReferences.HandledBlockTypes.Except(blockTypes));
    }

    [Fact]
    public void Un_medio_en_el_historial_se_reconoce_con_las_mismas_reglas()
    {
        var target = MediaTarget.For(Image());
        var references = MediaReferences.FromCover(null, $"/uploads/{Folder}-400.webp");

        Assert.Contains(references, target.Matches);
        Assert.DoesNotContain(MediaReferences.FromCover(OtherImageId, null), target.Matches);
    }
}
