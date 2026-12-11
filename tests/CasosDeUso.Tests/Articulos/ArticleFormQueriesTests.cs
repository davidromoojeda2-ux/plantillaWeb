using Application.Articles;
using Application.Authors;
using Application.Common;
using Application.Configuration;
using Application.DTOs;
using Application.Interfaces;
using Application.Security;
using Application.Services;
using Domain.Entities;
using Microsoft.Extensions.Options;
using Moq;

namespace CasosDeUso.Tests.Articulos;

/// <summary>Lo que necesita el formulario del artículo para abrirse (cambio <c>fase-7-formularios-blazor</c>, tarea 2).</summary>
public class ArticleFormQueriesTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);
    private const string ArticleId = "a00000000000000000000010";
    private const string AuthorOwner = "b00000000000000000000001";
    private const string DocumentA = "d00000000000000000000001";
    private const string DocumentB = "d00000000000000000000002";

    private readonly Mock<IArticleService> _articles = new();
    private readonly Mock<IDocumentService> _documents = new();
    private readonly Mock<IImageService> _images = new();
    private readonly Mock<ICategoryService> _categories = new();
    private readonly Mock<IAuthorRepository> _authors = new();
    private readonly Mock<IAdminUserRepository> _users = new();
    private readonly FixedClock _clock = new(Now);

    public ArticleFormQueriesTests()
    {
        _categories.Setup(c => c.GetAllAsync()).ReturnsAsync(
        [
            new CategoryResponseDto { Id = "c2", Name = "Baterías", Order = 2 },
            new CategoryResponseDto { Id = "c1", Name = "Solar", Order = 1 }
        ]);
        _authors.Setup(a => a.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            Author(AuthorOwner, "Ana", active: false),
            Author("b00000000000000000000002", "Luis", active: true),
            Author("b00000000000000000000003", "Eva", active: false)
        ]);
        _documents.Setup(d => d.GetByIdsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<string> ids, CancellationToken _) =>
                ids.Where(i => i == DocumentA || i == DocumentB).Reverse().Select(i => new DocumentResponseDto { Id = i, DisplayName = i }).ToList());
    }

    private static Author Author(string id, string name, bool active)
    {
        var author = Domain.Entities.Author.Create(new AuthorProfile(name, name.ToLowerInvariant()), Now, id);
        author.SetActive(active, Now);
        return author;
    }

    private static ArticleResponseDto Stored(Action<ArticleResponseDto>? change = null)
    {
        var article = new ArticleResponseDto
        {
            Id = ArticleId, Title = "Baterías", Slug = "baterias", Summary = "Resumen suficientemente largo.", Status = "Borrador",
            AuthorId = AuthorOwner, CreatedById = AuthorOwner, DocumentIds = [DocumentA, "d00000000000000000000099", DocumentB],
            UpdatedAt = new DateTime(2026, 12, 9, 8, 30, 0, 123, DateTimeKind.Utc)
        };
        change?.Invoke(article);
        return article;
    }

    private ArticleFormOptionsProvider Options() => new(
        _categories.Object, new GetAuthorOptionsHandler(_authors.Object), Options_(new DocumentsOptions { MaxPerArticle = 7 }));

    private static IOptions<DocumentsOptions> Options_(DocumentsOptions value) => Microsoft.Extensions.Options.Options.Create(value);

    private GetArticleForEditHandler ForEdit(Actor actor) => new(_articles.Object, _documents.Object, _images.Object, Options(), new FakeActor(actor), _clock);

    private static Actor User(AdminRole role, string id = AuthorOwner) => Actor.User(id, "ana", role);

    [Fact]
    public async Task Abrir_un_articulo_que_no_existe_devuelve_no_encontrado()
    {
        var result = await ForEdit(User(AdminRole.Editor)).HandleAsync(new GetArticleForEditQuery(ArticleId));

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Abrir_un_articulo_ajeno_sin_permiso_devuelve_prohibido_y_no_no_encontrado()
    {
        _articles.Setup(a => a.GetByIdAsync(ArticleId)).ReturnsAsync(Stored());

        var result = await ForEdit(User(AdminRole.Autor, "b00000000000000000000009")).HandleAsync(new GetArticleForEditQuery(ArticleId));

        Assert.Equal(ErrorType.Forbidden, result.Error!.Type);
    }

    [Fact]
    public async Task Una_autora_abre_su_borrador_con_todo_lo_que_pinta_el_formulario()
    {
        _articles.Setup(a => a.GetByIdAsync(ArticleId)).ReturnsAsync(Stored());

        var result = await ForEdit(User(AdminRole.Autor)).HandleAsync(new GetArticleForEditQuery(ArticleId));

        Assert.True(result.IsSuccess, result.Error?.Message);
        var form = result.Value;
        Assert.Equal(ArticleId, form.Article.Id);
        Assert.Equal(Stored().UpdatedAt, form.VersionStamp);
        Assert.Equal([DocumentA, DocumentB], form.Documents.Select(d => d.Id)); // en su orden y sin el que ya no existe
        Assert.Equal(["Solar", "Baterías"], form.Options.Categories.Select(c => c.Name));
        Assert.Equal(7, form.Options.MaxDocuments);
        Assert.Contains(form.Options.Authors, a => a is { Id: AuthorOwner, IsActive: false }); // el actual, aunque esté desactivado
        Assert.DoesNotContain(form.Options.Authors, a => a.Name == "Eva");
        Assert.Equal(new ArticleFormPermissions(false, false, true, false, true, false), form.Options.Permissions);
    }

    [Fact]
    public async Task Quien_puede_publicar_y_gestionar_ve_esos_permisos()
    {
        _articles.Setup(a => a.GetByIdAsync(ArticleId)).ReturnsAsync(Stored());

        var result = await ForEdit(User(AdminRole.Editor, "b00000000000000000000007")).HandleAsync(new GetArticleForEditQuery(ArticleId));

        Assert.Equal(new ArticleFormPermissions(true, true, true, true, true, true), result.Value.Options.Permissions);
    }

    [Fact]
    public async Task Un_articulo_en_revision_con_propuesta_futura_sugiere_programar_en_esa_fecha()
    {
        var proposed = Now.AddDays(3);
        _articles.Setup(a => a.GetByIdAsync(ArticleId)).ReturnsAsync(Stored(a =>
        {
            a.Status = "EnRevision"; a.Origin = "Ia"; a.RequiresReview = true; a.ProposedPublishAt = proposed; a.PublishOnApproval = true;
        }));

        var review = (await ForEdit(User(AdminRole.Editor)).HandleAsync(new GetArticleForEditQuery(ArticleId))).Value.Review;

        Assert.True(review.GeneratedByAi);
        Assert.True(review.RequiresReview);
        Assert.Equal(ApprovalDecision.Schedule, review.SuggestedDecision);
        Assert.Equal(proposed, review.SuggestedScheduledAt);
    }

    [Fact]
    public async Task Con_la_propuesta_pasada_sugiere_publicar_o_borrador_y_no_inventa_una_fecha()
    {
        _articles.Setup(a => a.GetByIdAsync(ArticleId)).ReturnsAsync(Stored(a =>
        {
            a.Status = "EnRevision"; a.ProposedPublishAt = Now.AddDays(-1); a.PublishOnApproval = true;
        }));
        var publish = (await ForEdit(User(AdminRole.Editor)).HandleAsync(new GetArticleForEditQuery(ArticleId))).Value.Review;

        _articles.Setup(a => a.GetByIdAsync(ArticleId)).ReturnsAsync(Stored(a => { a.Status = "EnRevision"; a.ReviewedBy = "lucia"; a.ReviewedAt = Now; }));
        var draft = (await ForEdit(User(AdminRole.Editor)).HandleAsync(new GetArticleForEditQuery(ArticleId))).Value.Review;

        Assert.Equal(ApprovalDecision.Publish, publish.SuggestedDecision);
        Assert.Equal(ApprovalDecision.KeepDraft, draft.SuggestedDecision);
        Assert.Null(publish.SuggestedScheduledAt); // «mañana a las 9:00» lo pone quien pinta, en la hora del portal
        Assert.Null(draft.SuggestedScheduledAt);
        Assert.Equal(("lucia", Now), (draft.ReviewedBy, draft.ReviewedAt));
    }

    [Fact]
    public async Task Sin_portada_el_formulario_enseña_la_imagen_vinculada_o_la_del_cuerpo_sin_fijarla()
    {
        _images.Setup(i => i.GetByIdAsync("i1")).ReturnsAsync(Image("i1", "https://cdn.test/vinculada.webp"));
        _images.Setup(i => i.GetByIdAsync("i2")).ReturnsAsync(Image("i2", "https://cdn.test/cuerpo.webp"));

        _articles.Setup(a => a.GetByIdAsync(ArticleId)).ReturnsAsync(Stored(a => a.ImageIds = ["i1"]));
        var linked = (await ForEdit(User(AdminRole.Autor)).HandleAsync(new GetArticleForEditQuery(ArticleId))).Value;

        _articles.Setup(a => a.GetByIdAsync(ArticleId)).ReturnsAsync(Stored(a =>
            a.Blocks = [new Application.DTOs.ContentBlocks.ContentImageBlockDto { ImageId = "i2", Alt = "Un tejado" }]));
        var inBody = (await ForEdit(User(AdminRole.Autor)).HandleAsync(new GetArticleForEditQuery(ArticleId))).Value;

        Assert.Equal("https://cdn.test/vinculada.webp", linked.InheritedCoverUrl);
        Assert.Equal("https://cdn.test/cuerpo.webp", inBody.InheritedCoverUrl);
        Assert.Null(linked.Article.CoverImageUrl);
        Assert.Null(inBody.Article.CoverImageId);
    }

    [Fact]
    public async Task Con_portada_propia_no_hay_imagen_heredada()
    {
        _images.Setup(i => i.GetByIdAsync("i1")).ReturnsAsync(Image("i1", "https://cdn.test/vinculada.webp"));
        _articles.Setup(a => a.GetByIdAsync(ArticleId)).ReturnsAsync(Stored(a => { a.ImageIds = ["i1"]; a.CoverImageUrl = "https://fuera.test/p.jpg"; }));
        var external = (await ForEdit(User(AdminRole.Autor)).HandleAsync(new GetArticleForEditQuery(ArticleId))).Value;

        _articles.Setup(a => a.GetByIdAsync(ArticleId)).ReturnsAsync(Stored(a => { a.ImageIds = ["i1"]; a.CoverImageId = "i1"; }));
        var library = (await ForEdit(User(AdminRole.Autor)).HandleAsync(new GetArticleForEditQuery(ArticleId))).Value;

        Assert.Null(external.InheritedCoverUrl);
        Assert.Null(library.InheritedCoverUrl);
    }

    private static ImageMetadataResponseDto Image(string id, string url) =>
        new() { Id = id, Variants = [new ImageVariantDto { Width = 800, PublicUrl = url }] };

    [Fact]
    public async Task Los_valores_iniciales_de_un_articulo_nuevo_dependen_de_quien_puede_publicar_y_proponen_su_autor()
    {
        var user = AdminUser.Create("luis", "luis@ejemplo.test", "Luis", AdminRole.Autor, "hash", Now);
        _users.Setup(u => u.GetByIdAsync(user.Id)).ReturnsAsync(user);
        var handler = (Actor actor) => new GetArticleFormDefaultsHandler(Options(), _users.Object, new FakeActor(actor));

        var author = (await handler(Actor.User(user.Id, "luis", AdminRole.Autor)).HandleAsync(new GetArticleFormDefaultsQuery())).Value;
        var editor = (await handler(Actor.User("b00000000000000000000008", "otra", AdminRole.Editor)).HandleAsync(new GetArticleFormDefaultsQuery())).Value;

        Assert.Equal("Borrador", author.Article.Status);
        Assert.Equal("b00000000000000000000002", author.Article.AuthorId);
        Assert.Equal("Publicado", editor.Article.Status);
        Assert.Null(editor.Article.AuthorId);
        Assert.Equal(7, author.Options.MaxDocuments);
    }
}
