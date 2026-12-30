using Application.DTOs.ContentBlocks;

namespace Application.Services;

/// <summary>Qué bloques reescribe «Corregir con IA». Los demás no se le envían y vuelven tal cual a su sitio.</summary>
public static class CorrectionScope
{
    public static bool IsPreserved(ContentBlockDto block) =>
        block is ContentImageBlockDto or ContentDocumentBlockDto or ContentDividerBlockDto
            or ContentFaqBlockDto or ContentCtaBlockDto or ContentVideoBlockDto or ContentAdBlockDto
            or ContentQuoteBlockDto { SourceUrl: not null };
}
