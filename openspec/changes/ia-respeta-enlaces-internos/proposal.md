## Why

La corrección con IA del editor de artículos trataba igual los enlaces internos (rutas del propio sitio) y los externos: proponía quitarlos o cambiarlos, y podía inventar enlaces a artículos que no existen. Este trabajo se hizo sin commit en el worktree `jolly-falcon` sobre el código anterior a la fase 2 y aquí se porta a los casos de uso de `Application/Articles`.

## What Changes

- `ArticleFormValidator` distingue enlaces internos (`IsInternalLink`) y quita los enlaces internos nuevos a artículos inexistentes (`RemoveUnknownInternalLinks`).
- La validación indica qué enlaces son internos (`isInternal` en la respuesta JSON del admin).
- La corrección con IA solo recibe y propone cambios para enlaces externos caídos; conserva los internos existentes y elimina los internos que invente.
- Quitar enlaces caídos y aplicar cambios de enlaces ignoran siempre los internos y solo tocan los externos caídos de verdad.
- El prompt del corrector pide conservar los enlaces internos.
- No cambia el HTML público.

## Capabilities

### New Capabilities
- `ai-link-correction`: tratamiento de enlaces internos y externos en la corrección con IA del editor.

## Impact

Archivos (lista cerrada):
- `Application/Services/ArticleFormValidator.cs`
- `Application/Articles/ArticleAiUseCases.cs`
- `Application/Articles/ArticleLinkUseCases.cs`
- `Infrastructure/Ai/OpenAiCompatibleArticleCorrector.cs`
- `paginaWeb/Areas/Admin/Controllers/ArticulosIaController.cs`
- `paginaWeb/Areas/Admin/Models/ArticleValidationRequest.cs`
- `paginaWeb/Areas/Admin/Views/Articulos/_ArticleFormScripts.cshtml`
- `tests/ContenidoBloques.Tests/ArticleFormValidatorTests.cs`
- `tests/CasosDeUso.Tests/Articulos/EnlacesInternosTests.cs` (nuevo)
