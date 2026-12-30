using System.ComponentModel;
using Application.Agents;
using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace paginaWeb.Mcp;

/// <summary>Borrador guardado y dirección del admin donde una persona lo revisa.</summary>
public sealed record SavedDraft(string Id, string Slug, string Status, string ReviewPath)
{
    public static SavedDraft From(AgentArticle article) =>
        new(article.Id, article.Slug, article.Status, $"/admin/articulos/editar/{article.Id}");
}

[McpServerToolType]
[Authorize(Policy = ApiScopes.ContentWrite)]
public sealed class ContentWriteTools
{
    private const string BlocksHelp =
        "Cuerpo del artículo como lista de bloques tipados. Los textos admiten HTML en línea (strong, em, a). Los encabezados empiezan en el nivel 2. " +
        "Usa faq para preguntas frecuentes, cta para un botón (ruta del sitio o https), video para YouTube (dirección o identificador) y sourceUrl para la fuente de una cita.";

    private const string ExperienceHelp =
        "Opcional. Caso real que te ha contado una persona, nunca inventado ni supuesto. Es privado: no se publica, sirve para redactar el caso y para revisarlo en el admin. ";

    [McpServerTool(Name = "articles_create_draft", Title = "Crear un borrador", Destructive = false, OpenWorld = false)]
    [Description("Crea un artículo «En revisión». No se publica: una persona lo revisa en el admin.")]
    public static async Task<SavedDraft> CreateDraft(
        ICommandHandler<CreateAgentDraftCommand, AgentArticle> handler,
        [Description("Entre 5 y 250 caracteres; recomendado hasta 65.")] string title,
        [Description("Entre 20 y 500 caracteres; recomendado entre 70 y 160, se usa como metadescripción.")] string summary,
        [Description(BlocksHelp)] IReadOnlyList<ContentBlockDto> blocks,
        [Description("Id o slug de la categoría o subcategoría.")] string category,
        [Description("Opcional; por defecto sale del título.")] string? slug = null,
        [Description("Hasta 10.")] IReadOnlyList<string>? tags = null,
        [Description("Id de una imagen de la biblioteca (media_import_from_url).")] string? coverImageId = null,
        [Description(ExperienceHelp)] ExperienceMaterialDto? experience = null,
        CancellationToken ct = default) =>
        SavedDraft.From((await handler.HandleAsync(
            new CreateAgentDraftCommand(new AgentDraft(title, summary, blocks, category, slug, tags, coverImageId, experience)), ct)).Unwrap());

    [McpServerTool(Name = "articles_update_draft", Title = "Editar un borrador", Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Edita un artículo en borrador o en revisión y lo deja «En revisión»; si ya estaba aprobado, hay que aprobarlo otra vez. Solo cambia lo que envíes; blocks sustituye el cuerpo entero.")]
    public static async Task<SavedDraft> UpdateDraft(
        ICommandHandler<UpdateAgentDraftCommand, AgentArticle> handler,
        [Description("Id del artículo.")] string id,
        string? title = null,
        string? summary = null,
        [Description(BlocksHelp)] IReadOnlyList<ContentBlockDto>? blocks = null,
        [Description("Id o slug de la categoría o subcategoría.")] string? category = null,
        string? slug = null,
        IReadOnlyList<string>? tags = null,
        string? coverImageId = null,
        [Description(ExperienceHelp + "Sustituye el material entero; sin enviarlo, se conserva el que haya.")] ExperienceMaterialDto? experience = null,
        CancellationToken ct = default) =>
        SavedDraft.From((await handler.HandleAsync(
            new UpdateAgentDraftCommand(id, new AgentDraft(title, summary, blocks, category, slug, tags, coverImageId, experience)), ct)).Unwrap());

    [McpServerTool(Name = "media_import_from_url", Title = "Importar una imagen", Destructive = false, OpenWorld = true)]
    [Description("Descarga una imagen pública (https, hasta 10 MB) a la biblioteca y devuelve su id. Usa solo imágenes con licencia para publicarlas.")]
    public static async Task<ImportedImage> ImportMedia(
        ICommandHandler<ImportImageCommand, ImportedImage> handler,
        string url,
        [Description("Descripción de la imagen para accesibilidad, en español.")] string alt,
        [Description("Nombre en la biblioteca; no puede repetirse.")] string? name = null,
        CancellationToken ct = default) =>
        (await handler.HandleAsync(new ImportImageCommand(url, alt, name), ct)).Unwrap();
}
