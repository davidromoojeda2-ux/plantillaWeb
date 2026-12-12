using Application.DTOs;
using Application.DTOs.ContentBlocks;
using paginaWeb.Models.Category;
using paginaWeb.Models.Home;

namespace paginaWeb.Models.Dev;

/// <summary>Datos de ejemplo del catálogo de componentes (<c>/dev/componentes</c>). No salen de desarrollo.</summary>
public static class ComponentCatalogSamples
{
    private static readonly DateTime Fecha = new(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc);

    public static ArticleResponseDto Article(int n, long views = 120) => new()
    {
        Id = $"ejemplo-{n}",
        Title = n switch
        {
            1 => "Cómo dimensionar una instalación de autoconsumo para una vivienda",
            2 => "Baterías domésticas: cuándo compensan y cuándo no",
            _ => $"Artículo de ejemplo número {n} con un título de longitud media"
        },
        Slug = $"articulo-de-ejemplo-{n}",
        Summary = "Resumen de ejemplo para comprobar cómo se ven dos o tres líneas de bajada en la tarjeta.",
        Author = "Redacción unautonomo",
        Status = "Publicado",
        PublishedAt = Fecha.AddDays(-n),
        UpdatedAt = Fecha.AddDays(-n),
        ViewCount = views,
        ReadingTimeMinutes = 4 + n,
        Tags = ["autoconsumo", "placas solares"]
    };

    public static IReadOnlyList<ArticleCardViewModel> Cards(int count) =>
        Enumerable.Range(1, count)
            .Select(n => new ArticleCardViewModel(Article(n, 100 + n * 7), null, n % 2 == 0 ? "Baterías" : "Autoconsumo"))
            .ToList();

    public static EmptyStateViewModel EmptyState => new(
        "No hay resultados",
        "Prueba con otras palabras o revisa todas las publicaciones.",
        "Ver publicaciones",
        "/publicaciones");

    public static PaginationViewModel Pagination => new(3, 8, "Index", "Publicaciones");

    public static AuthorDto Author => new()
    {
        Name = "Redacción unautonomo",
        Role = "Equipo editorial",
        Bio = "Escribimos guías prácticas sobre energía solar, baterías y autoconsumo."
    };

    public static List<CommentResponseDto> Comments =>
    [
        new() { Id = "c1", Name = "Lucía", Content = "Muy útil, justo estaba comparando presupuestos.", Status = "Aprobado", CreatedAt = Fecha },
        new() { Id = "c2", Name = "Andrés", Content = "¿Sirve igual para una casa con tejado a dos aguas?", Status = "Aprobado", CreatedAt = Fecha.AddHours(3) }
    ];

    /// <summary>Un bloque de cada tipo que no necesita imágenes ni documentos guardados.</summary>
    public static IReadOnlyList<ContentBlockDto> Blocks =>
    [
        new ContentHeadingBlockDto { Level = 2, Text = "Encabezado de sección" },
        new ContentParagraphBlockDto { Text = "Párrafo con <strong>negrita</strong>, <em>cursiva</em> y un <a href=\"/publicaciones\">enlace interno</a>." },
        new ContentBulletListBlockDto { Items = ["Potencia: lo que consumes de día.", "Orientación: sur o este-oeste.", "Sombras: revisa todo el año."] },
        new ContentOrderedListBlockDto { Items = ["Pide la factura de un año.", "Calcula el consumo diurno.", "Compara al menos tres presupuestos."] },
        new ContentQuoteBlockDto { Text = "La mejor energía es la que no se consume.", Attribution = "Refrán del sector" },
        new ContentCalloutBlockDto { Variant = "info", Title = "Dato", Text = "Las ayudas cambian según la comunidad autónoma." },
        new ContentTableBlockDto { Headers = ["Equipo", "Potencia", "Precio orientativo"], Rows = [["Panel 450 W", "0,45 kW", "120 €"], ["Inversor 3 kW", "3 kW", "650 €"]], Caption = "Tabla de ejemplo" },
        new ContentCodeBlockDto { Language = "text", Code = "kWh al año = potencia (kW) × horas solares pico × 365" },
        new ContentDividerBlockDto(),
        new ContentFaqBlockDto { Questions = [new() { Question = "¿Necesito batería?", Answer = "Depende de cuánto consumas de noche." }, new() { Question = "¿Cuánto tarda la instalación?", Answer = "Entre uno y tres días, sin contar los trámites." }] },
        new ContentCtaBlockDto { Title = "Calcula tu ahorro", Text = "Cuatro preguntas y un resultado orientativo.", ButtonText = "Abrir la calculadora", Url = "/calculadora-solar" },
        new ContentVideoBlockDto { VideoId = "M7lc1UVf-VE", Title = "Vídeo de ejemplo" }
    ];
}
