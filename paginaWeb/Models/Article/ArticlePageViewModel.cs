using Application.DTOs;
using Application.PublicSite;

namespace paginaWeb.Models.Article;

/// <summary>Modelo de la página de un artículo (prototipo <c>Articulo</c>).</summary>
public sealed record ArticlePageViewModel(ArticlePageData Page)
{
    public ArticleResponseDto Article => Page.Article;
    public AuthorDto Author => Page.Author;
    public CategoryResponseDto? Category => Page.Category;
    public CategoryResponseDto? Subcategory => Page.Subcategory;
    public ImageMetadataResponseDto? CoverImage => Page.CoverImage;
    public List<CommentResponseDto> Comments => Page.Comments;
    public List<ArticleResponseDto> Recommended => Page.Recommended;
    public ArticleResponseDto? Previous => Page.Previous;
    public ArticleResponseDto? Next => Page.Next;

    /// <summary>Variantes de imágenes de recomendados, adyacentes y cuerpo.</summary>
    public Dictionary<string, ImageMetadataResponseDto> Images => Page.Images;

    public List<DocumentResponseDto> Documents => Page.Documents;
    public Dictionary<string, DocumentResponseDto> BodyDocuments => Page.BodyDocuments;
    public IReadOnlyList<string> ShareNetworks => Page.ShareNetworks;
}
