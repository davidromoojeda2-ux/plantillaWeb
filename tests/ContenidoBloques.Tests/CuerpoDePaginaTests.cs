using Application.DTOs;
using Application.DTOs.ContentBlocks;

namespace ContenidoBloques.Tests;

public class CuerpoDePaginaTests
{
    [Fact]
    public void El_cuerpo_de_una_pagina_vuelve_igual_tras_pasar_por_el_JSON_del_editor()
    {
        var page = new PageResponseDto
        {
            Id = "page-1",
            Blocks =
            [
                new ContentHeadingBlockDto { Level = 2, Text = "Sección" },
                new ContentTableBlockDto
                {
                    Headers = ["A", "B"],
                    Rows = [["1", "2"]]
                }
            ]
        };

        var roundTrip = Application.Serialization.ContentBlockJson.Deserialize(
            Application.Serialization.ContentBlockJson.Serialize(page.Blocks));

        Assert.Equal(2, roundTrip.Count);
        Assert.IsType<ContentHeadingBlockDto>(roundTrip[0]);
        var table = Assert.IsType<ContentTableBlockDto>(roundTrip[1]);
        Assert.Equal(["A", "B"], table.Headers);
        Assert.Equal(["1", "2"], table.Rows[0]);
    }
}
