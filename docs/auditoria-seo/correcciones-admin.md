# Correcciones en el admin: qué hacer, en qué orden y quién

- **Estado:** lista de trabajo, 12/12/2026. Nada de esto está hecho.
- **Por qué va aparte:** el MCP solo edita borradores y artículos en revisión (`articles_update_draft`). Los
  artículos publicados y la configuración del sitio solo se cambian desde `/admin`, y lo hace una persona.
- **Cómo se marca:** cambia `[ ]` por `[x]` y anota la fecha cuando lo hagas.

## 1. Hoy (menos de una hora, sin decisiones pendientes)

- [x] **AA4: quitar los dos enlaces a `localhost`.** Hecho el 14/12/2026. El segundo enlace apuntaba a `la-mejor-tarifa-solar-con-bateria-virtual-comparativa-de-4-opciones-reales`, que no existe, y ahora lleva al artículo indicado abajo. Ninguno de los 70 artículos publicados enlaza ya a `localhost`. En `/admin/articulos`, el artículo «¿Cuánto pagan por
  kWh de excedentes según la comercializadora?»:
  - En el párrafo que dice «puedes consultar nuestra guía sobre cómo leer tu factura de la luz con
    autoconsumo», cambia el enlace por `/articulos/como-leer-tu-factura-de-la-luz-con-autoconsumo`.
  - En el párrafo que dice «puedes consultar nuestra comparativa de la mejor tarifa solar con batería
    virtual», cambia el enlace por `/articulos/aprende-a-elegir-la-mejor-tarifa-solar-con-bateria-virtual`.
  - Comprueba después: en la página publicada, ningún enlace empieza por `http://localhost`.
- [x] **C6 / AA5: corregir la errata «tie tardan».** Hecho el 14/12/2026: la dirección antigua responde 301 a la nueva, el canonical y el sitemap usan la nueva y ningún artículo enlaza a la antigua. Título: «¿Cuánto tardan en amortizarse las placas
  solares en una vivienda?». Slug: `cuanto-tardan-en-amortizarse-las-placas-solares-en-una-vivienda`. Al
  cambiar el slug, el sistema crea la redirección 301 desde el antiguo.
- [x] **C2: corregir los enlaces internos rotos.** Hecho el 14/12/2026 en el propio texto, sin redirecciones: los
  104 enlaces de 52 artículos que apuntaban a las 20 direcciones de [content-decisions.md §2](content-decisions.md)
  llevan ya al artículo publicado. Un nuevo rastreo de las 88 páginas de los sitemaps no encuentra ningún enlace
  interno que no responda 200. Las 20 redirecciones de `/admin/redirecciones` quedan como opcionales: solo sirven
  si alguien enlaza desde fuera a esas direcciones.
- [ ] **C15: tono «amigable»** en `/admin` → Automatización, si no lo está ya.
- [ ] **SA1: perfiles sociales.** En la configuración del sitio, pon las direcciones reales de Facebook y X o
  deja vacías las redes sin perfil. Hoy apuntan a `https://www.facebook.com/` y `https://x.com/`.

Comprobación del bloque: `content_health` sin «Enlace interno roto» y `curl -I` a tres direcciones antiguas
devuelve 301.

## 2. Esta semana (editorial, sin código)

| Hecho | Id | Qué | Dónde está el detalle |
|---|---|---|---|
| [ ] | C1 | Corregir el artículo del IRPF y las frases sobre el IRPF en otros artículos (el plazo vence el 31/12/2026) | content-review §3.1 |
| [ ] | C14 | Quitar las 7 frases que dejan ver el prompt («con un tono cercano»…) | content-review §3.9 (punto «El prompt se filtra al texto») |
| [ ] | AA1 | Respuesta corta al principio de los 18 artículos con título-pregunta | [answer-map.md](answer-map.md) |
| [ ] | IA2 / C8 | Texto alternativo de las 70 portadas | [media-map.md](media-map.md) |
| [ ] | IA1 | Revisar las 66 portadas pendientes y cambiar las que no encajen (2 ya vistas: bifaciales y capacidad de batería) | [media-map.md](media-map.md) |
| [ ] | C4 / AA2 | Fuente con la página exacta y el año en cada cifra de ayudas, precios o compensación | content-review §3.3, aeo-findings A2 |

## 3. Necesitan una decisión antes

| Id | Decisión | Quién decide |
|---|---|---|
| C3 / D2 | Artículo de kits en dólares: retirarlo con 301 o reescribirlo para España | Dirección editorial |
| SA3 / DS4 | Datos del titular en el aviso legal | Titular del sitio |
| C16 / D7 | De dónde sale la experiencia propia (instalación propia, instaladores, lectores…) | Dirección editorial |
| C7 | Fusionar los artículos que se solapan (amortización, batería, seguro) | Dirección editorial, mejor con datos de Search Console (D5) |

## 4. Cambios de código (no se hacen aquí)

| Id | Estado |
|---|---|
| TA1: página menor que 1 | Hecho en la rama `proyecto-en-desarrollo`; falta desplegar |
| TA4: HEAD en rutas públicas | Hecho en la rama; falta desplegar |
| SA4: JSON-LD enlazado | Hecho en la rama (otra sesión); falta desplegar |
| C12 / AA6: enlaces fiables | Hecho en la rama: [`enlaces-fiables-en-articulos`](../../openspec/changes/enlaces-fiables-en-articulos/proposal.md); falta desplegar (tarea 5.3) |
| C17: redacción con experiencia | Propuesto: [`redaccion-con-experiencia`](../../openspec/changes/redaccion-con-experiencia/proposal.md) |
| TA2, IA5, SA2, TA6 | Sin propuesta todavía: URL únicas, página 404, `alt=""` en tarjetas, `og:type` |
| TA3, IA3, SA5, TA5, TA7 | Sin propuesta todavía |
