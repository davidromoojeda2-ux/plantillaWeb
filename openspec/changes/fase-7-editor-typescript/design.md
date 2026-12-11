# Design

## Context

Lo usan los formularios de artículo y de página, que son vistas MVC. Desde fuera se llama a `window.contentBlocksEditor` (`focusBlock`, `markIssues`, `clearIssueMarks`, `replaceBlocks`) y el editor llama a `appConfirm`, `appPrompt`, `openMediaLibraryModalForInline` y `openDocumentPicker`. El servidor lee el JSON de `BlocksJsonInput` y rechaza propiedades y tipos desconocidos.

## Goals / Non-Goals

**Goals**
- Añadir un bloque es escribir un módulo y registrarlo.
- El compilador avisa si el editor y el servidor difieren.
- El mismo JSON y el mismo HTML del lienzo que hoy.

**Non-Goals**
- Corregir o rediseñar el editor, o sustituir `execCommand`.

## Decisions

### D1. Un módulo por bloque con una interfaz común

Cada módulo de `blocks/` reúne lo que hoy está repartido en ocho `switch`: nombre, icono, valores por defecto, normalización, controles, lectura, si tiene contenido, resumen y conversión. `blocks/index.ts` los registra en un objeto con una entrada obligatoria por tipo.

Los módulos reciben un contexto (límites, avisar, sincronizar, confirmar, abrir bibliotecas) y no conocen la clase del editor.

### D2. Tipos generados por una prueba

`EditorContractTests` recorre `ContentBlockDto` por reflexión, genera `blocks.generated.ts` y lo compara con el del repositorio. Con `ACTUALIZAR_TIPOS_EDITOR=1` lo reescribe. No hace falta una herramienta más y el CI ya ejecuta las pruebas.

### D3. Pruebas de caracterización antes de portar

Las pruebas usan solo lo que se ve desde fuera: el lienzo, los controles y el JSON. Se escriben y pasan primero contra el editor antiguo, y después contra el nuevo. Durante el cambio, otra comparación exige el mismo HTML y el mismo JSON en los dos; se retira con el archivo antiguo.

Lo que depende de un navegador real (selección, formato, menús, arrastrar) se comprueba en el panel.

### D4. Carga como módulo

`<script type="module">` se ejecuta con el documento ya leído y antes de `DOMContentLoaded`, así que el editor está listo antes que el código que lo usa. `asp-append-version` sigue funcionando.

El lienzo muestra «Cargando el editor…» hasta que arranca. Si el script falta, se ve, y el cuerpo guardado sigue intacto en el formulario.

## Risks / Trade-offs

- **Regresión en el uso diario** → D3 y prueba en el panel con artículo y página.
- **La imagen sin el script deja el panel sin editor** → Docker ya compila los scripts y falla si no encuentra ninguno. En local, la guía del editor dice cómo generarlo.

## Migration Plan

Se despliega con el resto. Revertir es restaurar el archivo antiguo y las dos vistas; el JSON es el mismo.
