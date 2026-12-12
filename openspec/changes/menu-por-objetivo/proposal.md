# Proposal

## Why

El menú «Categorías» muestra siete nombres sin explicar qué hay en cada uno, así que no orienta a quien llega sin conocer el sector. Además, el panel amarillo pesa más que el contenido, deja un hueco en la segunda fila y empieza 32 px a la derecha del logotipo. Con el foco en el botón, `Esc` no lo cierra y `aria-expanded` dice «false» aunque el panel se vea.

La persona eligió el 11 de diciembre de 2026 el modelo «D. Por objetivo» y sus textos, entre los cuatro de `docs/prototipos/menu-categorias/index.html`.

## What Changes

**Cambia a propósito el HTML público** de la cabecera, en todas las páginas.

- **Menú**: las categorías se agrupan por lo que el lector quiere hacer («Instalar y cuidar mis placas», «Pagar menos», «Según dónde vivo»), cada una con su icono y una frase.
- **Calculadora**: una franja al pie del menú la enlaza, si está disponible.
- **Aspecto**: panel blanco flotante en escritorio, con la página oscurecida detrás. En móvil, los mismos grupos en una lista, sin un segundo desplegable.
- **Teclado y ratón**: `Esc` cierra siempre, el estado que se anuncia es el real y el panel espera un instante antes de abrirse al pasar el ratón.
- **Admin**: cada categoría principal tiene dos campos opcionales, «Grupo del menú» y «Texto del menú».

No cambian las URL, las canonical, el JSON-LD, las metadescripciones, Consent Mode, GTM, AdSense ni `ads.txt`.

## Capabilities

### New Capabilities

- `category-menu`: menú público de categorías, su contenido y su comportamiento.
- `category-menu-settings`: datos del menú que se editan en cada categoría.

### Modified Capabilities

Ninguna.

## Impact

- **Código**: entidad, DTO, mapeo y caso de uso de categorías; servicio del menú; vista, estilos y `site.js` de la cabecera; pantalla de categorías y ventana de categorías del editor de artículos.
- **Datos**: dos campos opcionales en `categories`. Sin migración.
- **Instantáneas**: cambian todas, solo en la cabecera.
- **Después del despliegue**: alguien con permiso rellena los campos de las siete categorías en el admin. Los valores están en `design.md`.
- **Fuera de alcance**: crear o renombrar grupos desde el admin, fotos o artículos en el menú, los nombres y el orden de las categorías y el servidor MCP.
