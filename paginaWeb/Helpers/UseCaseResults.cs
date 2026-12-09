using Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace paginaWeb.Helpers;

/// <summary>Traduce los errores de los casos de uso a respuestas HTTP y errores de formulario.</summary>
public static class UseCaseResults
{
    public static void AddError(this ModelStateDictionary modelState, Error error) =>
        modelState.AddModelError(error.Field ?? string.Empty, error.Message);

    /// <summary>Respuesta JSON del editor: 404 si no existe; 400 con <c>message</c> en el resto.</summary>
    public static IActionResult ToJsonError(this ControllerBase controller, Error error) =>
        error.Type == ErrorType.NotFound
            ? controller.NotFound(new { message = error.Message })
            : controller.BadRequest(new { message = error.Message });
}
