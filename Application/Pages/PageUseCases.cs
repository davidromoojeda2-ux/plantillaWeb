using Application.Common;
using Application.Content;
using Application.DTOs;
using Application.Security;
using Application.Services;
using Domain.Content;

namespace Application.Pages;

/// <summary>Página con lo que necesita su formulario. La marca de versión es <c>Page.UpdatedAt</c>.</summary>
public sealed record PageForEdit(PageResponseDto Page, bool IsFixed, string PublicPath);

[RequiresPermission(Permission.PagesManage)]
public sealed record GetPageForEditQuery(string Id) : IQuery<PageForEdit>;

/// <summary>
/// Crea una página (sin <paramref name="Id"/>) o la edita. Al crear, el orden pasa a ser el último; al editar se
/// conserva. Las páginas fijas no cambian de dirección ni salen en el pie. Con <paramref name="ExpectedUpdatedAt"/>
/// falla con <c>Conflict</c> en <c>UpdatedAt</c> si la página cambió desde que se abrió.
/// </summary>
[RequiresPermission(Permission.PagesManage)]
public sealed record SavePageCommand(string? Id, PageDto Values, DateTime? ExpectedUpdatedAt = null) : ICommand<PageResponseDto>
{
    public const string StaleField = "UpdatedAt";
}

internal sealed class GetPageForEditHandler(IPageService pages) : IQueryHandler<GetPageForEditQuery, PageForEdit>
{
    public async Task<Result<PageForEdit>> HandleAsync(GetPageForEditQuery query, CancellationToken ct = default)
    {
        var page = await pages.GetByIdAsync(query.Id);
        return page is null
            ? Error.NotFound("La página no existe.")
            : new PageForEdit(page, FixedPages.IsFixed(page.Slug), FixedPages.PublicPath(page.Slug));
    }
}

/// <summary>El historial, la redirección 301 al cambiar la dirección y la auditoría son del servicio de páginas.</summary>
internal sealed class SavePageHandler(IPageService pages) : ICommandHandler<SavePageCommand, PageResponseDto>
{
    public async Task<Result<PageResponseDto>> HandleAsync(SavePageCommand command, CancellationToken ct = default)
    {
        var current = command.Id is null ? null : await pages.GetByIdAsync(command.Id);
        if (command.Id is not null && current is null)
            return Error.NotFound("La página no existe.");
        if (current is not null && command.ExpectedUpdatedAt is { } expected && !Versioning.SameInstant(expected, current.UpdatedAt))
            return Error.Conflict(Versioning.StaleMessage("página"), SavePageCommand.StaleField);
        if (FieldRules.Page(command.Values, current) is { } invalid)
            return invalid;

        var values = new PageDto
        {
            Title = command.Values.Title,
            Slug = command.Values.Slug,
            Blocks = command.Values.Blocks,
            Subtitle = command.Values.Subtitle ?? string.Empty,
            Order = current?.Order ?? await NextOrderAsync(),
            ShowInFooter = command.Values.ShowInFooter && !FixedPages.IsFixed(current?.Slug ?? command.Values.Slug)
        };

        return current is null
            ? await pages.CreateAsync(values)
            : await pages.UpdateAsync(current.Id, values);
    }

    private async Task<int> NextOrderAsync()
    {
        var all = await pages.GetAllAsync();
        return all.Count == 0 ? 1 : all.Max(p => p.Order) + 1;
    }
}
