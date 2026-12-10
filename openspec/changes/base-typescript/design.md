# Design

## Context

Tailwind se compila con `pnpm` antes de `Build`, en el CI y en la etapa `frontend` del `Dockerfile`. `SkipTailwind=true` lo omite, y así compilan el CI, Docker y las órdenes de `CLAUDE.md`. El CSS compilado está en el repositorio; los scripts compilados no lo estarán.

## Goals / Non-Goals

**Goals**
- Un error de tipos no llega a producción.
- Lo que funciona en local funciona en la imagen.
- Las órdenes que ya usa el equipo siguen valiendo.

**Non-Goals**
- Migrar los scripts actuales o añadir una librería de interfaz.

## Decisions

### D1. Una carpeta por página

Cada `Scripts/<página>/main.ts` es una entrada y sale como `wwwroot/js/dist/<página>/main.js`. Módulo ES, minificado y para navegadores de ES2022. Añadir una página no toca la configuración.

### D2. Tres órdenes

| Orden | Qué hace |
|---|---|
| `pnpm run build:js` | esbuild. No comprueba tipos |
| `pnpm run check:js` | `tsc --noEmit` en modo estricto |
| `pnpm run test:js` | Vitest, una pasada |

El CI ejecuta las tres. Las versiones se fijan al implementar; hay que comprobar que la de Node del CI y de Docker (22) cumple el mínimo de cada herramienta, porque algunas versiones recientes piden una 22 concreta.

### D3. Compilación desde .NET

Un objetivo `BuildScripts` ejecuta `build:js` antes de compilar. `SkipScripts` toma por defecto el valor de `SkipTailwind`: las órdenes actuales siguen sin necesitar Node.

### D4. Los compilados no van al repositorio

`wwwroot/js/dist/` se ignora en git: evita conflictos entre ramas como los que ya da `tailwind.css`. A cambio, CI y Docker deben generarlos antes de `dotnet`. Docker los pasa a la etapa de .NET igual que el CSS.

ASP.NET decide qué archivos estáticos publica al evaluar el proyecto. Si `dist` no existe en ese momento, el archivo no se publica aunque se genere después. En CI y Docker ya existe; en local, la primera ejecución lo sirve desde el disco. Por eso la comprobación definitiva se hace sobre la imagen.

### D5. Tailwind no lee los compilados

Tailwind busca clases en `wwwroot/js`. Se excluye `dist` con `@source not`: si no, el código minificado añadiría clases sueltas y el CSS cambiaría según hubiera o no scripts compilados.

### D6. Corrección del CSS de producción

Comprobado el 10-12-2026 compilando con las mismas carpetas que copia el `Dockerfile`: sin `Components` faltan unas 55 clases, entre ellas rejillas y avisos de las pantallas Blazor. Se añade esa carpeta a la etapa `frontend`. Es una línea y va en su propio commit, para poder integrarla sola si corre prisa.

## Risks / Trade-offs

- **El CI tarda más** → instalación en caché y pruebas de segundos.
- **Alguien compila en local sin Node** → con `SkipTailwind=true` todo sigue igual; solo faltaría el script.
- **`pnpm` bloquea instalaciones con scripts propios** → se permite solo `esbuild` en `pnpm-workspace.yaml`, si lo pide.

## Migration Plan

Se integra sin activar nada. Revertir es quitar el commit.
