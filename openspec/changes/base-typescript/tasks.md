# Tasks

Rama: `feature/base-typescript`, desde `proyecto-en-desarrollo`. Cada tarea de código empieza por su prueba.

## 1. Corrección del CSS

- [x] 1.1 Copiar `paginaWeb/Components` en la etapa `frontend` del `Dockerfile`, en un commit propio; verificar en el CSS de la imagen una clase que solo use un componente Blazor.

## 2. Herramientas

- [x] 2.1 Añadir esbuild, TypeScript, Vitest y un DOM de pruebas con versiones fijadas; verificar que Node 22 del CI y de Docker cumple sus mínimos.
- [x] 2.2 `tsconfig.json` estricto y órdenes `build:js`, `check:js` y `test:js`; verificar que `check:js` falla con un error de tipos puesto a propósito.
- [x] 2.3 `numbers.ts` con sus pruebas primero; verificar los dos escenarios de «Números en formato español».

## 3. Integración

- [x] 3.1 Objetivo `BuildScripts` y `SkipScripts` en `paginaWeb.csproj`; verificar que la orden habitual compila sin `pnpm` en el `PATH`.
- [x] 3.2 Ignorar `wwwroot/js/dist/` en git y excluirlo de Tailwind; verificar que el CSS es idéntico con y sin esa carpeta.
- [x] 3.3 CI: comprobar, probar y compilar los scripts antes de .NET.
- [x] 3.4 Docker: copiar `Scripts` y la configuración, compilar y pasar `dist` a la etapa de .NET; verificar que la imagen sirve el módulo con 200.

## 4. Cierre

- [x] 4.1 `dotnet build` y `dotnet test` de la solución en verde, sin cambios en las instantáneas.
- [x] 4.2 Actualizar `CLAUDE.md`, `FLUJO_TRABAJO_DESPLIEGUE.md`, ADR-006 (ámbito ampliado a la web pública) y el estado en el plan de la calculadora.
