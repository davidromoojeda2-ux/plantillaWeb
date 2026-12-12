---
name: endpoint
description: Diseña o implementa una ruta HTTP del proyecto .NET - acción MVC pública o del admin, endpoint JSON del admin o, en el futuro, operación de la API del CMS con contrato OpenAPI. Controlador sin lógica que llama a un caso de uso, errores tipados, antiforgery y pruebas de integración. Úsala al crear o cambiar cualquier ruta (por ejemplo /endpoint articulos/{slug}).
argument-hint: <ruta o acción>
---

# /endpoint

Argumento: ruta o acción (`$ARGUMENTS`).

## 1. Diseño
- Rutas públicas en español y kebab-case (`/articulos/{slug}`, `/categoria/{slug}`). **No cambies ni retires una ruta pública existente** sin redirección 301 y aprobación (afecta al SEO).
- Admin bajo `/admin/...` con `[Authorize]`; formularios con antiforgery.
- Endpoints JSON del admin: errores como `ProblemDetails` (RFC 9457) con un `code` estable.
- La API externa del CMS (plan futuro, `docs/plan-futuro-cms-api.md`) será contrato primero con OpenAPI y versionado por URL; hasta entonces no se crean APIs públicas.

## 2. Implementación
- La acción solo valida la entrada, construye el comando o la consulta, llama al caso de uso y traduce el `Result` (vista, `NotFound`, `Redirect`, `ProblemDetails`).
- Nada de repositorios ni servicios de infraestructura en el controlador.
- SEO en páginas públicas: canonical absoluta, `title` y `description`, JSON-LD si corresponde, y entrada en el sitemap.

## 3. Pruebas
- Integración en `tests/Web.IntegrationTests`: código de respuesta, tipo de contenido, 404 y redirecciones.
- Si es una página pública principal, añádela a las instantáneas HTML.

## Criterios de terminado
- `dotnet test paginaWeb.slnx -c Release` en verde.
- Sitemaps y `robots.txt` coherentes con la ruta nueva.
