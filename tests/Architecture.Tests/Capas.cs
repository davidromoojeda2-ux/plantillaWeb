using System.Reflection;

namespace Architecture.Tests;

/// <summary>Ensamblados de cada capa, localizados por un tipo conocido de cada una.</summary>
internal static class Capas
{
    public static readonly Assembly Dominio = typeof(Domine.Entities.Article).Assembly;
    public static readonly Assembly Aplicacion = typeof(Aplication.Services.IArticleService).Assembly;
    public static readonly Assembly Infraestructura = typeof(Infrastructure.Persistence.MongoDbContext).Assembly;
    public static readonly Assembly Web = typeof(Program).Assembly;

    public const string NamespaceDominio = "Domine";
    public const string NamespaceAplicacion = "Aplication";
    public const string NamespaceInfraestructura = "Infrastructure";
}
