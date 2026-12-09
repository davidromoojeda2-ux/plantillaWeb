---
name: pantalla-crud
description: Construye una pantalla del admin en Blazor (Interactive Server) o una página pública en Razor MVC con componentes reutilizables, tokens de Tailwind, estados vacío, cargando y error, accesibilidad y pruebas. Úsala para cualquier pantalla nueva o cambio de pantalla (por ejemplo /pantalla-crud admin/articulos o /pantalla-crud publica/autor).
argument-hint: <admin|publica>/<pantalla>
---

# /pantalla-crud

Argumento: área y pantalla (`$ARGUMENTS`).

## Insumos
1. Cambio de OpenSpec con sus escenarios.
2. Casos de uso que la pantalla necesita (si faltan, pídelos a `backend-implementer`).
3. Skill `dominio` para textos y estados editoriales; skill `frontend-design` para piezas visuales nuevas sin salir de los tokens.

## Admin (Blazor)
```text
paginaWeb/Components/Admin/<Pantalla>/
├── <Pantalla>Page.razor        página: carga datos con casos de uso, maneja estados
├── <Pantalla>Form.razor        formulario con EditForm y validación
└── Partes reutilizables        si ya existen en otra pantalla, se extraen a Components/Admin/Shared
```
- La página llama a casos de uso; nunca a repositorios.
- Sustituye la vista MVC equivalente y retira su JavaScript con jQuery en el mismo cambio.
- Acciones destructivas con diálogo de confirmación; estados editoriales según la skill `dominio`.

## Sitio público (Razor MVC)
- Controlador fino: una consulta de página que devuelve el view model completo.
- View Component si la pieza tiene datos propios; Tag Helper si es marcado con lógica; partial si es solo marcado. Sin `@inject` de servicios en las vistas.
- Tokens de Tailwind (`brand-*`, `accent-*`); sin hexadecimales en las vistas.
- No cambies canonical, JSON-LD, Consent Mode, GTM ni AdSense sin que lo diga el cambio de OpenSpec.

## Estados obligatorios
- Cargando, vacío con la acción siguiente, error con qué pasó y cómo seguir, sin permiso.

## Pruebas
- Admin: prueba en el navegador de la pantalla (skill `webapp-testing` o navegador integrado), sin errores de consola, captura para el PR.
- Público: prueba de integración de la ruta y, si es una página principal, su instantánea HTML.
- Accesibilidad: foco visible, etiquetas en campos, contraste AA.

## Criterios de terminado
- `pnpm run build:css`, `dotnet build` y `dotnet test paginaWeb.slnx -c Release` en verde.
- Captura antes y después en el PR.
