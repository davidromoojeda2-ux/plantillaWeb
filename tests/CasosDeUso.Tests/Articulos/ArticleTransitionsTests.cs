using Domain.ContentBlocks;
using Domain.Entities;
using Domain.Events;
using Domain.Exceptions;
using Domain.ValueObjects;

namespace CasosDeUso.Tests.Articulos;

public class ArticleTransitionsTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    internal static Article NewArticle() => new()
    {
        Title = "Baterías para autoconsumo",
        Slug = "baterias-para-autoconsumo",
        Summary = "Resumen de prueba suficientemente largo.",
        Blocks = [new ContentParagraphBlock { Text = RichText.Create("<p>Texto</p>", "Texto") }]
    };

    [Fact]
    public void Publicar_fija_la_fecha_y_emite_el_evento()
    {
        var article = NewArticle();

        article.Publicar(Now);

        Assert.Equal(ArticleStatus.Publicado, article.Status);
        Assert.Equal(Now, article.PublishedAt);
        Assert.IsType<ArticlePublished>(Assert.Single(article.DomainEvents));
    }

    [Fact]
    public void Programar_en_el_pasado_falla()
    {
        var article = NewArticle();

        var ex = Assert.Throws<DomainValidationException>(() => article.Programar(Now.AddMinutes(-1), Now));

        Assert.Equal(nameof(Article.ScheduledAt), ex.PropertyName);
        Assert.Equal(ArticleStatus.Borrador, article.Status);
    }

    [Fact]
    public void Un_articulo_de_IA_queda_en_revision_con_la_propuesta()
    {
        var article = NewArticle();
        var proposed = Now.AddDays(1);

        article.MarcarGeneradoPorIa(proposed, publicarAlAprobar: false, Now);

        Assert.Equal(ArticleStatus.EnRevision, article.Status);
        Assert.True(article.RequiresReview);
        Assert.Equal(proposed, article.ProposedPublishAt);
        Assert.Null(article.ScheduledAt);
        Assert.IsType<ArticleSentToReview>(Assert.Single(article.DomainEvents));
    }

    [Fact]
    public void Un_articulo_de_IA_sin_aprobar_no_se_puede_publicar_ni_programar()
    {
        var article = NewArticle();
        article.MarcarGeneradoPorIa(null, publicarAlAprobar: true, Now);

        Assert.Throws<DomainValidationException>(() => article.Publicar(Now));
        Assert.Throws<DomainValidationException>(() => article.Programar(Now.AddDays(1), Now));
        Assert.Throws<DomainValidationException>(() => article.CambiarEstado(ArticleStatus.Publicado, null, Now));
        Assert.Equal(ArticleStatus.EnRevision, article.Status);
    }

    [Fact]
    public void Aprobar_deja_un_borrador_revisado_que_ya_se_puede_programar()
    {
        var article = NewArticle();
        article.MarcarGeneradoPorIa(null, publicarAlAprobar: false, Now);

        article.Aprobar("editora", Now);
        article.Programar(Now.AddDays(2), Now);

        Assert.False(article.RequiresReview);
        Assert.Equal("editora", article.ReviewedBy);
        Assert.Equal(ArticleStatus.Programado, article.Status);
        Assert.Equal(Now.AddDays(2), article.ScheduledAt);
    }

    [Fact]
    public void Aprobar_exige_revisor_y_estado_en_revision()
    {
        var article = NewArticle();
        Assert.Throws<DomainValidationException>(() => article.Aprobar("editora", Now));

        article.MarcarGeneradoPorIa(null, false, Now);
        Assert.Throws<DomainValidationException>(() => article.Aprobar("  ", Now));
    }

    [Fact]
    public void El_formulario_envia_un_borrador_a_revision()
    {
        var article = NewArticle();

        article.CambiarEstado(ArticleStatus.EnRevision, null, Now);

        Assert.Equal(ArticleStatus.EnRevision, article.Status);
        Assert.Throws<DomainValidationException>(() => article.CambiarEstado(ArticleStatus.Publicado, null, Now));
    }

    [Fact]
    public void Un_articulo_publicado_no_se_envia_a_revision()
    {
        var article = NewArticle();
        article.Publicar(Now);

        Assert.Throws<DomainValidationException>(() => article.CambiarEstado(ArticleStatus.EnRevision, null, Now));
    }

    [Fact]
    public void Programar_sin_fecha_desde_el_formulario_falla()
    {
        var article = NewArticle();

        var ex = Assert.Throws<DomainValidationException>(() => article.CambiarEstado(ArticleStatus.Programado, null, Now));

        Assert.Equal(nameof(Article.ScheduledAt), ex.PropertyName);
    }

    [Fact]
    public void Guardar_un_programado_sin_cambiar_la_fecha_no_vuelve_a_programarlo()
    {
        var article = NewArticle();
        var fecha = Now.AddDays(3);
        article.Programar(fecha, Now);
        article.ClearDomainEvents();

        article.CambiarEstado(ArticleStatus.Programado, fecha, Now.AddDays(4));

        Assert.Empty(article.DomainEvents);
        Assert.Equal(fecha, article.ScheduledAt);
    }

    // ─── Marcas pendientes (cambio redaccion-con-experiencia) ──────────────────

    private const string Pending = "[EXPERIENCIA PENDIENTE: caso de una avería del inversor]";

    private static Article WithPendingMarker()
    {
        var article = NewArticle();
        article.Blocks.Add(new ContentParagraphBlock { Text = RichText.Create(Pending, Pending) });
        return article;
    }

    [Fact]
    public void Con_una_marca_pendiente_no_se_puede_aprobar_y_el_error_la_cita()
    {
        var article = WithPendingMarker();
        article.MarcarGeneradoPorIa(null, publicarAlAprobar: false, Now);

        var ex = Assert.Throws<DomainValidationException>(() => article.Aprobar("editora", Now));

        Assert.Contains(Pending, ex.Message);
        Assert.Equal(nameof(Article.Blocks), ex.PropertyName);
        Assert.Equal(ArticleStatus.EnRevision, article.Status);
        Assert.Null(article.ReviewedAt);
    }

    [Fact]
    public void Con_una_marca_pendiente_no_se_puede_publicar_ni_programar()
    {
        var article = WithPendingMarker();

        Assert.Contains(Pending, Assert.Throws<DomainValidationException>(() => article.Publicar(Now)).Message);
        Assert.Contains(Pending, Assert.Throws<DomainValidationException>(() => article.Programar(Now.AddDays(1), Now)).Message);
        Assert.Equal(ArticleStatus.Borrador, article.Status);
        Assert.Null(article.PublishedAt);
        Assert.Empty(article.DomainEvents);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Una_marca_en_el_titulo_o_el_resumen_tambien_bloquea(bool inTitle)
    {
        var article = NewArticle();
        if (inTitle) article.Title = Pending; else article.Summary = Pending;

        Assert.Throws<DomainValidationException>(() => article.Publicar(Now));
    }

    [Fact]
    public void Un_articulo_publicado_o_programado_no_admite_una_marca_nueva()
    {
        var published = NewArticle();
        published.Publicar(Now);
        published.Blocks = WithPendingMarker().Blocks;
        var scheduled = NewArticle();
        scheduled.Programar(Now.AddDays(1), Now);
        scheduled.Blocks = WithPendingMarker().Blocks;

        Assert.Throws<DomainValidationException>(published.ValidarInvariantes);
        Assert.Throws<DomainValidationException>(scheduled.ValidarInvariantes);
    }

    [Fact]
    public void Un_borrador_o_un_articulo_en_revision_si_admite_marcas()
    {
        var article = WithPendingMarker();
        article.ValidarInvariantes();
        article.EnviarARevision(Now);
        article.ValidarInvariantes();
    }

    [Fact]
    public void Otros_corchetes_no_impiden_publicar()
    {
        var article = NewArticle();
        article.Blocks.Add(new ContentParagraphBlock { Text = RichText.Create("Precio [sic]", "Precio [sic]") });

        article.Publicar(Now);

        Assert.Equal(ArticleStatus.Publicado, article.Status);
    }
}
