# seo-technical: hallazgos técnicos de unautonomo.com

- **Estado:** provisional. Nadie la ha revisado todavía y no hay paquete `seo-findings.json` validado.
- **Fecha de la evidencia:** 12/12/2026, entre las 22:23 y las 22:40 UTC.
- **Alcance:** host `unautonomo.com` y sus variantes (`www`, `http`); las 88 URL de los sitemaps; variantes de
  URL, paginación, búsqueda, errores y recursos estáticos. Contraste con el código de esta rama
  (`proyecto-en-desarrollo`, commit `1feca39`).
- **Responsable:** por designar (técnico: `backend-implementer` y `devops-agent`; seguridad:
  `security-reviewer`).
- **Siguiente destino:** las decisiones DT1–DT4 (§5). Después, los cambios de OpenSpec y las tareas de
  infraestructura.

Nada de esta revisión se ha cambiado en el sitio ni en el código.

## 1. Evidencia y límites

| Capa | Qué se capturó | Cómo |
|---|---|---|
| HTTP | Estado, `Location`, cabeceras, tipo y tamaño de la portada, `robots.txt`, `sitemap.xml`, los 3 sitemaps hijos, `ads.txt`, `favicon.ico`, `/admin`, 404 y variantes de URL | `curl` desde un único equipo de la red del responsable, con un User-Agent de auditoría y 0,3 s de pausa entre URL |
| HTML sin ejecutar | `<head>` (title, canonical, robots, viewport, iconos, Open Graph), H1, imágenes y scripts de las 88 URL de los sitemaps | Análisis con expresiones regulares de las capturas |
| Código | Middleware (`paginaWeb/Program.cs`), canonical (`paginaWeb/Seo/CanonicalUrl.cs`, `_Head.cshtml`), controladores públicos, consultas de paginación (`Application/PublicSite`) y CSP (`PublicAdvertising.cs`) | Lectura del código |

Límites:

- No hay datos de Search Console, de CrUX ni de registros del servidor. Ningún hallazgo dice nada sobre
  rastreo, indexación ni posiciones. Solo describe cómo responde el sitio.
- El sitio se renderiza en el servidor: el HTML sin ejecutar ya contiene title, canonical, robots y contenido.
  No hizo falta una captura con JavaScript, salvo para el carrusel de la portada (las diapositivas 2 a 5 se
  cargan con `data-src`).
- El `curl` instalado no admite HTTP/2. No queda comprobada la versión del protocolo; el servidor anuncia
  HTTP/3 (`Alt-Svc: h3`).
- Los tiempos se midieron desde un solo punto. TTFB medio de las 88 URL: 0,67 s, con conexión, TLS y DNS
  incluidos; `robots.txt` tarda 0,44 s en total. Es una referencia de laboratorio, no un dato de campo.
- Las capturas están en el directorio temporal de la sesión, fuera del repositorio, y pueden borrarse. Para
  repetirlas, basta con los comandos de §6.
- Otra sesión está cambiando en local el JSON-LD (`paginaWeb/Seo/StructuredDataBuilder.cs`, cambio
  `json-ld-entidades-enlazadas`). Esta revisión no evalúa los datos estructurados: eso es la lane seo-schema.

## 2. Lo que está bien

- `http://` y `www` redirigen con 301 a `https://unautonomo.com/`.
- `robots.txt` (text/plain, UTF-8) permite todo menos `/admin`, y declara el índice de sitemaps.
- Índice de sitemaps con 3 sitemaps hijos y 88 URL (11 páginas, 70 artículos, 7 categorías). **Las 88
  responden 200**, su canonical coincide exactamente con la `<loc>` y ninguna tiene `noindex`. Todas tienen un
  solo H1, `lang="es"` y `viewport`.
- La búsqueda (`/buscar?q=` → 302 → `/publicaciones?q=`) lleva `noindex, follow` y canonical a
  `/publicaciones`.
