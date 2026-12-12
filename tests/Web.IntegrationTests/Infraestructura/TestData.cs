using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using MongoDB.Driver;

namespace Web.IntegrationTests.Infraestructura;

/// <summary>
/// Datos de prueba deterministas: identificadores y fechas fijos para que el HTML no cambie
/// entre ejecuciones. Las fechas son de 2025 para no coincidir nunca con el año en curso.
/// </summary>
public static class TestData
{
    public const string CategoriaSlug = "energia-solar";
    public const string CategoriaTextoMenu = "Qué placas elegir y cuánto producen";
    public const string SubcategoriaSlug = "autoconsumo";
    public const string ArticuloSlug = "como-calcular-paneles-solares";
    public const string ArticuloDestacadoSlug = "ayudas-autoconsumo-2025";
    public const string ArticuloSubcategoriaSlug = "baterias-para-autoconsumo";
    public const string BorradorSlug = "borrador-no-publicado";

    public const string CategoriaId = "c00000000000000000000001";
    public const string AutorId = "a07000000000000000000099";
    public const string AutorSlug = "redaccion-de-pruebas";
    private const string SubcategoriaId = "c00000000000000000000002";

    private static readonly DateTime Base = new(2025, 3, 10, 9, 0, 0, DateTimeKind.Utc);

    private static readonly Dictionary<string, long> SeededViews = new()
    {
        ["a00000000000000000000001"] = 120,
        ["a00000000000000000000002"] = 340,
        ["a00000000000000000000003"] = 55,
        ["a00000000000000000000004"] = 0
    };

    public static async Task SeedAsync(MongoDbContext context)
    {
        await context.Database.Client.DropDatabaseAsync(context.Database.DatabaseNamespace.DatabaseName);

        await context.Categories.InsertManyAsync(
        [
            new Category
            {
                Id = CategoriaId, Name = "Energía solar", Slug = CategoriaSlug,
                Description = "Guías prácticas sobre energía solar para hogares y autónomos.",
                MenuGroup = CategoryMenuGroup.Instalacion, MenuText = CategoriaTextoMenu,
                Order = 1, CreatedAt = Base, UpdatedAt = Base
            },
            new Category
            {
                Id = SubcategoriaId, ParentId = CategoriaId, Name = "Autoconsumo", Slug = SubcategoriaSlug,
                Description = "Instalaciones de autoconsumo y baterías.", Order = 1, CreatedAt = Base, UpdatedAt = Base
            }
        ]);

        await context.Authors.InsertOneAsync(Author.Create(
            new AuthorProfile("Redacción de pruebas", AutorSlug, AuthorKind.Equipo, "Equipo editorial",
                "Equipo que escribe y contrasta las guías de prueba."), Base, AutorId));

        await context.Articles.InsertManyAsync(
        [
            Article("a00000000000000000000001", ArticuloSlug, "Cómo calcular cuántos paneles solares necesitas",
                "Un método sencillo para dimensionar una instalación doméstica.", CategoriaId, null, featured: false, days: 0),
            Article("a00000000000000000000002", ArticuloDestacadoSlug, "Ayudas al autoconsumo en 2025",
                "Resumen de las subvenciones y deducciones disponibles.", CategoriaId, SubcategoriaId, featured: true, days: 5),
            Article("a00000000000000000000003", ArticuloSubcategoriaSlug, "Baterías para autoconsumo: cuándo compensan",
                "Qué mirar antes de añadir almacenamiento a tu instalación.", CategoriaId, SubcategoriaId, featured: false, days: 10),
            Article("a00000000000000000000004", BorradorSlug, "Borrador que no debe verse",
                "Este artículo está en borrador.", CategoriaId, null, featured: false, days: 15, status: ArticleStatus.Borrador)
        ]);

        var pages = InstitutionalPagesSeed.CreateTemplate(new Dictionary<string, string>
        {
            [InstitutionalPagesSeed.Dominio] = "unautonomo.com",
            [InstitutionalPagesSeed.RazonSocial] = "Titular de pruebas",
            [InstitutionalPagesSeed.CifNif] = "00000000T",
            [InstitutionalPagesSeed.DomicilioFiscal] = "Calle de Pruebas 1, Madrid",
            [InstitutionalPagesSeed.EmailContacto] = "contacto@example.com",
            [InstitutionalPagesSeed.FechaActualizacion] = "10 de marzo de 2025"
        });

        var index = 1;
        foreach (var page in pages)
        {
            page.Id = $"e{index++:D23}";
            page.CreatedAt = Base;
            page.UpdatedAt = Base;
        }

        await context.Pages.InsertManyAsync(pages);
        await context.SiteSettings.InsertOneAsync(new SiteSettings { UpdatedAt = Base });
    }

    public static async Task ResetViewCountsAsync(MongoDbContext context)
    {
        foreach (var (id, views) in SeededViews)
        {
            await context.Articles.UpdateOneAsync(
                a => a.Id == id,
                Builders<Article>.Update.Set(a => a.ViewCount, views));
        }
    }

    private static Article Article(
        string id, string slug, string title, string summary, string categoryId, string? subcategoryId,
        bool featured, int days, ArticleStatus status = ArticleStatus.Publicado)
    {
        var date = Base.AddDays(-days);
        var article = new Article
        {
            Id = id,
            Title = title,
            Slug = slug,
            Summary = summary,
            Author = "Redacción de pruebas",
            AuthorId = AutorId,
            CategoryId = categoryId,
            SubcategoryId = subcategoryId,
            Tags = ["solar", "autoconsumo"],
            Featured = featured,
            CreatedAt = date,
            UpdatedAt = date,
            ViewCount = SeededViews[id],
            Blocks =
            [
                new ContentParagraphBlock
                {
                    Text = RichText.Create($"<p>{summary} Texto de ejemplo para las pruebas.</p>", $"{summary} Texto de ejemplo para las pruebas.")
                },
                new ContentHeadingBlock { Level = 2, Text = PlainText.Create("Primeros pasos") },
                new ContentParagraphBlock
                {
                    Text = RichText.Create("<p>Revisa tu consumo anual y la orientación del tejado.</p>", "Revisa tu consumo anual y la orientación del tejado.")
                }
            ]
        };

        // El estado solo cambia con transiciones; se fija la fecha para que las instantáneas sean estables.
        if (status == ArticleStatus.Publicado)
            article.Publicar(date);
        else if (status != ArticleStatus.Borrador)
            throw new ArgumentOutOfRangeException(nameof(status), status, "Los datos de prueba solo siembran publicados o borradores.");
        article.UpdatedAt = date;
        article.ClearDomainEvents();

        article.ReadingTimeMinutes = Domain.Entities.Article.EstimateReadingTime(article.Blocks);
        article.SearchText = article.BuildSearchText();
        return article;
    }
}
