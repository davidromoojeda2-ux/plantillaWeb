using System.Net;
using System.Text.RegularExpressions;
using Application.Content;
using Domain.Content;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using MongoDB.Driver;

namespace Infrastructure.Persistence;

/// <summary>
/// Texto inicial de «Quiénes somos» y «Contacto». Se crea al arrancar si falta; después se edita
/// desde el admin y no se vuelve a tocar.
/// </summary>
public static class FixedPagesSeed
{
    /// <returns>Número de páginas creadas.</returns>
    public static async Task<int> EnsureAsync(
        MongoDbContext context,
        string? contactEmail,
        CancellationToken cancellationToken = default)
    {
        var inserted = 0;
        foreach (var page in Create(contactEmail))
        {
            var exists = await context.Pages.Find(p => p.Slug == page.Slug).AnyAsync(cancellationToken);
            if (exists) continue;

            page.ValidarInvariantes();
            try
            {
                await context.Pages.InsertOneAsync(page, cancellationToken: cancellationToken);
                inserted++;
            }
            catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
            {
                // Otra instancia que arrancaba a la vez la creó antes.
            }
        }

        return inserted;
    }

    public static IReadOnlyList<InformativePage> Create(string? contactEmail) =>
        [QuienesSomos(), Contacto(contactEmail)];

    private static InformativePage QuienesSomos() => new()
    {
        Title = "Quiénes somos",
        Slug = FixedPages.QuienesSomos,
        Subtitle = "Un portal independiente de divulgación sobre energía solar, baterías y autoconsumo en España.",
        Order = 5,
        ShowInFooter = false,
        Blocks =
        [
            Heading("Nuestro propósito"),
            Paragraph("<strong>unautonomo</strong> nace para que cualquier persona, comunidad de vecinos o pequeño negocio pueda entender la energía solar sin letra pequeña. Explicamos cuánto cuesta una instalación, cómo se amortiza, qué ayudas y bonificaciones existen en cada comunidad autónoma y qué trámites hay que hacer para producir y aprovechar tu propia energía."),

            Heading("Qué encontrarás"),
            Bullets(
                "Guías prácticas sobre placas solares, baterías, inversores y mantenimiento.",
                "Información sobre ayudas, subvenciones y bonificaciones de IBI, ICIO e IRPF.",
                "Comparativas de equipos y tarifas para vender o compensar excedentes.",
                "Guías por comunidad autónoma y para comunidades de vecinos."),

            Heading("Equipo editorial"),
            Paragraph("Los artículos del portal los firman las siguientes personas y equipos:"),
            .. Author(EditorialAuthors.KelyPantoja),
            .. Author(EditorialAuthors.EditorialGroup),

            Heading("Cómo trabajamos"),
            Bullets(
                "Consultamos fuentes oficiales, como el BOE, el IDAE, las convocatorias autonómicas y las ordenanzas municipales.",
                "Indicamos la fecha de publicación de cada artículo y lo actualizamos cuando cambian las ayudas, los precios o la normativa.",
                "Las cifras de producción, ahorro o amortización son orientativas: cada vivienda es distinta y recomendamos consultar con un instalador cualificado."),

            Heading("Cómo nos financiamos"),
            Paragraph("El acceso a todos los contenidos es gratuito. El portal se financia con publicidad servida por Google AdSense, que se muestra identificada como anuncio y separada del contenido editorial. Puedes consultar cómo se usan las cookies publicitarias en la <a href=\"/info/politica-de-cookies\">Política de cookies</a>."),

            Heading("Contacto"),
            Paragraph("¿Has encontrado un error, quieres proponer un tema o tienes una consulta? Escríbenos desde la página de <a href=\"/contacto\">contacto</a>.")
        ]
    };

    private static InformativePage Contacto(string? contactEmail) => new()
    {
        Title = "Contacto",
        Slug = FixedPages.Contacto,
        Subtitle = "Escríbenos para consultas, correcciones, propuestas de temas o el ejercicio de tus derechos de privacidad.",
        Order = 6,
        ShowInFooter = false,
        Blocks =
        [
            .. Email(contactEmail),

            Heading("¿Sobre qué puedes escribirnos?"),
            Bullets(
                "<strong>Correcciones:</strong> si un dato, una ayuda o un precio ha cambiado, indícanos el artículo y la fuente.",
                "<strong>Propuestas de temas:</strong> dudas sobre placas, baterías, trámites o ayudas que te gustaría que tratemos.",
                "<strong>Privacidad:</strong> ejercicio de tus derechos de acceso, rectificación, supresión u oposición, según la <a href=\"/info/politica-de-privacidad\">Política de privacidad</a>.",
                "<strong>Publicidad y colaboraciones:</strong> consultas comerciales sobre el portal."),

            Heading("Antes de escribir"),
            Paragraph("Nuestros contenidos son divulgativos y no sustituyen el asesoramiento de un instalador o asesor cualificado, por lo que no podemos hacer presupuestos ni estudios personalizados. Puedes consultar la información sobre el titular del sitio en el <a href=\"/info/aviso-legal\">Aviso legal</a> y conocer al equipo en <a href=\"/quienes-somos\">Quiénes somos</a>.")
        ]
    };

    private static IEnumerable<ContentBlock> Email(string? contactEmail)
    {
        if (string.IsNullOrWhiteSpace(contactEmail)) yield break;

        var email = WebUtility.HtmlEncode(contactEmail.Trim());
        yield return new ContentCalloutBlock
        {
            Variant = CalloutVariant.Info,
            Title = PlainText.Create("Correo electrónico"),
            Text = Rich($"Escríbenos a <a href=\"mailto:{email}\">{email}</a>. Es la vía principal de contacto y respondemos normalmente en un plazo de 2 a 3 días laborables.")
        };
    }

    private static IEnumerable<ContentBlock> Author(EditorialAuthorProfile author) =>
    [
        Heading(author.Name, level: 3),
        Paragraph($"<strong>{WebUtility.HtmlEncode(author.Role)}.</strong> {WebUtility.HtmlEncode(author.Bio)}")
    ];

    private static ContentHeadingBlock Heading(string text, int level = 2) =>
        new() { Level = level, Text = PlainText.Create(text) };

    private static ContentParagraphBlock Paragraph(string html) => new() { Text = Rich(html) };

    private static ContentBulletListBlock Bullets(params string[] items) =>
        new() { Items = items.Select(Rich).ToList() };

    private static RichText Rich(string html) =>
        RichText.Create(html, WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", string.Empty)).Trim());
}
