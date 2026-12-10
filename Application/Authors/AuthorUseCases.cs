using Application.Common;
using Application.Content;
using Application.DTOs;
using Application.Interfaces;
using Application.Mappers;
using Application.Realtime;
using Application.Redirects;
using Application.Security;
using Application.Services;
using Domain.Content;
using Domain.Entities;

namespace Application.Authors;

/// <summary>Autor con los artículos que firma, en cualquier estado.</summary>
public sealed record AuthorListItem(AuthorDto Author, long ArticleCount, bool UsedByAutomation);

/// <summary>Autor que se puede elegir en un artículo.</summary>
public sealed record AuthorOption(string Id, string Name, bool IsActive);

[RequiresPermission(Permission.AuthorsManage)]
public sealed record GetAuthorsQuery : IQuery<IReadOnlyList<AuthorListItem>>;

/// <summary>Autores activos para el formulario del artículo, más el actual aunque esté desactivado.</summary>
public sealed record GetAuthorOptionsQuery(string? CurrentId = null) : IQuery<IReadOnlyList<AuthorOption>>;

/// <summary>Crea un autor (sin <paramref name="Id"/>) o lo edita. Sin dirección, sale del nombre.</summary>
[RequiresPermission(Permission.AuthorsManage)]
public sealed record SaveAuthorCommand(string? Id, AuthorProfile Profile) : ICommand<AuthorDto>;

[RequiresPermission(Permission.AuthorsManage)]
public sealed record SetAuthorActiveCommand(string Id, bool Active) : ICommand<Unit>;

[RequiresPermission(Permission.AuthorsManage)]
public sealed record DeleteAuthorCommand(string Id) : ICommand<Unit>;

internal sealed class GetAuthorsHandler(IAuthorRepository authors, IArticleRepository articles)
    : IQueryHandler<GetAuthorsQuery, IReadOnlyList<AuthorListItem>>
{
    public async Task<Result<IReadOnlyList<AuthorListItem>>> HandleAsync(GetAuthorsQuery query, CancellationToken ct = default)
    {
        var counts = await articles.CountByAuthorAsync(ct);
        return (await authors.GetAllAsync(ct))
            .Select(a => new AuthorListItem(
                AuthorMapper.ToDto(a), counts.GetValueOrDefault(a.Id), EditorialAuthors.IsEditorial(a.Id)))
            .ToList();
    }
}

internal sealed class GetAuthorOptionsHandler(IAuthorRepository authors)
    : IQueryHandler<GetAuthorOptionsQuery, IReadOnlyList<AuthorOption>>
{
    public async Task<Result<IReadOnlyList<AuthorOption>>> HandleAsync(GetAuthorOptionsQuery query, CancellationToken ct = default) =>
        (await authors.GetAllAsync(ct))
            .Where(a => a.IsActive || a.Id == query.CurrentId)
            .Select(a => new AuthorOption(a.Id, a.Name, a.IsActive))
            .ToList();
}

internal sealed class SaveAuthorHandler(
    IAuthorRepository authors,
    IArticleRepository articles,
    IRedirectRegistrar redirects,
    IAuditTrail audit,
    TimeProvider clock,
    ICmsChangePublisher? changes = null) : ICommandHandler<SaveAuthorCommand, AuthorDto>
{
    public async Task<Result<AuthorDto>> HandleAsync(SaveAuthorCommand command, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var profile = command.Profile with
        {
            Slug = SlugGenerator.Slugify(
                string.IsNullOrWhiteSpace(command.Profile.Slug) ? command.Profile.Name : command.Profile.Slug)
        };

        if (command.Id is null)
        {
            var created = Author.Create(profile, now);
            if (await SlugTakenAsync(created, ct) is { } conflict) return conflict;

            await authors.InsertAsync(created, ct);
            await audit.RecordAsync(AuditAction.AuthorCreated, created.Id, created.Name, ct);
            return AuthorMapper.ToDto(created);
        }

        if (await authors.GetByIdAsync(command.Id, ct) is not { } author)
            return Error.NotFound("El autor no existe.");

        var (previousName, previousSlug, wasPublic) = (author.Name, author.Slug, author.HasPublicPage);
        author.Update(profile, now);
        if (await SlugTakenAsync(author, ct) is { } taken) return taken;

        if (wasPublic && author.Slug != previousSlug)
            await redirects.SlugChangedAsync(PublicPaths.Author(previousSlug), PublicPaths.Author(author.Slug), ct);

        await authors.UpdateAsync(author, ct);
        if (author.Name != previousName)
            await articles.RenameAuthorAsync(author.Id, author.Name, ct);

        // Vacía las páginas guardadas que listan artículos, entre ellas la del autor.
        changes?.Publish(CmsModule.Articles, null, CmsChangeOperation.Updated);
        await audit.RecordAsync(AuditAction.AuthorUpdated, author.Id, author.Name, ct);
        return AuthorMapper.ToDto(author);
    }

    private async Task<Error?> SlugTakenAsync(Author author, CancellationToken ct) =>
        await authors.GetBySlugAsync(author.Slug, ct) is { } other && other.Id != author.Id
            ? Error.Conflict($"La dirección «{author.Slug}» ya es de {other.Name}.", nameof(Author.Slug))
            : null;
}

internal sealed class SetAuthorActiveHandler(IAuthorRepository authors, IAuditTrail audit, TimeProvider clock)
    : ICommandHandler<SetAuthorActiveCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(SetAuthorActiveCommand command, CancellationToken ct = default)
    {
        if (await authors.GetByIdAsync(command.Id, ct) is not { } author)
            return Error.NotFound("El autor no existe.");
        if (!command.Active && author.Id == EditorialAuthors.EditorialGroup.Id)
            return Error.Conflict("El equipo editorial firma los artículos de la automatización y no se puede desactivar.");
        if (author.IsActive == command.Active)
            return Unit.Value;

        author.SetActive(command.Active, clock.GetUtcNow().UtcDateTime);
        await authors.UpdateAsync(author, ct);
        await audit.RecordAsync(
            AuditAction.AuthorUpdated, author.Id, $"{author.Name}: {(command.Active ? "activado" : "desactivado")}", ct);
        return Unit.Value;
    }
}

internal sealed class DeleteAuthorHandler(IAuthorRepository authors, IArticleRepository articles, IAuditTrail audit)
    : ICommandHandler<DeleteAuthorCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(DeleteAuthorCommand command, CancellationToken ct = default)
    {
        if (await authors.GetByIdAsync(command.Id, ct) is not { } author)
            return Error.NotFound("El autor no existe.");
        if (EditorialAuthors.IsEditorial(author.Id))
            return Error.Conflict("La automatización firma con este autor: no se puede borrar.");
        if ((await articles.CountByAuthorAsync(ct)).GetValueOrDefault(author.Id) > 0)
            return Error.Conflict("Este autor firma artículos. Desactívalo en lugar de borrarlo.");

        await authors.DeleteAsync(author.Id, ct);
        await audit.RecordAsync(AuditAction.AuthorDeleted, author.Id, author.Name, ct);
        return Unit.Value;
    }
}