- Los parámetros de seguimiento se quitan del canonical (`?utm_source=x` → URL limpia).
- `/admin` redirige al login (302) y está bloqueado en `robots.txt`. Una página inexistente devuelve 404, no
  200.
- El HTML va comprimido con Brotli. CSS y JS llevan versión en la URL y caché de 7 días; las imágenes subidas
  llevan caché de un año, `immutable`.
- Las imágenes de portada tienen `preload` y `fetchpriority="high"`, `srcset` en WebP y `width`/`height` en
  todas salvo las 5 diapositivas del carrusel de la portada.
- Las fuentes de Google usan `display=swap`.
- La paginación usa enlaces `<a href>` rastreables, y las páginas 2 y siguientes llevan canonical propio, como
  recomienda Google.

## 3. Hallazgos

Prioridad según el efecto en lectores y buscadores y el esfuerzo. Clasificación: **defecto confirmado**,
**oportunidad respaldada**, **sin verificar**.

### T1. Página 0 o negativa: error 500 — alta, defecto confirmado

- **Observado:** `/publicaciones?page=0`, `?page=-1`, `/categoria/placas-solares?page=0` y
  `/publicaciones?q=bateria&page=0` devuelven **500** con la página «No se ha podido procesar tu solicitud».
  `/autores/kely-pantoja?page=0` devuelve 200.
- **Causa:** `GetPublicationsPageQuery` y `GetCategoryPageQuery` pasan la página sin límite al lector, y este
  calcula `(page - 1) * pageSize`, un salto negativo que la base de datos rechaza. `AuthorPage.cs:35` ya lo
  limita con `Math.Max(1, query.Page)`.
- **Esperado:** nunca un 500. Una página menor que 1 se trata como la 1. Mejor todavía: 301 a la URL sin
  parámetro (ver T2).
- **Alcance:** listados de publicaciones, búsqueda y categorías. Cualquiera puede provocar errores 500 con una
  URL; los 500 repetidos hacen que Googlebot reduzca el ritmo de rastreo y llenan el registro de errores.
- **Acción:** limitar la página a 1 o más en las dos consultas, con pruebas unitarias de 0 y -1. Las páginas
  válidas no cambian.
- **Verificación:** las cuatro URL anteriores devuelven 200 (o 301 si se aprueba T2); prueba de integración.
- **Riesgo y vuelta atrás:** bajo; se revierte el commit.
- **Estado (12/12/2026):** corregido en `proyecto-en-desarrollo` y pendiente de despliegue.
  `GetPublicationsPageHandler` y `GetCategoryPageHandler` tratan una página menor que 1 como la 1. Hay 6
  pruebas nuevas en `tests/CasosDeUso.Tests/PaginasPublicas/ConsultasDePaginaTests.cs` (listado, búsqueda y
  categoría, con 0 y -1), y la solución entera pasa en Release, instantáneas HTML incluidas.
  Hasta que se haga T2, `?page=0` muestra la página 1 con canonical `?page=0`: un duplicado menor, mejor que
  un 500. Lo cierra el canonical de T2.

### T2. Paginación fuera de rango o mal formada: 200 vacío con canonical propio — media, defecto confirmado

- **Observado:**
  - `/publicaciones?page=999` y `/categoria/placas-solares?page=50` devuelven **200** sin ningún artículo y
    con canonical a sí mismas.
  - `/publicaciones?page=abc` devuelve 200 con el contenido de la página 1 y canonical
    `…/publicaciones?page=abc`: el valor no válido pasa tal cual al canonical.
- **Esperado:** una página sin resultados no se presenta como indexable. Opciones: 404, o 301 a la última
  página. Con un valor no numérico, 301 a la URL sin parámetro. El canonical nunca debe copiar un valor no
  válido.
- **Riesgo SEO:** Google puede tratar los listados vacíos como soft 404. Si alguien enlaza esas URL, se crean
  páginas indexables sin contenido.
