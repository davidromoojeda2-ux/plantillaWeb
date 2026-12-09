using Application.Interfaces;
using Microsoft.AspNetCore.Razor.TagHelpers;
using paginaWeb.Helpers;

namespace paginaWeb.TagHelpers;

/// <summary>
/// <c>&lt;safe-html html="..." /&gt;</c>: sanea al pintar el HTML enriquecido de un bloque.
/// Con <c>highlight-list-lead</c> resalta además el arranque de un elemento de lista.
/// </summary>
[HtmlTargetElement("safe-html", Attributes = "html", TagStructure = TagStructure.WithoutEndTag)]
public sealed class SafeHtmlTagHelper(IHtmlSanitizer sanitizer) : TagHelper
{
    public string? Html { get; set; }

    public bool HighlightListLead { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = null;
        var sanitized = sanitizer.Sanitize(Html);
        output.Content.SetHtmlContent(HighlightListLead
            ? ContentBlockViewHelpers.HighlightListLead(sanitized)
            : sanitized);
    }
}
