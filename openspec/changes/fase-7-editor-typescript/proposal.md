# Proposal

## Why

El editor de bloques es un archivo de 3.108 líneas sin pruebas ni tipos. Los bloques nuevos del plan (FAQ, fuentes, gráfico, anuncio…) tocarían una docena de sitios de ese archivo, y nada avisa si el editor y el servidor dejan de entender lo mismo: el servidor rechaza el artículo entero al guardar.

## What Changes

- El editor pasa a módulos de TypeScript en `paginaWeb/Scripts/editor`: uno por tipo de bloque, más el núcleo, los menús y las barras (decisión D3, ADR-006).
- Los tipos de los bloques se generan desde el contrato del servidor. Una prueba falla si quedan desfasados, y el editor no compila si le falta un tipo de bloque.
- Pruebas del editor con Vitest, que antes no tenía.
- Se retira `wwwroot/js/content-blocks-editor.js`.

Para quien escribe no cambia nada: mismas funciones, mismos atajos y mismo JSON.

Fuera de este cambio: los bloques nuevos, los errores de detalle del editor actual y el paso a Blazor de los formularios de artículo y página.

## Capabilities

### New Capabilities

- `block-editor`: edición del cuerpo de artículos y páginas por bloques, y su contrato con el servidor.

### Modified Capabilities

Ninguna.

## Impact

- `paginaWeb/Scripts/editor`, las vistas `_ArticleFormScripts`, `_PageFormScripts` y `_ContentBlocksEditor`, y `tests/ContenidoBloques.Tests`.
- El HTML público no cambia.
- El editor se sirve desde `wwwroot/js/dist`, que hay que compilar: con `SkipTailwind=true` en un clon recién hecho no hay editor hasta ejecutar `pnpm run build:js`.
