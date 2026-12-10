using Application.ApiKeys;
using Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Mcp;

namespace paginaWeb.Areas.Admin.Controllers;

/// <summary>Claves de API para agentes (ADR-008).</summary>
[Area("Admin")]
[Authorize]
[Route("admin/claves-api")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ClavesApiController(
    IQueryHandler<GetApiKeysQuery, ApiKeysOverview> getKeys,
    TimeProvider clock,
    IConfiguration configuration) : Controller
{
    private const int MaxDays = 3650;

    [HttpGet("")]
    public Task<IActionResult> Index() => Page(new ApiKeyForm());

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        ApiKeyForm form, [FromServices] ICommandHandler<CreateApiKeyCommand, CreatedApiKey> create)
    {
        if (!ModelState.IsValid || form.ExpiresInDays is < 1 or > MaxDays)
        {
            ModelState.AddModelError(string.Empty, "Elige una caducidad de la lista.");
            return await Page(form);
        }

        DateTime? expiresAt = form.ExpiresInDays is { } days ? clock.GetUtcNow().UtcDateTime.AddDays(days) : null;
        var result = await create.HandleAsync(
            new CreateApiKeyCommand(form.Name, form.Scopes, expiresAt, User.Identity?.Name ?? string.Empty), HttpContext.RequestAborted);

        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error!.Message);
            return await Page(form);
        }

        // Se pinta aquí en vez de redirigir: TempData guardaría el secreto en una cookie.
        ModelState.Clear();
        return await Page(new ApiKeyForm(), result.Value);
    }

    [HttpPost("revocar/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revocar(string id, [FromServices] ICommandHandler<RevokeApiKeyCommand, Unit> revoke)
    {
        var result = await revoke.HandleAsync(new RevokeApiKeyCommand(id), HttpContext.RequestAborted);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Clave revocada. Ya no funciona." : result.Error!.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> Page(ApiKeyForm form, CreatedApiKey? created = null)
    {
        var overview = (await getKeys.HandleAsync(new GetApiKeysQuery(), HttpContext.RequestAborted)).Value;
        var baseUrl = configuration["Site:BaseUrl"] is { Length: > 0 } site ? site : $"{Request.Scheme}://{Request.Host}";
        return View("Index", new ApiKeysViewModel(overview, form, created, baseUrl.TrimEnd('/') + McpRegistration.Path));
    }
}
