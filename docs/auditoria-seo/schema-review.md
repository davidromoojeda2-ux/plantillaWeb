# seo-schema: datos estructurados de unautonomo.com

- **Estado:** provisional, sin revisar. No hay paquete `seo-findings.json` validado.
- **Fecha de la evidencia:** 12/12/2026. El sitio en vivo se capturó entre las 22:23 y las 22:40 UTC. La rama
  `proyecto-en-desarrollo` se revisó en el commit `d189674`.
- **Alcance:**
  - el JSON-LD de las 88 URL de los sitemaps, en vivo;
  - el JSON-LD nuevo del cambio `json-ld-entidades-enlazadas` (commit `cdb48dc`), que está en la rama y
    **todavía no se ha desplegado**;
  - la comparación de cada dato con lo que se ve en la página.
- **Responsable:** por designar (plantillas: `backend-implementer`; datos del sitio y de los autores:
  dirección editorial).
- **Siguiente destino:** las decisiones DS1–DS4 (§6).

No se ha cambiado nada en el sitio ni en el código.

## 1. Evidencia y límites

- **Inventario:** se extrajeron todos los `<script type="application/ld+json">` de las 88 capturas, se
  validó su JSON y se buscaron Microdata (`itemscope`, `itemtype`) y RDFa (`typeof`). En la rama, se leyeron
  `paginaWeb/Seo/StructuredDataBuilder.cs`, la propuesta del cambio y las instantáneas
  `tests/Web.IntegrationTests/Instantaneas/*.verified.html`.
- **Paridad:** en los 70 artículos se comparó `headline` con el H1, `description` con la metadescripción,
  las fechas con los `<time>` visibles, el autor con la firma visible, la imagen con `og:image`, la sección
  con la categoría visible y las migas con la navegación visible.