- **Acción:** en `PublicacionesController` y `CategoryController`, devolver 404 (o 301) cuando la página
  supera el total. `CanonicalUrl.Build` solo debe conservar `page` si es un entero de 2 en adelante.
  **Cambia el canonical y el estado de URL públicas, así que necesita un cambio de OpenSpec** (CLAUDE.md).
- **Verificación:** prueba de integración con 999, 50 y `abc`; instantáneas HTML sin cambios en las páginas
  válidas.
- **Vuelta atrás:** revertir; no hay datos que migrar.

### T3. El canonical copia mayúsculas y la barra final de la petición — media, defecto confirmado

- **Observado:** cada variante devuelve 200 con un canonical que la repite:

  | URL pedida | Canonical servido |
  |---|---|
  | `/articulos/cuanta-energia-produce-una-placa-de-450-w-al-dia/` | igual, con barra final |
  | `/Articulos/cuanta-energia-produce-una-placa-de-450-w-al-dia` | igual, con `A` mayúscula |
  | `/categoria/placas-solares/` | igual, con barra final |
  | `/CATEGORIA/placas-solares` | igual, en mayúsculas |
  | `/calculadora-solar/` | `/calculadora-solar` (correcto: la vista fija su canonical) |

- **Causa:** `_Head.cshtml` construye el canonical con `Context.Request.Path` tal como llega, y el
  enrutamiento de ASP.NET Core no distingue mayúsculas y acepta la barra final.
- **Exposición actual:** baja. Los sitemaps y los enlaces internos usan la forma correcta, así que solo se
  activa si alguien enlaza una variante. En ese caso, cada variante se declara canónica de sí misma y el
  duplicado no se consolida.
- **Esperado:** una sola URL por recurso, con 301 desde las variantes y canonical construido a partir de los
  datos de la ruta (por ejemplo, el slug del artículo) y no de la petición.
- **Acción:** un middleware antes de `UseContentRedirects` que redirija con 301 las rutas públicas con
  mayúsculas o barra final a su forma en minúsculas sin barra, conservando la cadena de consulta. Opcionalmente,
  pasar el canonical por `ViewData["CanonicalUrl"]` en artículo, categoría y autor. Excluir `/admin`,
  `/uploads`, `/_blazor`, `/mcp` y los recursos estáticos. **Necesita un cambio de OpenSpec** (URL y
  canonical públicos).
- **Verificación:** las cinco variantes devuelven un único 301 a la URL de la `<loc>`; las 88 URL de los
  sitemaps siguen respondiendo 200 sin redirección.
- **Riesgo:** un slug guardado con mayúsculas entraría en bucle. Hay que comprobar antes que todos los slugs
  están en minúsculas (los 70 actuales lo están) y añadir una prueba.

### T4. Los 404 llegan vacíos — media, oportunidad respaldada

- **Observado:** `/articulos/no-existe`, `/categoria/no-existe` y cualquier ruta desconocida devuelven 404
  con `Content-Length: 0`. El navegador muestra una página en blanco o su propio error.
- **Por qué importa:** el estado es correcto para Google. Pero hay 52 artículos con enlaces rotos (auditoría
  de contenido §3.5) que llevan a lectores reales a una página en blanco, sin menú ni buscador, y ese visitante
  se pierde.
- **Esperado:** el mismo estado 404 con una página del sitio: «No encontramos esta página», buscador, enlaces
  a las categorías y a lo más leído, y `noindex`.
- **Acción:** `UseStatusCodePagesWithReExecute` hacia una acción `NoEncontrada` con vista propia, solo para
  rutas públicas (no `/admin`, `/mcp` ni archivos). **Es HTML público nuevo y necesita un cambio de
  OpenSpec**, con instantánea nueva.
- **Verificación:** las rutas anteriores devuelven 404 con HTML, `noindex` y sin anuncios (decisión
  pendiente: AdSense en páginas de error).
