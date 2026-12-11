# Editor de bloques

Es el editor del cuerpo de los artículos y las páginas informativas. Está en `paginaWeb/Scripts/editor`, escrito en TypeScript, y se monta en la vista `_ContentBlocksEditor`. Guarda los bloques como JSON en el campo `BlocksJsonInput`, que se envía con el formulario.

## Ponerlo en marcha

El resultado compilado (`wwwroot/js/dist/editor/main.js`) no va al repositorio. `dotnet build` y `dotnet run` lo generan. Si compilas con `SkipTailwind=true`, genéralo aparte:

```powershell
cd paginaWeb
pnpm install
pnpm run build:js
```

Si al abrir un artículo solo aparece «Cargando el editor…», falta ese archivo. El texto guardado no corre peligro: sigue en el formulario y se envía sin cambios.

La imagen de Docker lo compila siempre, y la compilación falla si no encuentra ningún script.

## Cómo está repartido

| Archivo | Qué hace |
|---|---|
| `editor.ts` | Bloques, orden, volcado al campo del formulario y lo que usa la página (`focusBlock`, `markIssues`, `clearIssueMarks`, `replaceBlocks`) |
| `blocks/` | Un módulo por tipo de bloque, con la misma forma (`definition.ts`) |
| `blocks.generated.ts` | Tipos de los bloques, generados desde el servidor. No se edita a mano |
| `toolbar.ts`, `menus.ts`, `popover.ts`, `inline-toolbar.ts` | Barra del editor, menús y barra de formato |
| `history.ts`, `drag.ts`, `notices.ts`, `issues.ts` | Deshacer, arrastrar, avisos y marcas de validación |
| `richtext.ts`, `caret.ts` | Limpieza del texto con formato y posición del cursor |
| `libraries.ts` | Biblioteca de imágenes y catálogo de documentos |

## Añadir un tipo de bloque

1. En el servidor: el bloque en `Domain/ContentBlocks`, su DTO en `Application/DTOs/ContentBlocks`, la conversión, la limpieza del texto y la vista pública. El compilador y las pruebas señalan casi todos los sitios.
2. Regenera los tipos del editor:

   ```powershell
   $env:ACTUALIZAR_TIPOS_EDITOR = '1'; dotnet test tests/ContenidoBloques.Tests -c Release --filter EditorContractTests; Remove-Item Env:ACTUALIZAR_TIPOS_EDITOR
   ```

3. `pnpm run check:js` falla hasta que el tipo nuevo tenga módulo. Créalo en `blocks/` (el más corto es `divider.ts`) y añádelo a `blocks/index.ts`. Con eso ya sale en «Añadir bloque», en «Convertir en» y en el buscador.
4. Añade su caso a `editor.test.ts` y ejecuta `pnpm run test:js`.

Si alguien cambia un bloque en el servidor y olvida el paso 2, `EditorContractTests` falla.

## Qué comprobar a mano

Las pruebas usan un navegador simulado, que no reproduce la selección de texto ni el arrastre. Si tocas `inline-toolbar.ts`, `caret.ts`, `popover.ts` o `drag.ts`, pruébalo en el panel: negrita, resaltado y enlace sobre texto seleccionado, «/» en un párrafo vacío, flechas en el menú, mover un bloque con el teclado y arrastrarlo.
