using Domain.Content;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.Exceptions;
using Domain.ValueObjects;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;

namespace ContenidoBloques.Tests;

/// <summary>Material de experiencia del artículo (cambio redaccion-con-experiencia).</summary>
public class MaterialDeExperienciaTests
{
    private static readonly DateTime Now = new(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc);

    private static ExperienceMaterial Material(ExperienceOrigin origin = ExperienceOrigin.Propia, bool permission = false) =>
        ExperienceMaterial.Create(
            "Casa en Getafe con 4 kWp", "El inversor se paraba al mediodía", "Tensión alta en la red", "Se ajustó el inversor",
            "Dejó de pararse", "Mide la tensión antes de cambiar nada", origin, "Marta, lectora de Getafe", permission,
            new DateOnly(2026, 6, 1), Now)!;

    [Theory]
    [InlineData(ExperienceOrigin.Lector, "lector")]
    [InlineData(ExperienceOrigin.Instalador, "instalador")]
    public void Un_caso_de_otra_persona_sin_permiso_no_se_puede_usar_y_dice_por_que(ExperienceOrigin origin, string who)
    {
        var material = Material(origin);

        Assert.False(material.IsUsable);
        Assert.Contains("permiso", material.UnusableReason);
        Assert.Contains(who, material.UnusableReason);
        Assert.True(Material(origin, permission: true).IsUsable);
    }

    [Theory]
    [InlineData(ExperienceOrigin.Propia)]
    [InlineData(ExperienceOrigin.Documento)]
    [InlineData(ExperienceOrigin.Calculadora)]
    public void Los_demas_origenes_no_necesitan_permiso(ExperienceOrigin origin)
    {
        Assert.True(Material(origin).IsUsable);
        Assert.Null(Material(origin).UnusableReason);
    }

    [Theory]
    [InlineData("", "solución", "")]
    [InlineData("situación", "", "")]
    public void Sin_la_situacion_o_sin_solucion_ni_resultado_no_se_puede_usar(string situation, string solution, string outcome)
    {
        var material = ExperienceMaterial.Create(
            situation, "problema", null, solution, outcome, null, ExperienceOrigin.Propia, null, false, null, Now)!;

        Assert.False(material.IsUsable);
    }

    [Theory]
    [InlineData("Chalet de Marta, 612 345 678", "Marta", "un teléfono")]
    [InlineData("Chalet en Getafe", "marta@example.com", "un correo electrónico")]
    public void Con_datos_personales_no_se_puede_usar_y_dice_cuales_sin_repetirlos(string situation, string attribution, string kind)
    {
        var material = ExperienceMaterial.Create(
            situation, null, null, "Se ajustó", null, null, ExperienceOrigin.Propia, attribution, false, null, Now)!;

        Assert.False(material.IsUsable);
        Assert.Contains(kind, material.UnusableReason);
        Assert.DoesNotContain("612", material.UnusableReason);
        Assert.DoesNotContain("example.com", material.UnusableReason);
    }

    [Fact]
    public void Dos_campos_seguidos_no_forman_un_telefono() =>
        Assert.True(ExperienceMaterial.Create("Pagaba 612", "345", "678", "Se ajustó", null, null, ExperienceOrigin.Propia, null, false, null, Now)!.IsUsable);

    [Fact]
    public void Sin_ningun_texto_no_hay_material() =>
        Assert.Null(ExperienceMaterial.Create(" ", null, "", null, null, null, ExperienceOrigin.Lector, " ", true, null, Now));

    [Fact]
    public void Un_texto_demasiado_largo_se_rechaza()
    {
        var ex = Assert.Throws<DomainValidationException>(() => ExperienceMaterial.Create(
            new string('a', ContentLimits.ExperienceTextMax + 1), null, null, null, null, null, ExperienceOrigin.Propia, null, false, null, Now));
        Assert.Equal(nameof(Article.Experience), ex.PropertyName);
        Assert.Contains("situación", ex.Message);

        Assert.Throws<DomainValidationException>(() => ExperienceMaterial.Create(
            "a", null, null, null, null, null, ExperienceOrigin.Propia, new string('a', ContentLimits.ExperienceAttributionMax + 1), false, null, Now));
    }

    [Fact]
    public void La_atribucion_va_en_una_sola_linea() => Assert.Equal("Marta, lectora de Getafe", ExperienceMaterial.Create(
        "a", null, null, null, null, null, ExperienceOrigin.Lector, " Marta,\n lectora\tde  Getafe ", true, null, Now)!.Attribution);

    [Fact]
    public void Editar_el_articulo_sin_tocar_el_material_conserva_su_fecha()
    {
        var before = Material();
        var same = ExperienceMaterial.Create(
            before.Situation, before.Problem, before.Diagnosis, before.Solution, before.Outcome, before.Lesson,
            before.Origin, before.Attribution, before.PermissionConfirmed, before.CaseDate, Now.AddDays(1))!;

        Assert.True(before.HasSameContent(same));
        Assert.False(before.HasSameContent(Material(ExperienceOrigin.Documento)));
        Assert.False(before.HasSameContent(null));
    }

    [Fact]
    public void Se_guarda_y_se_lee_de_Mongo()
    {
        var article = new Article { Title = "t", Slug = "s", Experience = Material(ExperienceOrigin.Lector, permission: true) };

        var bson = article.ToBsonDocument();
        var read = BsonSerializer.Deserialize<Article>(bson);

        Assert.Equal("Lector", bson["Experience"]["Origin"].AsString);
        Assert.False(bson["Experience"].AsBsonDocument.Contains("IsUsable"));
        Assert.Equal(article.Experience, read.Experience);
    }

    [Fact]
    public void Un_documento_anterior_se_lee_sin_material_y_guardarlo_no_anade_el_campo()
    {
        var bson = new Article { Title = "t", Slug = "s" }.ToBsonDocument();

        Assert.False(bson.Contains("Experience"));
        Assert.Null(BsonSerializer.Deserialize<Article>(bson).Experience);
    }

    [Fact]
    public void No_entra_en_la_busqueda()
    {
        var article = new Article
        {
            Blocks = [new ContentParagraphBlock { Text = RichText.Create("Cuerpo", "Cuerpo") }],
            Experience = Material()
        };

        Assert.Equal("Cuerpo", article.BuildSearchText());
    }
}