- **Documentación de Google:** el registro de controles de la herramienta está caducado (las verificaciones
  tienen más de 45 días). En su lugar se consultaron el 12/12/2026 la
  [galería de datos estructurados](https://developers.google.com/search/docs/appearance/structured-data/search-gallery),
  el [registro de cambios de la documentación](https://developers.google.com/search/updates), la entrada
  [Simplifying the search results page](https://developers.google.com/search/blog/2025/06/simplifying-search-results)
  y su [actualización de noviembre de 2025](https://developers.google.com/search/blog/2025/11/update-on-our-efforts).
- **Límites:**
  - No se ejecutó la prueba de resultados enriquecidos de Google, porque necesita un navegador con sesión.
    Queda como paso de verificación (§7).
  - Sin Search Console no se sabe qué resultados enriquecidos muestra Google hoy.
  - Que el marcado sea válido no garantiza ningún resultado enriquecido, ninguna cita en respuestas de IA ni
    ninguna posición.

## 2. Inventario en vivo

Solo hay JSON-LD: nada de Microdata ni de RDFa. Las 88 páginas tienen JSON válido.

| Plantilla | Páginas | Bloques |
|---|---|---|
| Artículo | 70 | `Organization`, `WebSite`, `NewsArticle`, `BreadcrumbList` |
| Categoría | 7 | `Organization`, `WebSite`, `CollectionPage` (con `ItemList`), `BreadcrumbList` |
| Páginas informativas | 4 | `Organization`, `WebSite`, `WebPage`, `BreadcrumbList` |
| Autor | 2 | `Organization`, `WebSite`, `ProfilePage`, `BreadcrumbList` |
| Portada | 1 | `Organization`, `WebSite` |
| Publicaciones | 1 | `Organization`, `WebSite`, `BreadcrumbList`, `CollectionPage` |
| Quiénes somos y Contacto | 2 | `Organization`, `WebSite`, `AboutPage` o `ContactPage`, `BreadcrumbList` |
| Calculadora | 1 | `Organization`, `WebSite`, `WebPage`, `BreadcrumbList` |

## 3. Paridad con lo visible (artículos)

Este es el resultado más importante: **el marcado dice lo mismo que la página.** En los 70 artículos:

| Comprobación | Resultado |
|---|---|
| `headline` igual al H1 | 70/70 |
| `description` igual a la metadescripción | 70/70 |
| `datePublished` (y `dateModified` cuando es distinta) visible en un `<time>` | 70/70 |
| Autor del marcado visible en la página | 70/70: 40 de Kely Pantoja (`Person`) y 30 de «Grupo de Redactores de unautonomo» (`Organization`) |
| Imagen igual a `og:image` | 70/70, una imagen de 1600×900 por artículo |
| Sección (`articleSection`) visible | 70/70 |
| Migas visibles que coinciden con `BreadcrumbList` | 70/70 |

Las páginas de autor declaran `ProfilePage` con la entidad del autor como `mainEntity`, que es lo que pide
Google para ese tipo. El logotipo de la organización (`/img/logos/logo.png`) responde 200, es un PNG de
512×512 y cumple el mínimo de Google.

**Matiz:** la paridad prueba que el marcado refleja la página, no que la página sea correcta. Los errores de
contenido (IRPF, kits en dólares, fechas) siguen en `content-review.md`. El marcado los reproduce fielmente,
y así debe ser.

## 4. Estado de cada tipo en Google (12/12/2026)

| Tipo o función | Estado en Google | Lo que hace el sitio | Conclusión |
|---|---|---|---|
| Article (`NewsArticle`) | Vigente | En los 70 artículos | Mantener |
| Breadcrumb | Vigente | En todas salvo la portada | Mantener |
| Organization | Vigente (logotipo y datos de la organización) | En todas | Mantener y completar con datos ciertos (S2) |
| Profile page | Vigente | En las 2 páginas de autor | Mantener |
| FAQ | **Retirada**: dejó de mostrarse el 7/5/2026 y su documentación se quitó en junio de 2026 (antes, desde 2023, solo para webs gubernamentales y de salud) | Los 70 artículos tienen una sección visible «Preguntas frecuentes» **sin** `FAQPage` | No añadir `FAQPage` para Google. Google dice que el marcado sin uso no causa problemas, pero tampoco se ve |
| Cuadro de búsqueda de sitelinks (`SearchAction`) | Retirado en noviembre de 2024 | `WebSite.potentialAction` en todas las páginas | Inofensivo; se puede dejar. El cambio de la rama ya lo decidió así |
| HowTo | Retirado en 2023 | No se usa | Correcto |

## 5. Hallazgos

### S1. Perfiles sociales de relleno en `sameAs` y en la cabecera — alta, defecto confirmado

- **Observado:** `Organization.sameAs` es `["https://www.facebook.com/", "https://x.com/"]`, las portadas de
  las redes sin ningún perfil. Los botones sociales visibles de la página apuntan a esas mismas URL.
- **Por qué importa:** `sameAs` sirve para decir a buscadores y modelos «esta organización es este perfil».
  Con las portadas de Facebook y X, la identidad de la organización queda asociada a nada, y el lector que
  pulsa el botón llega a la portada de la red social.
- **Causa:** los perfiles salen de la configuración del sitio en el admin (`SiteChrome.SocialProfiles`).
  `BuildOrganization` acepta cualquier URL no vacía.
- **Acción:**
  1. **Datos:** en el admin, poner las URL reales de los perfiles o borrar las redes que no existan. No hace
     falta desplegar nada.
  2. **Código** (opcional, defensivo): que `BuildOrganization` y la cabecera descarten las URL sin ruta (solo
     el dominio). Cambia el HTML público, así que necesita un cambio de OpenSpec pequeño.
- **Verificación:** el JSON-LD y los botones de la portada solo contienen perfiles con ruta, o ninguno.

### S2. La organización no se identifica más allá del nombre — media, oportunidad respaldada

- **Observado:** `Organization` solo lleva `name` («unautonomo»), `url` y `logo`. El aviso legal dice
  «Titular: unautonomo.com» y da un correo, sin denominación ni NIF.
- **Por qué importa:** en un portal sobre dinero y energía, la confianza depende de saber quién está detrás.
  Google admite en Organization datos como `legalName`, `email`, `address` o `foundingDate`, siempre que sean
  ciertos y visibles.
- **Límite:** no se conocen la denominación legal, el NIF ni la dirección, y **no se inventan**. Además, la Ley
  de Servicios de la Sociedad de la Información (art. 10) pide que el aviso legal identifique al titular. Es
  una cuestión legal para la dirección del sitio, no algo que resuelva el marcado.
- **Acción:** cuando el titular confirme sus datos y estén en el aviso legal, añadir `legalName`, `email` (el
  de contacto público) y `description` a `Organization`. Para el código, necesita OpenSpec.

### S3. `NewsArticle` en guías permanentes — baja, oportunidad respaldada

- **Observado:** los 70 artículos usan `NewsArticle`, incluidas guías que no caducan (cálculo de placas,
  normativa, seguros).
- **Por qué importa poco:** para Google, Article, NewsArticle y BlogPosting dan el mismo resultado de
  artículo. La diferencia es semántica: decir «noticia» de una guía es poco preciso para otros consumidores.
- **Acción:** como ya decidió el cambio de la rama (fuera de alcance), hace falta que el dominio distinga
  noticia de guía, por ejemplo con la plantilla del artículo. Se puede hacer cuando se haga la plantilla «Caso
  práctico» de `redaccion-con-experiencia`.

### S4. Entidades sueltas en vivo, ya resueltas en la rama — media, pendiente de despliegue

- **Observado en vivo:** `Organization`, `publisher` y el autor son copias sin `@id`. Nada dice que el
  `publisher` del artículo sea la organización de la página, ni que el autor del artículo sea el de su página
  de autor.
- **En la rama** (`cdb48dc`, revisado en las instantáneas):
  - `{base}/#organization` y `{base}/#website` son identificadores fijos;
  - el autor con página lleva `{url del autor}#autor`, igual en el artículo y en su `ProfilePage`;
  - `publisher` e `isPartOf` apuntan a esos identificadores.

  Solo añade propiedades; las tareas 4.1–4.4 están hechas, incluida la validación en validator.schema.org.
- **Valoración:** es correcto y es lo que hacía falta. Dos detalles menores, sin bloqueo:
  - `ProfilePage`, `CollectionPage` y `WebPage` no tienen `@id` propio, mientras que el `mainEntityOfPage` del
    artículo usa la URL como `@id`. Unificarlo (`{url}#webpage`) haría el grafo más coherente, pero no es
    necesario.
  - S1 sigue ahí, porque viene de los datos.
- **Acción:** desplegar con el PR del cambio y verificar (§7).

### S5. Detalles sin efecto en Google — baja

- `timeRequired` lleva el tiempo de lectura (`PT7M`). Schema.org lo admite («tiempo para trabajar con el
  contenido»); se puede dejar.
- Solo hay una imagen por artículo, en 16:9. Google recomienda varias proporciones (16:9, 4:3 y 1:1) para
  algunas superficies. Mejora opcional, ligada a la lane seo-images.
- La portada no declara `BreadcrumbList`. Es correcto: no tiene ruta superior.

## 6. Plan de acción y decisiones

| Id | Acción | Hallazgo | Responsable | Requisito | Verificación |
|---|---|---|---|---|---|
| SA1 | Poner los perfiles reales o quitar las redes sin perfil en el admin | S1 | Dirección editorial | Ninguno (dato) | JSON-LD y botones de la portada |
| SA2 | Descartar en el código las URL de perfil sin ruta | S1 | `backend-implementer` | OpenSpec pequeño (DS1) | Prueba de `BuildOrganization` |
| SA3 | Completar el aviso legal con la identificación del titular y después `Organization` | S2 | Titular del sitio y `backend-implementer` | Decisión legal; OpenSpec para el marcado | Aviso legal y JSON-LD con los mismos datos |
| SA4 | Desplegar `json-ld-entidades-enlazadas` | S4 | Quien abra el PR | PR aprobado | §7 |
| SA5 | Tipo de artículo según la plantilla (`Article` o `BlogPosting` para guías, `NewsArticle` para noticias) | S3 | `backend-implementer` | OpenSpec (DS2) | Instantánea del artículo |

Decisiones pendientes:

| Id | Pregunta | Propuesta |
|---|---|---|
| DS1 | ¿Basta con corregir el dato (SA1) o se añade la protección en el código (SA2)? | SA1 ya; SA2 cuando se toque la plantilla por otro motivo (por ejemplo, TA2 de la auditoría técnica) |
| DS2 | ¿Se distingue noticia de guía en el dominio? | Sí, junto con la plantilla «Caso práctico» de `redaccion-con-experiencia` |
| DS3 | ¿Se marcan las secciones de preguntas frecuentes con `FAQPage`? | No: Google ya no lo usa y no hay otro consumidor documentado que lo justifique |
| DS4 | ¿Quién firma el aviso legal y con qué datos? | Lo decide el titular. Hasta entonces, el marcado no añade datos legales |

## 7. Verificación tras desplegar

- **Universo:** una URL por plantilla (artículo de Kely Pantoja, artículo del Grupo de Redactores, categoría,
  autor, página informativa, calculadora y portada).
- **Capas:**
  1. JSON-LD entregado: extraer los bloques del HTML en vivo y comprobar `@id`, `isPartOf` y `publisher`
     según S4, y `sameAs` según S1;
  2. la [prueba de resultados enriquecidos](https://search.google.com/test/rich-results) y el
     [validador de schema.org](https://validator.schema.org/) sin errores;
  3. repetir la tabla de paridad de §3 (70/70).
- **Línea base del 12/12/2026:** la de §2 y §3; `sameAs` con las portadas de Facebook y X; sin `@id`.
- **Después:** los informes de resultados enriquecidos de Search Console (Artículos, Rutas de exploración,
  Logotipo de organización, Página de perfil) dicen si Google los procesa. No dicen si los muestra.
