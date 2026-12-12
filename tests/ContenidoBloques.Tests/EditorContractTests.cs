using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.DTOs.ContentBlocks;

namespace ContenidoBloques.Tests;

/// <summary>
/// Los tipos TypeScript del editor de bloques salen de <see cref="ContentBlockDto"/>.
/// El servidor rechaza tipos y propiedades desconocidos: si se desfasan, no se puede guardar.
/// </summary>
public sealed class EditorContractTests
{
    private const string UpdateVariable = "ACTUALIZAR_TIPOS_EDITOR";
    private static readonly NullabilityInfoContext Nullability = new();

    [Fact]
    public void Los_tipos_del_editor_coinciden_con_el_contrato_del_servidor()
    {
        var path = GeneratedFile();
        var expected = Generate();

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
            File.WriteAllText(path, expected);

        var current = File.Exists(path) ? File.ReadAllText(path).ReplaceLineEndings("\n") : string.Empty;
        Assert.True(
            expected == current,
            $"Los bloques del servidor han cambiado. Ejecuta esta prueba con {UpdateVariable}=1 " +
            "y después «pnpm run check:js» en paginaWeb/.");
    }

    private static string Generate()
    {
        var blocks = typeof(ContentBlockDto).GetCustomAttributes<JsonDerivedTypeAttribute>().ToList();
        var output = new StringBuilder(
            "// Generado por EditorContractTests desde Application/DTOs/ContentBlocks. No lo edites a mano.\n");

        var parts = new List<Type>();
        foreach (var block in blocks)
        {
            AppendInterface(output, block.DerivedType, $"  type: '{block.TypeDiscriminator}';\n");
            parts.AddRange(block.DerivedType.GetProperties().Select(property => ListItem(property.PropertyType)).OfType<Type>().Where(IsPart));
        }

        foreach (var part in parts.Distinct()) AppendInterface(output, part);

        output.Append("\nexport type Block =\n");
        output.AppendJoin("\n", blocks.Select(block => $"  | {TypeName(block.DerivedType)}"));
        return output.Append(";\n").ToString();
    }

    private static void AppendInterface(StringBuilder output, Type type, string first = "")
    {
        output.Append($"\nexport interface {TypeName(type)} {{\n{first}");
        foreach (var property in type.GetProperties())
            output.Append($"  {JsonNamingPolicy.CamelCase.ConvertName(property.Name)}: {TypeScript(property)};\n");
        output.Append("}\n");
    }

    private static Type? ListItem(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) ? type.GetGenericArguments()[0] : null;

    /// <summary>Elemento propio de un bloque, como cada pregunta de las preguntas frecuentes.</summary>
    private static bool IsPart(Type type) => type.Namespace == typeof(ContentBlockDto).Namespace;

    private static string TypeName(Type type) => type.Name["Content".Length..^"Dto".Length];

    private static string TypeScript(PropertyInfo property)
    {
        var nullable = Nullability.Create(property).ReadState == NullabilityState.Nullable;
        return TypeScript(Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType)
            + (nullable ? " | null" : string.Empty);
    }

    private static string TypeScript(Type type) => type switch
    {
        _ when type == typeof(string) => "string",
        _ when type == typeof(bool) => "boolean",
        _ when type == typeof(int) || type == typeof(decimal) => "number",
        _ when ListItem(type) is { } item => $"{TypeScript(item)}[]",
        _ when IsPart(type) => TypeName(type),
        _ => throw new NotSupportedException($"Añade a esta prueba cómo se escribe {type} en TypeScript.")
    };

    private static string GeneratedFile()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "paginaWeb.slnx")))
            folder = folder.Parent;

        Assert.NotNull(folder);
        return Path.Combine(folder.FullName, "paginaWeb", "Scripts", "editor", "blocks.generated.ts");
    }
}
