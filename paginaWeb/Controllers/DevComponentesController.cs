using Microsoft.AspNetCore.Mvc;

namespace paginaWeb.Controllers;

/// <summary>
/// Catálogo de componentes públicos con datos de ejemplo (ADR-005). Solo existe en desarrollo:
/// en cualquier otro entorno responde 404.
/// </summary>
public class DevComponentesController(IWebHostEnvironment environment) : Controller
{
    [HttpGet("dev/componentes")]
    public IActionResult Index() => environment.IsDevelopment() ? View() : NotFound();
}
