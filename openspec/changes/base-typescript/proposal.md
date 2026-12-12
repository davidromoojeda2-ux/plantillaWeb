# Proposal

## Why

Entrega 2a de `docs/plan-calculadora-solar.md`. La página de la calculadora necesita TypeScript, y hoy `package.json` solo compila Tailwind. Se prepara aparte, sin nada visible, para que la página no estrene a la vez la interfaz y su compilación. Sigue las herramientas de ADR-006 y la aprovechará el editor de bloques.

Al revisar el `Dockerfile` ha aparecido un fallo en la misma etapa: no copia `paginaWeb/Components`, aunque Tailwind busca clases ahí. El CSS de la imagen sale sin unas 55 clases que usan las pantallas Blazor del admin.

## What Changes

- **Compilación de TypeScript** con esbuild, comprobación de tipos con `tsc` y pruebas con Vitest.
- **Primer módulo**: lectura de números en formato español (`1.234,56`), que usará la calculadora. Ninguna página lo carga todavía.
- **CI**: falla si hay un error de tipos o una prueba en rojo.
- **Docker**: la imagen incluye los scripts compilados.
- **Corrección**: la etapa `frontend` copia `Components`, y el CSS de producción recupera las clases del admin.

## Capabilities

### New Capabilities

- `frontend-script-build`: compilación, comprobación y entrega de los scripts en TypeScript.

### Modified Capabilities

<!-- Ninguna. -->

## Impact

- **HTML público, URL, SEO y AdSense**: sin cambios. Ninguna instantánea debe cambiar.
- **CSS**: la imagen de producción gana unos 4 KB sin comprimir, los que faltaban para el admin.
- **Dependencias**: cuatro de desarrollo (`esbuild`, `typescript`, `vitest` y un DOM para pruebas). Nada nuevo llega al navegador.
- **Trabajo en paralelo**: comprobado el 10-12-2026, ninguna rama activa toca `Dockerfile`, `deploy.yml`, `package.json` ni `paginaWeb.csproj`.
- **Fuera de alcance**: migrar los scripts actuales de `wwwroot/js`, el editor de bloques y la página de la calculadora.

### Lista cerrada de archivos

**Nuevos**
- `paginaWeb/Scripts/calculadora/main.ts`, `numbers.ts` y `numbers.test.ts`
- `paginaWeb/tsconfig.json`, `paginaWeb/vitest.config.ts`

**Modificados**
- `paginaWeb/package.json`, `paginaWeb/pnpm-lock.yaml`, `paginaWeb/pnpm-workspace.yaml`
- `paginaWeb/paginaWeb.csproj`, `paginaWeb/Styles/tailwind.css` (excluir los scripts compilados)
- `Dockerfile`, `.dockerignore`, `.github/workflows/deploy.yml`, `.gitignore`
- `CLAUDE.md`, `FLUJO_TRABAJO_DESPLIEGUE.md`, `docs/adr/ADR-006-admin-blazor-editor-typescript.md`, `docs/plan-calculadora-solar.md`
