# Proposal

## Why

Fase 7 del plan, sección 5.2 («Autor como entidad y página pública de autor»), y problema P5: la firma se copia entera dentro de cada artículo, así que corregir una biografía obliga a editar los artículos uno a uno. Las firmas de la automatización están escritas en el código. El contenido es YMYL: Google espera saber quién firma y por qué se puede confiar en esa persona.

## What Changes

- **Autor como entidad**: nombre, dirección, persona o equipo, cargo, biografía, credenciales, perfiles y foto.
- **Gestor** en `/admin/autores` (Blazor) para administradores y editores.
- **Artículos**: se elige el autor de una lista en lugar de escribir la firma. El artículo guarda la referencia y el nombre; el resto se lee del autor.
- **Página pública** `/autores/{slug}` con la biografía, las credenciales y sus artículos publicados. Solo existe si el autor tiene biografía.
- **Migración al arrancar**: cada firma distinta de los artículos actuales pasa a ser un autor y los artículos quedan enlazados.
- **Automatización y MCP**: siguen firmando según la sección, con los datos que tenga el autor en el panel.

## Capabilities

### New Capabilities

- `authors`: autores editoriales, su gestión y su página pública.

### Modified Capabilities

<!-- Ninguna en openspec/specs. -->

## Impact

- **HTML público (intencionado)**: en el artículo, el nombre del autor y «Ver perfil» enlazan a su página; antes «Ver perfil» llevaba a una red social.
- **JSON-LD (intencionado)**: `author` apunta a la página del autor, añade cargo y perfiles (`sameAs`), y un equipo deja de declararse como `Person` y pasa a `Organization`. La página de autor declara `ProfilePage`.
- **URL**: se añade `/autores/{slug}`; ninguna cambia. El mapa `paginas.xml` incluye a los autores con biografía y artículos publicados.
- **AdSense, Consent Mode, GTM y `ads.txt`**: sin cambios.
- **MongoDB**: colección nueva `authors`; `AuthorId` en `articles`. Los campos antiguos de los artículos no se borran.
- **Fuera de alcance**: enlazar la cuenta del panel con un autor, varios autores por artículo, fuentes citadas y página de política editorial.
