using Application.Common;
using Application.Dashboard;
using Application.DTOs;
using Application.Interfaces;
using Application.Security;
using Application.Seo;
using Application.Services;
using CasosDeUso.Tests.Comun;
using Domain.Entities;
using Moq;

namespace CasosDeUso.Tests.Inicio;

public class DashboardTests
{
    private readonly Mock<ICommentService> _comments = new();

    private Task<Result<DashboardDto>> GetAsync(Actor actor)
    {
        var articles = new Mock<IArticleService>();
        articles.Setup(a => a.GetPublishedAsync(1, 1, It.IsAny<Application.PublicSite.ArticleListOrder>())).ReturnsAsync(([], 7));
        articles.Setup(a => a.GetAllAdminAsync(1, 5)).ReturnsAsync([new ArticleResponseDto { Id = "a1" }]);
        var categories = new Mock<ICategoryService>();
        categories.Setup(c => c.GetAllAsync()).ReturnsAsync([new CategoryResponseDto()]);
        _comments.Setup(c => c.GetPendingAsync()).ReturnsAsync([new CommentResponseDto()]);

        var repo = new Mock<IArticleRepository>();
        repo.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync([]);
        var redirects = new Mock<IRedirectRepository>();
        redirects.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var images = new Mock<IImageService>();
        images.Setup(i => i.GetVariantsDictAsync(It.IsAny<IEnumerable<string>>())).ReturnsAsync([]);
        var seo = new SeoAnalysis(repo.Object, redirects.Object, images.Object, TimeProvider.System);

        return new GetDashboardHandler(new FakeActor(actor), articles.Object, categories.Object, _comments.Object, seo)
            .HandleAsync(new GetDashboardQuery());
    }

    [Theory]
    [InlineData(AdminRole.Revisor, true)]
    [InlineData(AdminRole.Autor, false)]
    public async Task Los_comentarios_solo_llegan_a_quien_modera(AdminRole role, bool included)
    {
        var data = (await GetAsync(Actor.User("u1", "ana", role))).Value;

        Assert.Equal((7, 1), (data.PublishedArticles, data.Categories));
        Assert.Single(data.RecentArticles);
        Assert.Equal(included, data.PendingComments is not null);
        _comments.Verify(c => c.GetPendingAsync(), included ? Times.Once : Times.Never);
    }

    [Theory]
    [InlineData(AdminRole.Administrador, true)]
    [InlineData(AdminRole.Editor, true)]
    [InlineData(AdminRole.Revisor, false)]
    [InlineData(AdminRole.Autor, false)]
    public async Task El_resumen_de_salud_solo_llega_a_quien_edita_todo(AdminRole role, bool included)
    {
        var data = (await GetAsync(Actor.User("u1", "ana", role))).Value;

        Assert.Equal(included, data.Seo is not null);
    }

    [Fact]
    public async Task Sin_sesion_no_devuelve_nada() =>
        Assert.Equal(ErrorType.Forbidden, (await GetAsync(Actor.Anonymous)).Error!.Type);
}