- **Vuelta atrás:** quitar el middleware.

### T5. Artículos y calculadora sin caché ni bfcache — media, oportunidad respaldada

- **Observado:** los 70 artículos y `/calculadora-solar` responden con `Cache-Control: no-cache, no-store` y
  ponen la cookie de antiforgery en cada GET. Las otras 17 páginas no llevan `Cache-Control` y usan la caché de
  salida (`Age:`).
- **Causa:** `HomeController.Articulo` no tiene caché de salida a propósito («cada visita suma una lectura y el
  formulario lleva token antiforgery»). Al generar el token, ASP.NET Core añade `no-store`.
- **Efecto probable:** el servidor rehace cada artículo en cada visita, y `no-store` puede impedir que Chrome
  guarde la página en la caché de atrás/adelante (bfcache). Volver a un artículo desde otra página obliga a
  recargarlo, con su anuncio. Sin datos de campo (CrUX) no se puede cuantificar.
- **Acción propuesta:** sacar del HTML del artículo lo que lo hace único:
  - el token del formulario de comentarios se pide al abrir o enviar el formulario (un GET pequeño que
    devuelve el token y la cookie);
  - el contador de lecturas pasa a una petición aparte.

  Así el artículo puede usar la caché de salida, con invalidación por etiqueta, como las demás páginas. Cambia
  el comportamiento del formulario y del contador, así que necesita su propio cambio de OpenSpec.
- **Verificación:** el artículo responde sin `no-store` ni `Set-Cookie`; el formulario sigue funcionando con
  CSRF; Lighthouse y la pestaña Application de Chrome confirman que la página puede usar bfcache; el TTFB baja
  (medición antes y después).
- **Riesgo:** el contador de lecturas pierde las visitas sin JavaScript. Es aceptable si se documenta.

### T6. `HEAD` responde 405 — baja, defecto confirmado

- **Observado:** `HEAD /` y `HEAD /articulos/…` devuelven `405 Method Not Allowed` (`Allow: GET`).
- **Por qué importa poco:** Googlebot pide con GET. Pero los verificadores de enlaces, algunos monitores y
  ciertas vistas previas de redes sociales usan HEAD, y verán un error.
- **Acción:** que las rutas GET públicas acepten HEAD (`[HttpGet, HttpHead]` o una convención global). Es un
  cambio pequeño de código, sin efecto en el HTML.
- **Verificación:** `curl -I` en las 88 URL devuelve 200.

### T7. `http://www` encadena dos redirecciones — baja, defecto confirmado

- **Observado:** `http://www.unautonomo.com/` → 301 → `https://www.unautonomo.com/` → 301 →
  `https://unautonomo.com/`.
- **Acción:** en el proxy de Dokploy (Traefik), una sola regla: cualquier esquema y host `www` → 301 a
  `https://unautonomo.com{ruta}`. Responsable: `devops-agent`.
- **Verificación:** un solo salto desde `http://www…`; las otras tres combinaciones no cambian.

### T8. Sin HSTS — baja (seguridad, no posicionamiento), oportunidad respaldada

- **Observado:** ninguna respuesta lleva `Strict-Transport-Security`. `Program.cs` no llama a `UseHsts()`.
- **Por qué:** protege a los lectores frente a la degradación a HTTP en redes inseguras. Vale por sí mismo; no
  es una señal de posicionamiento.
- **Acción:** añadirlo en el proxy o con `UseHsts()`, empezando con `max-age=300`, subiendo por fases a un año
  y sin `preload` hasta confirmar que todos los subdominios usan HTTPS. Responsable: `devops-agent` con
  revisión de `security-reviewer`.
- **Estado (02/01/2027):** hecho en la aplicación con `max-age=300`, pendiente de despliegue. Las fases están en
  `docs/operacion/cabeceras-seguridad.md`.

### T9. Detalles de la plantilla pública — baja

