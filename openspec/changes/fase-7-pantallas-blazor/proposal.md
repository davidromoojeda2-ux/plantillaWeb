# Proposal

## Why

Fase 7 del plan, sección 5.1 y ADR-006: el panel debe quedar en un solo modelo de interfaz (Blazor). Hoy conviven pantallas MVC con JavaScript en línea, ventanas emergentes hechas a mano y componentes Blazor sueltos dentro de vistas MVC. Esta entrega migra todas las pantallas que no dependen del editor de bloques ni de la biblioteca de medios.

## What Changes

- **Automatización** (panel, historial, detalle y configuración) pasa entera a Blazor. Ejecutar, detener, pausar y guardar ya no recargan la página.
- **Categorías**: alta y edición en la misma pantalla que el árbol. Las reglas, hoy repetidas en el controlador y en el componente, pasan a casos de uso.
- **Inicio**: métricas, últimas publicaciones, comentarios pendientes, grupos de WhatsApp y redes sociales.
- **Páginas informativas** (la lista), **Comentarios** y **Artículos** (la lista).
- Los textos de la configuración dicen lo que el sistema hace desde la fase 2: nada generado con IA se publica sin aprobación; los ajustes de publicación solo son una propuesta.
- **Correcciones** de fallos encontrados al migrar:
  - Editar una categoría desde la ventana del formulario de artículos ya no le cambia la dirección si no cambia el nombre.
  - Una pantalla del panel ya no se recarga sola mientras se escribe un artículo o una página.
  - La fecha elegida en una decisión pendiente se interpreta en la hora del portal, no en la del servidor.

## Capabilities

### New Capabilities

- `admin-screens`: pantallas del panel en Blazor.

### Modified Capabilities

<!-- Ninguna. -->

## Impact

- **HTML público, URL, canonical, JSON-LD y AdSense**: sin cambios.
- **Direcciones del panel**: se mantienen, salvo `/admin/categorias/nueva` y `/admin/categorias/editar/{id}`, que se integran en `/admin/categorias`.
- **Base de datos**: sin cambios.
- **Fuera de alcance**: formularios de artículo y de página (usan el editor), imágenes y documentos (van con el panel de medios), y acceso y «Mi cuenta», que siguen en MVC porque emiten la cookie de sesión.
