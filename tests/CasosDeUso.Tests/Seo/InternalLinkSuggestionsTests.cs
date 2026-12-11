using Application.Seo;
using Domain.Entities;
using static CasosDeUso.Tests.Seo.SeoTestData;

namespace CasosDeUso.Tests.Seo;

public class InternalLinkSuggestionsTests
{
    private static LinkSuggestionTarget Target(string title, string? categoryId = null, string? id = null, string? slug = null, params string[] tags) =>
        new(title, tags, categoryId, id, slug);

    private static IReadOnlyList<InternalLinkSuggestion> Suggest(
        LinkSuggestionTarget target, IEnumerable<Article> published, params string[] alreadyLinked) =>
        InternalLinkSuggestions.For(target, published, alreadyLinked);

    [Fact]
    public void Sugiere_los_articulos_que_comparten_palabras_y_dice_cuales()
    {
        var result = Suggest(
            Target("Baterías para autoconsumo"),
            [Published("a", title: "Cuánto cuesta una batería solar"), Published("b", title: "Subvenciones de autoconsumo en 2026")]);

        Assert.Equal(["a", "b"], result.Select(r => r.Slug).Order().ToList());
        Assert.Equal("Comparte la palabra «baterías»", result.Single(r => r.Slug == "a").Reason);
        Assert.Equal("Comparte la palabra «autoconsumo»", result.Single(r => r.Slug == "b").Reason);
    }

    [Fact]
    public void Ignora_tildes_mayusculas_y_plurales_sencillos()
    {
        var result = Suggest(
            Target("PANELES SOLARES"),
            [Published("a", title: "Cómo limpiar un panel solar"), Published("b", title: "Inversores")]);

        var suggestion = Assert.Single(result);
        Assert.Equal("a", suggestion.Slug);
        Assert.Equal("Comparte las palabras «paneles» y «solares»", suggestion.Reason);
    }

    [Fact]
    public void Un_plural_en_es_coincide_con_su_singular_acabado_en_vocal()
    {
        var result = Suggest(Target("Los coches eléctricos"), [Published("a", title: "Un coche para la ciudad")]);

        Assert.Equal("Comparte la palabra «coches»", Assert.Single(result).Reason);
    }

    [Fact]
    public void Las_palabras_vacias_no_cuentan()
    {
        var result = Suggest(Target("Guía de la energía para el hogar"), [Published("a", title: "Qué es la tarifa de luz por horas")]);

        Assert.Empty(result);
    }

    [Fact]
    public void Las_etiquetas_tambien_cuentan_en_los_dos_lados()
    {
        var result = Suggest(
            Target("Mi instalación", tags: "hibridación"),
            [Published("a", title: "Otro tema", tags: "Hibridación"), Published("b", title: "Sin relación")]);

        Assert.Equal("a", Assert.Single(result).Slug);
    }

    [Fact]
    public void La_misma_categoria_basta_y_se_dice()
    {
        var result = Suggest(Target("Un tema", categoryId: "c1"), [Published("a", title: "Otro asunto", categoryId: "c1"), Published("b", categoryId: "c2")]);

        var suggestion = Assert.Single(result);
        Assert.Equal(("a", "Misma categoría"), (suggestion.Slug, suggestion.Reason));
    }

    [Fact]
    public void Con_palabras_y_categoria_da_los_dos_motivos_y_va_primero()
    {
        var result = Suggest(
            Target("Baterías de litio", categoryId: "c1"),
            [Published("solo-categoria", categoryId: "c1"), Published("las-dos", title: "Baterías en casa", categoryId: "c1")]);

        Assert.Equal(["las-dos", "solo-categoria"], result.Select(r => r.Slug));
        Assert.Equal("Comparte la palabra «baterías». Misma categoría", result[0].Reason);
    }

    [Fact]
    public void No_sugiere_el_propio_articulo_ni_por_id_ni_por_slug()
    {
        var propio = Published("propio", title: "Baterías para autoconsumo");

        Assert.Empty(Suggest(Target("Baterías para autoconsumo", id: propio.Id), [propio]));
        Assert.Empty(Suggest(Target("Baterías para autoconsumo", slug: "PROPIO"), [propio]));
    }

    [Fact]
    public void No_sugiere_los_que_ya_enlaza()
    {
        var result = Suggest(
            Target("Baterías para autoconsumo"),
            [Published("a", title: "Baterías de litio"), Published("b", title: "Baterías de plomo")],
            alreadyLinked: "A");

        Assert.Equal("b", Assert.Single(result).Slug);
    }

    [Fact]
    public void No_sugiere_borradores()
    {
        var borrador = Draft("baterias-borrador");
        borrador.Title = "Baterías de litio";

        var result = Suggest(Target("Baterías para autoconsumo"), [borrador]);

        Assert.Empty(result);
    }

    [Fact]
    public void Sin_coincidencias_no_rellena_con_los_mas_recientes()
    {
        var result = Suggest(Target("Baterías", categoryId: "c1"), [Published("a", title: "Impuestos"), Published("b", title: "Subvenciones")]);

        Assert.Empty(result);
    }

    [Fact]
    public void Ordena_por_coincidencias_y_respeta_el_maximo()
    {
        var published = new[]
        {
            Published("una", title: "Baterías"),
            Published("dos", title: "Baterías de litio solar"),
            Published("tres", title: "Baterías de litio y plomo")
        };

        var result = InternalLinkSuggestions.For(Target("Baterías de litio solar"), published, [], take: 2);

        Assert.Equal(["dos", "tres"], result.Select(r => r.Slug));
    }

    [Fact]
    public void Con_mas_de_tres_palabras_comunes_el_motivo_enseña_tres()
    {
        var result = Suggest(
            Target("Paneles baterías inversores cableado"),
            [Published("a", title: "Paneles baterías inversores cableado")]);

        Assert.Equal("Comparte las palabras «paneles», «baterías» y «inversores»", Assert.Single(result).Reason);
    }
}