- **Open Graph:** los artículos declaran `og:type` = `website`; lo correcto es `article`, con
  `article:published_time` y `article:modified_time`. Solo afecta a las vistas previas en redes. Se decide
  con la lane seo-schema y necesita OpenSpec (HTML público).
- **Paginación:** el botón «Página 1» enlaza a `/publicaciones?page=1`, una URL cuyo canonical es
  `/publicaciones`. Debe enlazar a la URL limpia. Va en el mismo cambio que T2.
- **Iconos:**
  - Se declara un favicon SVG (Google lo admite) y existe `/favicon.ico` con 16×16 y 32×32.
  - No hay icono raster declarado de 48×48 o múltiplo, ni `apple-touch-icon` (404).
  - Propuesta: un PNG de 192×192 declarado como icono y un `apple-touch-icon` de 180×180. El resultado en
    Google no está garantizado.
- **Fuentes:** Inter y Merriweather se cargan desde `fonts.googleapis.com`. Alojarlas en el propio sitio
  ahorra dos conexiones de terceros y deja de enviar la IP del lector a Google. Lo decide el responsable de
  privacidad.

### T10. CSP no observada en las páginas públicas — sin verificar (fuera de SEO)

- **Observado:** ninguna página pública llevó `Content-Security-Policy` ni `Content-Security-Policy-Report-Only`
  en las capturas.
- **Inferencia:** el modo CSP de la configuración de publicidad está probablemente en «Desactivada» en
  producción (`PublicCsp` no escribe la cabecera en ese modo). No es un asunto de SEO. Se traslada a
  `security-reviewer` para que confirme si es intencionado.

## 4. Entrega Markdown y `llms.txt`

- **Estado:** no aplicable por ahora. Está bloqueado por la decisión D6 (`content-decisions.md` §7).
- **Observado:** `/llms.txt`, `/sitemap.md` y las versiones `.md` de los artículos no existen (404). No hay
  rutas Markdown en el código.
- **Por qué no se hace ahora:** el perfil de espejos Markdown es un requisito propio de la herramienta de
  auditoría, no de Google. Google documenta que los archivos especiales para IA no son necesarios para
  aparecer en sus resultados. Además, crear rutas públicas nuevas exige un cambio de OpenSpec (CLAUDE.md).
- **Si se aprueba D6, contrato técnico mínimo:**
  - **Rutas:** `/llms.txt` (`text/plain; charset=utf-8`), `/sitemap.md` y `/articulos/{slug}.md`
    (`text/markdown; charset=utf-8`).
  - **Contenido:** solo los 88 recursos públicos del sitemap. Nunca admin, borradores, búsquedas ni
    comentarios pendientes.
  - **Origen:** se generan desde los mismos bloques que el HTML y en la misma petición de datos, para que nunca
    se desincronicen.
  - **Canonical:** cabecera `Link: <URL HTML>; rel="canonical"` en cada `.md`, para que el HTML siga siendo la
    URL canónica.
  - **Caché:** invalidación por la misma etiqueta de la caché de salida que el artículo. Un artículo
    despublicado devuelve 404 también en `.md`.
  - **Descubrimiento:** un comentario `#` en `robots.txt` y en el índice de sitemaps que señale
    `/sitemap.md`, sin tocar ninguna regla existente.
  - **Responsable del mantenimiento:** la misma persona que publica artículos.
  - **Verificación:** tipo MIME, UTF-8, paridad de texto con el HTML, 404 tras despublicar y el validador de
    `llms.txt` de la herramienta.

## 5. Plan de acción y decisiones

