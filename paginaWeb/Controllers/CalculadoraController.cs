using System.Text.Json;
using Application.Common;
using Application.Solar;
using Application.Solar.Presentation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;
using paginaWeb.Models;
using paginaWeb.Models.Calculadora;
using paginaWeb.PublicSite;
using paginaWeb.Seo;

namespace paginaWeb.Controllers;

[Route("calculadora-solar")]
public class CalculadoraController(
    IQueryHandler<GetSolarCalculatorPageQuery, SolarCalculatorPageData> calculatorPage,
    IQueryHandler<GetSolarCalculatorStatusQuery, SolarCalculatorStatus> calculatorStatus,
    IQueryHandler<EstimateSolarSavingsQuery, SolarEstimateDto> estimateSavings,
    IQueryHandler<GenerateSolarReportQuery, SolarReportFile> generateReport,
    IConfiguration configuration) : Controller
{
    public const string Path = "/calculadora-solar";

    private const long MaxAnswersBytes = 4096;

    [HttpGet("")]
    [OutputCache(PolicyName = PublicOutputCache.PaginaPublica)]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await calculatorPage.HandleAsync(new GetSolarCalculatorPageQuery(), ct);
        return result.IsSuccess ? View(result.Value.ToViewModel()) : NotFound();
    }

    /// <summary>Sin antiforgery: no hay sesión ni escribe nada. Las respuestas no se guardan ni se registran.</summary>
    [HttpPost("estimacion")]
    [Consumes("application/json")]
    [MaxBody(MaxAnswersBytes)]
    [EnableRateLimiting(SolarCalculatorRateLimit.Name)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Estimacion([FromBody] SolarEstimateInput? input, CancellationToken ct)
    {
        if (await RejectAsync(input, ct) is { } rejection)
            return rejection;

        var answers = input!.ToQuery();
        var result = await estimateSavings.HandleAsync(answers, ct);
        return result.IsSuccess
            ? Json(SolarEstimateResponse.From(result.Value, answers))
            : Invalid(result.Error!.Field, result.Error.Message);
    }

    /// <summary>Recibe las mismas respuestas y vuelve a calcular: nadie puede imprimir aquí cifras inventadas.</summary>
    [HttpPost("informe")]
    [Consumes("application/json")]
    [MaxBody(MaxAnswersBytes)]
    [EnableRateLimiting(SolarReportRateLimit.Name)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Informe([FromBody] SolarEstimateInput? input, CancellationToken ct)
    {
        if (await RejectAsync(input, ct) is { } rejection)
            return rejection;

        var result = await generateReport.HandleAsync(
            new GenerateSolarReportQuery(input!.ToQuery(), SiteUrl.Resolve(HttpContext, configuration) + Path), ct);
        return result.IsSuccess
            ? File(result.Value.Content, "application/pdf", result.Value.Name)
            : Invalid(result.Error!.Field, result.Error.Message);
    }

    /// <summary>Nulo si la calculadora está disponible y el cuerpo se entiende.</summary>
    private async Task<IActionResult?> RejectAsync(SolarEstimateInput? input, CancellationToken ct)
    {
        if (!(await calculatorStatus.HandleAsync(new GetSolarCalculatorStatusQuery(), ct)).Value.IsAvailable)
            return NotFound();
        return input is null || !ModelState.IsValid
            ? Invalid(UnreadableField(ModelState), "No hemos entendido este dato. Revísalo.")
            : null;
    }

    private BadRequestObjectResult Invalid(string? field, string message)
    {
        var problem = new ValidationProblemDetails { Status = StatusCodes.Status400BadRequest, Title = message };
        if (!string.IsNullOrEmpty(field))
            problem.Errors[JsonNamingPolicy.CamelCase.ConvertName(field)] = [message];
        return BadRequest(problem);
    }

    /// <summary>El lector de JSON nombra el campo como «$.panels»; si falla el cuerpo entero, no hay campo.</summary>
    private static string? UnreadableField(ModelStateDictionary modelState) =>
        modelState.Keys.FirstOrDefault(k => k.StartsWith("$.", StringComparison.Ordinal))?[2..];
}
