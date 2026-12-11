using Application.Common;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace paginaWeb.Helpers;

/// <summary>Pasa los errores de los casos de uso a los errores de formulario MVC.</summary>
public static class UseCaseResults
{
    public static void AddError(this ModelStateDictionary modelState, Error error) =>
        modelState.AddModelError(error.Field ?? string.Empty, error.Message);
}
