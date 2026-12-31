using Application.Interfaces;
using Application.Security;
using Application.Services;
using Domain.Content;
using Domain.Entities;
using Moq;

namespace CasosDeUso.Tests.Articulos;

/// <summary>El caso guardado puede llevar datos de otra persona: el servicio solo lo da a quien puede editar el artículo.</summary>
public class LeerElCasoTests
{
    private const string Owner = "b00000000000000000000001";
    private const string Other = "b00000000000000000000002";

    [Theory]
    [InlineData(AdminRole.Administrador, Other, true)]
    [InlineData(AdminRole.Autor, Owner, true)]
    [InlineData(AdminRole.Autor, Other, false)]
    public async Task Solo_lo_lee_quien_puede_editar_el_articulo(AdminRole role, string user, bool allowed)
    {
        var article = new Article { Id = "a1", Title = "Averías", CreatedById = Owner };
        article.Experience = ExperienceMaterial.Create(
            "Chalet", null, null, "Se ajustó", null, null, ExperienceOrigin.Propia, null, false, null, DateTime.UtcNow);
        var repository = new Mock<IArticleRepository>();
        repository.Setup(r => r.GetByIdAsync("a1")).ReturnsAsync(article);

        var experience = await new ArticleService(repository.Object).GetExperienceAsync("a1", Actor.User(user, "ana", role));

        Assert.Equal(allowed, experience is not null);
    }
}
