using Application.DTOs.ContentBlocks;
using paginaWeb.Helpers;

namespace ContenidoBloques.Tests;

/// <summary>Posición del anuncio dentro del cuerpo del artículo (cambio fase-6-diseno-publico).</summary>
public class AdPositionTests
{
    [Theory]
    [InlineData("phphp", null)]          // dos secciones: sin anuncio
    [InlineData("h3p3p3", null)]         // los subtítulos no cuentan
    [InlineData("hphphp", 2)]
    [InlineData("phppphphp", 5)]
    [InlineData("hhhpppppp", 2)]         // nunca la primera sección
    public void Va_ante_la_seccion_mas_cercana_a_la_mitad(string cuerpo, int? esperado)
    {
        var blocks = cuerpo.Select<char, ContentBlockDto>(c => c switch
        {
            'h' => new ContentHeadingBlockDto { Level = 2, Text = "Sección" },
            '3' => new ContentHeadingBlockDto { Level = 3, Text = "Subtítulo" },
            _ => new ContentParagraphBlockDto()
        }).ToList();

        Assert.Equal(esperado, ContentBlockViewHelpers.AdPosition(blocks));
    }
}
