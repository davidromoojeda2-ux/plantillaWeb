using Application.Automation;
using Application.Common;
using Application.Interfaces;
using Application.Security;
using Application.Services;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

[Area("Admin")]
[HasPermission(Permission.AutomationRun)]
[Route("admin/automatizacion")]
public class AutomationController : Controller
{
    private readonly IAutomationService _automation;
    private readonly ICategoryService _categoryService;
    private readonly IProviderBalanceService _balances;

    public AutomationController(
        IAutomationService automation,
        ICategoryService categoryService,
        IProviderBalanceService balances)
    {
        _automation = automation;
        _categoryService = categoryService;
        _balances = balances;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var model = new AutomationIndexViewModel
        {
            Status = await _automation.GetStatusAsync(),
            RecentRuns = await _automation.GetRunsAsync(0, 10),
            PendingDecisions = await _automation.GetPendingDecisionsAsync()
        };
        return View(model);
    }

    [HttpPost("run")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Run([FromServices] ICommandHandler<StartAutomationRunCommand, bool> start)
    {
        var result = await start.HandleAsync(new StartAutomationRunCommand(), HttpContext.RequestAborted);
        if (result.IsFailure)
            TempData["Error"] = result.Error!.Message;
        else
            TempData["Success"] = "Corrida iniciada. El estado se actualiza en la barra de progreso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("stop")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Stop([FromServices] ICommandHandler<StopAutomationRunCommand, bool> stop)
    {
        var result = await stop.HandleAsync(new StopAutomationRunCommand(), HttpContext.RequestAborted);
        var stopped = result is { IsSuccess: true, Value: true };
        TempData[stopped ? "Success" : "Error"] = stopped
            ? "Deteniendo la corrida en curso…"
            : "No hay ninguna corrida en curso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("estado")]
    public async Task<IActionResult> Estado()
    {
        var status = await _automation.GetStatusAsync();
        return Json(new { running = status.IsRunning, lastRun = status.LastRun, usage = status.Usage });
    }

    [HttpGet("saldo")]
    public async Task<IActionResult> Saldo()
    {
        var balances = await _balances.GetBalancesAsync();
        return Json(balances);
    }

    [HttpPost("toggle-pausa")]
    [HasPermission(Permission.AutomationConfigure)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePause()
    {
        var settings = await _automation.GetSettingsAsync();
        settings.Paused = !settings.Paused;
        await _automation.SaveSettingsAsync(settings);

        TempData["Success"] = settings.Paused
            ? "Automatización pausada. Las corridas programadas quedan detenidas."
            : "Automatización reanudada.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet("historial")]
    public async Task<IActionResult> Historial(int page = 1)
    {
        const int pageSize = 20;
        var runs = await _automation.GetRunsAsync((page - 1) * pageSize, pageSize);
        ViewBag.Page = page;
        return View(runs);
    }

    [HttpGet("detalle/{id}")]
    public async Task<IActionResult> Detalle(string id)
    {
        var run = await _automation.GetRunAsync(id);
        if (run is null) return NotFound();
        return View(run);
    }

    [HttpGet("configuracion")]
    [HasPermission(Permission.AutomationConfigure)]
    public async Task<IActionResult> Configuracion()
    {
        var settings = await _automation.GetSettingsAsync();
        var categories = await _categoryService.GetAllAsync();
        var model = AutomationConfigViewModel.FromSettings(settings, categories);

        return View(model);
    }

    [HttpPost("configuracion")]
    [HasPermission(Permission.AutomationConfigure)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Configuracion(AutomationConfigViewModel model, bool exit = false)
    {
        var existing = await _automation.GetSettingsAsync();

        if (exit)
        {
            var errors = new List<string>();

            if (model.Enabled)
            {
                if (string.IsNullOrWhiteSpace(model.SerperApiKey) && string.IsNullOrWhiteSpace(existing.SerperApiKey))
                    errors.Add("Falta la clave de Serper.");
                if (string.IsNullOrWhiteSpace(model.AiApiKey) && string.IsNullOrWhiteSpace(existing.AiApiKey))
                    errors.Add("Falta la clave de IA.");
                if (string.IsNullOrWhiteSpace(model.BaseTopicsText))
                    errors.Add("Debes indicar al menos una temática base.");
                if (model.CategoryIds is null || model.CategoryIds.Count == 0)
                    errors.Add("Debes seleccionar al menos una categoría.");
            }

            if (errors.Count > 0)
            {
                TempData["Error"] = "Configuración incompleta: " + string.Join(" ", errors);
                model.Categories = await _categoryService.GetAllAsync();
                model.HasSerperKey = !string.IsNullOrWhiteSpace(model.SerperApiKey) || !string.IsNullOrWhiteSpace(existing.SerperApiKey);
                model.HasAiKey = !string.IsNullOrWhiteSpace(model.AiApiKey) || !string.IsNullOrWhiteSpace(existing.AiApiKey);
                return View(model);
            }
        }

        var settings = model.ToSettings(existing);
        await _automation.SaveSettingsAsync(settings);

        TempData["Success"] = exit ? "Configuración validada correctamente." : "Configuración guardada.";
        return exit ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Configuracion));
    }

    [HttpPost("decision/{runId}/{decisionId}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveDecision(string runId, string decisionId, bool continuar, DateTime? scheduledAt = null)
    {
        var run = await _automation.GetRunAsync(runId);
        var kind = run?.PendingDecisions.FirstOrDefault(d => d.Id == decisionId)?.Kind;

        try
        {
            await _automation.ResolveDecisionAsync(runId, decisionId, continuar, scheduledAt);

            TempData["Success"] = continuar
                ? (kind == AutomationDecisionKind.Validacion
                    ? "Artículo guardado aunque no cumplía los estándares."
                    : "Artículo generado a partir de la temática.")
                : (kind == AutomationDecisionKind.Validacion
                    ? "Artículo fuera de estándar descartado."
                    : "Temática omitida.");
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
