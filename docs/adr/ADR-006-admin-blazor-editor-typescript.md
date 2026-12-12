# ADR-006 Admin en Blazor y editor de bloques modularizado en TypeScript

| Estado | Aceptada (decisiones D2 y D3) |
|---|---|
| Fecha | 2026-12-09 |
| Referencias | Plan actual, sección 5 |

## Contexto
El admin mezcla 36 vistas MVC, 10 componentes Blazor y JavaScript con jQuery; el editor de bloques es un archivo de 3.108 líneas.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Blazor pantalla a pantalla + editor actual en módulos TypeScript | Reutiliza lo que funciona (auth, tiempo real, formato de bloques) | Migración larga | Medio |
| Mantener MVC + jQuery | Sin migración | Tres modelos de interfaz para siempre | Alto |
| Editor.js | Editor maduro | Cambiar formato y funciones actuales del editor | Medio |

## Decisión
Pantallas nuevas y reescritas en Blazor (Interactive Server) hasta retirar las vistas MVC del admin. El editor actual se divide en módulos TypeScript compilados con esbuild y probados con Vitest; Editor.js descartado.

## Consecuencias
- Tipos TypeScript generados desde los bloques del dominio.
- El editor ya está en módulos (2026-12-10, cambio `fase-7-editor-typescript`): los tipos los genera y vigila una prueba de .NET, `EditorContractTests`. Guía: `docs/operacion/editor-de-bloques.md`.
- jQuery se retira pantalla a pantalla.
- Solo quedan en MVC el acceso y «Mi cuenta», que emiten la cookie de sesión y no se migran (2026-12-11, cambios `fase-7-biblioteca-medios`, `fase-7-panel-seo` y `fase-7-formularios-blazor`). jQuery ya solo hace falta para validar esas dos.
- Las subidas siguen yendo por HTTP (`subir-ajax`) y no por el circuito: un archivo grande lo bloquearía y la subida no sobreviviría a un corte.
- Un formulario con el editor hereda de `ContentFormBase` y no escucha los cambios de su propio contenido: un cambio ajeno no puede recargar lo que alguien está escribiendo.
- Una pantalla nueva es un componente que hereda de `AdminScreenBase` y una acción en `PantallasController`; si depende de cambios ajenos, añade `CmsChangeListener`.
- Ampliación (2026-12-10, cambio `base-typescript`): las mismas herramientas sirven a la web pública, empezando por la calculadora solar. Los scripts actuales de `wwwroot/js` no se migran.
