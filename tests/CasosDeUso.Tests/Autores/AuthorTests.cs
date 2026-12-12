using Application.Articles;
using Application.Authors;
using Application.Common;
using Application.Configuration;
using Application.Content;
using Application.DTOs;
using Application.Interfaces;
using Application.Redirects;
using Application.Security;
using Application.Services;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.Extensions.Options;
using Moq;

namespace CasosDeUso.Tests.Autores;

/// <summary>Autores editoriales (cambio <c>fase-7-autores</c>).</summary>
public class AuthorTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    private readonly List<Author> _store = [];
    private readonly Mock<IAuthorRepository> _authors = new();
    private readonly Mock<IArticleRepository> _articles = new();
    private readonly Mock<IRedirectRegistrar> _redirects = new();
    private readonly Mock<IAuditTrail> _audit = new();

    public AuthorTests()
    {
        _authors.Setup(r => r.GetByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string id, CancellationToken _) => _store.FirstOrDefault(a => a.Id == id));
        _authors.Setup(r => r.GetBySlugAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string slug, CancellationToken _) => _store.FirstOrDefault(a => a.Slug == slug));
        _authors.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => [.. _store]);
        _authors.Setup(r => r.InsertAsync(It.IsAny<Author>(), It.IsAny<CancellationToken>()))
            .Callback((Author a, CancellationToken _) => _store.Add(a)).Returns(Task.CompletedTask);
        _articles.Setup(r => r.CountByAuthorAsync(It.IsAny<CancellationToken>(), It.IsAny<ArticleStatus?>())).ReturnsAsync([]);
    }

    private static AuthorProfile Profile(string name = "Ana Pérez", string? slug = null, string? bio = "Ingeniera.") =>
        new(name, slug, Bio: bio);

    private Author Stored(string name, string slug, string? bio = "Biografía.", string? id = null)
    {
        var author = Author.Create(new AuthorProfile(name, slug, Bio: bio), Now, id);
        _store.Add(author);
        return author;
    }

    private Task<Result<AuthorDto>> SaveAsync(string? id, AuthorProfile profile) =>
        new SaveAuthorHandler(_authors.Object, _articles.Object, _redirects.Object, _audit.Object, new FixedClock(Now))
            .HandleAsync(new SaveAuthorCommand(id, profile));

    [Fact]
    public async Task Sin_direccion_la_saca_del_nombre()
    {
        var saved = await SaveAsync(null, Profile());

        Assert.Equal("ana-perez", saved.Value.Slug);
        Assert.Equal("/autores/ana-perez", saved.Value.PublicPath);
        _audit.Verify(a => a.RecordAsync(AuditAction.AuthorCreated, saved.Value.Id, "Ana Pérez", It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Sin_biografia_no_tiene_pagina() =>
        Assert.Null((await SaveAsync(null, Profile(bio: "  "))).Value.PublicPath);

    [Fact]
    public async Task Dos_autores_no_comparten_direccion()
    {
        Stored("Ana Pérez", "ana-perez");
        var result = await SaveAsync(null, Profile());

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Single(_store);
    }

    [Fact]
    public async Task Cambiar_nombre_y_direccion_actualiza_los_articulos_y_redirige()
    {
        var author = Stored("Ana Pérez", "ana-perez");

        await SaveAsync(author.Id, Profile("Ana P. Ruiz", "ana-ruiz"));

        _articles.Verify(r => r.RenameAuthorAsync(author.Id, "Ana P. Ruiz", It.IsAny<CancellationToken>()), Times.Once);
        _redirects.Verify(r => r.SlugChangedAsync("/autores/ana-perez", "/autores/ana-ruiz", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Una_pagina_que_nunca_fue_publica_no_deja_redireccion()
    {
        var author = Stored("Ana Pérez", "ana-perez", bio: null);
        await SaveAsync(author.Id, Profile(slug: "ana"));
        _redirects.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task No_se_borra_quien_firma_articulos_o_la_automatizacion()
    {
        var withArticles = Stored("Ana", "ana");
        var editorial = Stored("Equipo", "equipo", id: EditorialAuthors.EditorialGroup.Id);
        _articles.Setup(r => r.CountByAuthorAsync(It.IsAny<CancellationToken>(), It.IsAny<ArticleStatus?>()))
            .ReturnsAsync(new Dictionary<string, long> { [withArticles.Id] = 1 });
        var delete = new DeleteAuthorHandler(_authors.Object, _articles.Object, _audit.Object);

        Assert.Equal(ErrorType.Conflict, (await delete.HandleAsync(new DeleteAuthorCommand(withArticles.Id))).Error!.Type);
        Assert.Equal(ErrorType.Conflict, (await delete.HandleAsync(new DeleteAuthorCommand(editorial.Id))).Error!.Type);
        _authors.Verify(r => r.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task El_equipo_editorial_no_se_desactiva()
    {
        Stored("Equipo", "equipo", id: EditorialAuthors.EditorialGroup.Id);
        var result = await new SetAuthorActiveHandler(_authors.Object, _audit.Object, new FixedClock(Now))
            .HandleAsync(new SetAuthorActiveCommand(EditorialAuthors.EditorialGroup.Id, false));
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
    }

    [Theory]
    [InlineData("http://linkedin.com/in/ana", null)]
    [InlineData("javascript:alert(1)", null)]
    [InlineData("https://usuario@otro.example/", null)]
    [InlineData(null, "javascript:alert(1)")]
    [InlineData(null, "//otro.example/foto.webp")]
    [InlineData(null, "http://otro.example/foto.webp")]
    public void Rechaza_enlaces_que_no_son_seguros(string? profileUrl, string? photo) =>
        Assert.Throws<DomainValidationException>(() => Author.Create(
            new AuthorProfile("Ana", "ana", PhotoUrl: photo, ProfileUrls: profileUrl is null ? null : [profileUrl]), Now));

    [Fact]
    public void Un_error_no_deja_el_autor_a_medias()
    {
        var author = Author.Create(Profile(slug: "ana"), Now);
        Assert.Throws<DomainValidationException>(() => author.Update(new AuthorProfile("Otra", "otra", ProfileUrls: ["no es una url"]), Now));
        Assert.Equal("Ana Pérez", author.Name);
    }

    private async Task<ArticleDto> PrepareAsync(string? authorId, string? currentAuthorId = null)
    {
        var dto = new ArticleDto { AuthorId = authorId, Author = "Texto del formulario" };
        var writer = new ArticleWriter(_articles.Object, Mock.Of<ICategoryRepository>(), _authors.Object,
            new ContentBodySanitizer(Mock.Of<IHtmlSanitizer>(), Options.Create(new ContentSecurityOptions())));
        await writer.PrepareAsync(dto, currentAuthorId);
        return dto;
    }

    [Fact]
    public async Task El_articulo_toma_el_nombre_del_autor_elegido() =>
        Assert.Equal("Ana Pérez", (await PrepareAsync(Stored("Ana Pérez", "ana").Id)).Author);

    [Fact]
    public async Task Un_autor_desactivado_solo_mantiene_los_articulos_que_ya_firmaba()
    {
        var author = Stored("Ana Pérez", "ana");
        author.SetActive(false, Now);

        await Assert.ThrowsAsync<DomainValidationException>(() => PrepareAsync(author.Id));
        Assert.Equal("Ana Pérez", (await PrepareAsync(author.Id, author.Id)).Author);
        await Assert.ThrowsAsync<DomainValidationException>(() => PrepareAsync("a00000000000000000009999"));
    }

    [Fact]
    public async Task La_IA_firma_con_los_datos_del_panel_y_con_el_equipo_si_la_persona_esta_desactivada()
    {
        var kely = Stored("Kely P.", "kely", id: EditorialAuthors.KelyPantoja.Id);
        Stored("El equipo", "equipo", id: EditorialAuthors.EditorialGroup.Id);
        var signature = new EditorialSignature(_authors.Object);

        var article = new ArticleDto();
        await signature.ApplyAsync(article, "ayudas-y-subvenciones", null);
        Assert.Equal(("Kely P.", kely.Id), (article.Author, article.AuthorId));

        kely.SetActive(false, Now);
        await signature.ApplyAsync(article, "ayudas-y-subvenciones", null);
        Assert.Equal(("El equipo", EditorialAuthors.EditorialGroup.Id), (article.Author, article.AuthorId));
    }
}
