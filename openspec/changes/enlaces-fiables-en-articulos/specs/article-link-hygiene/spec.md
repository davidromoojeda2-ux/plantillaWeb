# Spec Delta

## Purpose

Que los enlaces del cuerpo de los artículos funcionen para cualquier visitante, no dependan del entorno en el
que se escribieron y lleven a la página que respalda el dato. Cubre la normalización al guardar, los avisos
del panel SEO y la limpieza que hace la automatización antes de la revisión.

## ADDED Requirements

### Requirement: Servidores locales

El sistema MUST considerar «servidor local» los hosts `localhost`, cualquier subdominio de `.localhost`, las
direcciones IPv4 de `127.0.0.0/8`, `0.0.0.0` e IPv6 `::1`, sin importar el puerto ni el esquema. Un enlace a
un servidor local MUST tratarse como enlace interno del sitio al resolver su destino.

#### Scenario: Enlace a localhost con puerto

- **WHEN** un artículo enlaza a `http://localhost:5034/articulos/como-leer-tu-factura-de-la-luz-con-autoconsumo`
- **THEN** el sistema lo trata como un enlace interno a `/articulos/como-leer-tu-factura-de-la-luz-con-autoconsumo`

#### Scenario: Enlace a una IP pública

- **WHEN** un artículo enlaza a `https://203.0.113.10/informe`
- **THEN** el sistema lo trata como un enlace externo

### Requirement: Aviso de enlace a un servidor local

El panel SEO, el editor y `content_health` MUST mostrar un error `link-local` cuando algún enlace del cuerpo
de un artículo apunte a un servidor local. El mensaje MUST incluir el enlace y decir que ningún visitante lo
puede abrir. El error MUST salir aunque el artículo enlazado exista.

#### Scenario: Artículo publicado con enlaces a localhost

- **WHEN** `content_health` revisa un artículo publicado con dos enlaces a `http://localhost:5034/articulos/…`
- **THEN** el informe incluye un error `link-local` para ese artículo con uno de los enlaces como ejemplo

#### Scenario: Artículo sin enlaces locales

- **WHEN** un artículo solo tiene enlaces relativos y externos públicos
- **THEN** no aparece ningún aviso `link-local`

### Requirement: Enlaces propios guardados como ruta relativa

Al guardar el cuerpo de un artículo por cualquier vía (editor, MCP o automatización), el sistema MUST cambiar
cada enlace absoluto a un servidor local o al dominio público del sitio, con o sin `www`, por su ruta
relativa con la consulta y el ancla. Los enlaces externos, las anclas y los `mailto:` MUST quedar igual. Los
artículos ya guardados MUST NOT cambiar hasta que se vuelvan a guardar.

#### Scenario: Enlace a localhost al guardar

- **WHEN** se guarda un párrafo con `<a href="http://localhost:5034/articulos/x?ref=1#a">`
- **THEN** el párrafo guardado tiene `<a href="/articulos/x?ref=1#a">`

#### Scenario: Enlace absoluto al propio dominio

- **WHEN** se guarda un botón (`cta`) con la URL `https://www.unautonomo.com/calculadora-solar`
- **THEN** el botón guardado tiene la URL `/calculadora-solar`

#### Scenario: Enlace externo

- **WHEN** se guarda un párrafo con un enlace a `https://www.idae.es/ayudas-y-financiacion`
- **THEN** el enlace se guarda sin cambios

### Requirement: La automatización no deja enlaces internos inventados

Antes de dejar «En revisión» un artículo generado, la automatización MUST quitar los enlaces internos cuyo
destino no sea un artículo publicado ni una redirección, conservando el texto del enlace. El detalle de la
corrida MUST indicar, junto al artículo, cuántos enlaces se quitaron y a qué rutas apuntaban.

#### Scenario: Enlace a un slug que no existe

- **WHEN** la IA devuelve un párrafo con `<a href="/articulos/guia-que-no-existe">esta guía</a>`
- **THEN** el artículo se guarda con el texto «esta guía» sin enlace, y el detalle de la corrida menciona
  `/articulos/guia-que-no-existe`

#### Scenario: Enlace a un artículo publicado

- **WHEN** la IA enlaza a un slug de la lista de candidatos que está publicado
- **THEN** el enlace se conserva

#### Scenario: Se queda sin enlaces

- **WHEN** al quitar los inventados el artículo se queda sin ningún enlace y el plan pedía enlaces
- **THEN** la validación del artículo generado falla con «Faltan enlaces de referencia» y se aplica el
  reintento correctivo que ya existe

### Requirement: Aviso de fuente sin página concreta

El panel SEO, el editor y `content_health` MUST mostrar un aviso informativo `link-source-root` cuando un
enlace externo del cuerpo lleve a la portada de un dominio (ruta vacía o `/` y sin consulta). El aviso MUST
NOT bloquear la publicación ni contar como pendiente en los filtros del panel.

#### Scenario: Enlace a la portada del IDAE

- **WHEN** un artículo enlaza a `https://www.idae.es/` como fuente
- **THEN** aparece un aviso informativo `link-source-root` que nombra `www.idae.es`

#### Scenario: Enlace a una página concreta

- **WHEN** un artículo enlaza a `https://www.boe.es/buscar/act.php?id=BOE-A-2019-5089`
- **THEN** no aparece el aviso `link-source-root` por ese enlace
