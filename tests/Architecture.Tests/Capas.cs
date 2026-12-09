using System.Reflection;

namespace Architecture.Tests;

/// <summary>Ensamblados de cada capa, localizados por un tipo conocido de cada una.</summary>
internal static class Capas
{
    public static readonly Assembly Dominio = typeof(Domain.Entities.Article).Assembly;
    public static readonly Assembly Aplicacion = typeof(Application.Services.IArticleService).Assembly;
    public static readonly Assembly Infraestructura = typeof(Infrastructure.Persistence.MongoDbContext).Assembly;
    public static readonly Assembly Web = typeof(Program).Assembly;
    public static readonly Assembly Worker = typeof(global::Worker.WorkerProgram).Assembly;

    public const string NamespaceDominio = "Domain";
    public const string NamespaceAplicacion = "Application";
    public const string NamespaceInfraestructura = "Infrastructure";
}