| Id | Acción | Hallazgos | Responsable | Requisito | Verificación |
|---|---|---|---|---|---|
| TA1 | Limitar la página a 1 o más en publicaciones y categorías (**hecho en la rama; falta desplegar**) | T1 | `backend-implementer` | Corrección con pruebas (DT1, resuelta: corrección directa) | Las 4 URL de T1 sin 500 tras el despliegue |
| TA2 | Cambio de OpenSpec «URL públicas únicas y errores útiles»: 301 de mayúsculas y barra final, paginación fuera de rango, canonical de `page` válido, enlace a la página 1, página 404 propia | T2, T3, T4, T9 (paginación) | `spec-writer` → `backend-implementer` + `razor-blazor-implementer` | OpenSpec | Escenarios de T2–T4; 88 URL de los sitemaps sin cambios |
| TA3 | Cambio de OpenSpec «artículo cacheable»: token de comentarios bajo demanda, lecturas aparte, caché de salida | T5 | `arquitecto` → `backend-implementer` | OpenSpec (DT2) | Sin `no-store` ni `Set-Cookie`; formulario con CSRF; bfcache apto |
| TA4 | Aceptar HEAD en las rutas GET públicas (**hecho en la rama; falta desplegar**) | T6 | `backend-implementer` | Corrección con pruebas | `curl -I` 200 en las 88 URL |
| TA5 | Una sola redirección desde `http://www` y HSTS por fases en el proxy | T7, T8 | `devops-agent` + `security-reviewer` | Tarea de infraestructura (DT3) | Un salto; cabecera HSTS con el `max-age` de la fase |
| TA6 | `og:type` = `article` y fechas, iconos de 192 y 180, fuentes alojadas en el sitio | T9 | lane seo-schema / `razor-blazor-implementer` | OpenSpec; decisión de privacidad para las fuentes | Captura del `<head>` |
| TA7 | Confirmar el modo CSP de producción | T10 | `security-reviewer` | Revisión | Cabecera presente o decisión documentada |

Decisiones pendientes:

| Id | Pregunta | Propuesta |
|---|---|---|
| DT1 | ¿TA1 va como corrección directa o dentro de TA2? | Corrección directa: hoy da un 500, no cambia el HTML de ninguna página válida y deja TA2 sin prisa |
| DT2 | ¿Se acepta que el contador de lecturas no cuente las visitas sin JavaScript a cambio de cachear el artículo? | Sí: lo que mide el contador es interés, no hace falta exactitud |
| DT3 | ¿HSTS en Traefik o en la aplicación? | Decidido (02/01/2027): en la aplicación, para que viaje con la imagen y se pruebe en local |
| DT4 | ¿Mostrar anuncios en la página 404 nueva? | No: las políticas de AdSense no permiten anuncios en pantallas sin contenido del editor, y nombran las páginas de error |

## 6. Verificación tras cada cambio

No se ha desplegado nada en esta lane: esta sección deja la **línea base** y lo que hay que repetir.

- **Universo:** para TA2, TA4 y TA5, las 88 URL de los sitemaps más las variantes de §3. Para TA1, las 4 URL
  de T1.
- **Comandos de captura** (desde la raíz de cualquier directorio de trabajo):
  - Estado, redirección y tiempo:
    `curl -s -o /dev/null -w "%{http_code} %{redirect_url} %{time_starttransfer}\n" <URL>`
  - Cabeceras: `curl -s -D - -o /dev/null <URL>`
  - Canonical y robots: descargar el HTML y buscar `rel="canonical"` y `name="robots"`.
- **Línea base del 12/12/2026:** 88/88 URL con 200, canonical igual a la `<loc>`, sin `noindex`;
  `page=0` → 500; `page=999` → 200 vacío; variantes con mayúsculas o barra final → 200 con canonical propio;
  404 con cuerpo vacío; HEAD → 405; `http://www` → 2 saltos; sin HSTS; 71 páginas con `no-store`.
- **Criterio de cierre de cada acción:** la captura posterior al despliegue cumple el estado esperado del
  hallazgo y no cambia nada de §2. Que una URL responda bien no demuestra que Google la haya rastreado o
  reindexado: eso se mira después en Search Console (inspección de URL y el informe de páginas).
