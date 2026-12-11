using Application.Common;
using Application.DTOs;
using Application.Media;
using paginaWeb.Components.Admin;
using paginaWeb.Helpers;

namespace Web.IntegrationTests.Medios;

/// <summary>Al elegir una imagen antigua, un texto que es el nombre del archivo no se copia como texto alternativo.</summary>
public class TextoAlternativoAlElegirImagenTests
{
    private sealed class FakeSearch(IReadOnlyList<ImageLibraryItem> items) : IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>>
    {
        public Task<Result<IReadOnlyList<ImageLibraryItem>>> HandleAsync(SearchImagesQuery query, CancellationToken ct = default) =>
            Task.FromResult<Result<IReadOnlyList<ImageLibraryItem>>>(Result<IReadOnlyList<ImageLibraryItem>>.Success(items));
    }

    private static ImageMetadataResponseDto Image(string alt) => new()
    {
        Id = "a1b2c3d4e5f6a1b2c3d4e5f6", OriginalFileName = "img_2031.jpg", Alt = alt, OriginalWidth = 800, OriginalHeight = 600,
        Variants = [new ImageVariantDto { Width = 800, Key = "images/2025/03/img_2031-ab12cd34-800.webp", PublicUrl = "/u/a.webp" }]
    };

    [Theory]
    [InlineData("img_2031", true, "")]
    [InlineData("img_2031.jpg", true, "")]
    [InlineData("Placas sobre un tejado", false, "Placas sobre un tejado")]
    public async Task El_catalogo_deja_vacio_el_texto_que_es_el_nombre_del_archivo(string alt, bool missing, string expected)
    {
        var item = new ImageLibraryItem(Image(alt), [], missing);

        var catalog = await ImageCatalogHelper.BuildAsync(new FakeSearch([item]), null);

        Assert.Equal(expected, Assert.Single(catalog).Alt);
    }

    [Theory]
    [InlineData("img_2031", null)]
    [InlineData("IMG 2031.JPG", null)]
    [InlineData("", null)]
    [InlineData("Placas sobre un tejado", "Placas sobre un tejado")]
    public void La_imagen_elegida_llega_al_editor_sin_el_nombre_del_archivo_como_texto(string alt, string? expected) =>
        Assert.Equal(expected, BlockEditor.EditorImage.From(Image(alt)).Alt);
}
