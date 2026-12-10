using Microsoft.AspNetCore.Razor.TagHelpers;
using paginaWeb.Seo;

namespace paginaWeb.TagHelpers;

/// <summary>
/// <c>&lt;json-ld graph="..." /&gt;</c>: pinta un grafo Schema.org en un <c>script</c> seguro
/// (misma salida que <see cref="JsonLd.Render"/>).
/// </summary>
[HtmlTargetElement("json-ld", Attributes = "graph", TagStructure = TagStructure.WithoutEndTag)]
public sealed class JsonLdTagHelper : TagHelper
{
    public object? Graph { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = null;
        if (Graph is null)
        {
            output.SuppressOutput();
            return;
        }

        output.Content.SetHtmlContent(JsonLd.Render(Graph));
    }
}
