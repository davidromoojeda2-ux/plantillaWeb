## Why

La auditoría SEO del 12/12/2026 encontró tres fallos de enlaces en artículos publicados que nadie vio a tiempo
(`docs/auditoria-seo/aeo-findings.md` A2 y A4, y `content-decisions.md` C2 y C12):

- **Enlaces a `localhost`:** un artículo publicado enlaza dos veces a `http://localhost:5034/articulos/…`.
  El panel SEO solo revisa como internos los enlaces relativos o del propio dominio, así que estos pasaron
  por externos y `content_health` no avisó.
- **Enlaces internos inventados:** 52 artículos enlazan a 20 slugs que nunca existieron. El worker le da a la
  IA una lista de artículos candidatos, pero no comprueba que los enlaces del texto generado estén en ella.
  La corrección con IA del editor ya quita los internos inventados (`ia-respeta-enlaces-internos`); la
  automatización no.
- **Fuentes que no respaldan nada:** 88 de 118 enlaces externos llevan a la portada del organismo (por
  ejemplo, `https://www.idae.es/`), no a la página que contiene el dato.

Las tres cosas tienen arreglo editorial en el admin, pero sin prevención vuelven a aparecer con cada artículo
que genera la automatización.

## What Changes

- **El panel SEO avisa de los enlaces a un servidor local:** cualquier enlace del cuerpo a `localhost`,
  `*.localhost`, `127.0.0.0/8`, `[::1]` o `0.0.0.0` da un error nuevo, `link-local`, en el editor, en el
  panel y en `content_health`.
- **Al guardar, los enlaces propios se guardan como ruta relativa:** un enlace absoluto a un servidor local o
  al dominio público del sitio (con o sin `www`) se guarda como `/ruta?consulta#ancla`. Vale para el editor,
  los borradores del MCP y la automatización. Los artículos ya guardados no cambian hasta que alguien los
  edite.
- **La automatización quita los enlaces internos inventados:** antes de dejar el artículo «En revisión», el
  worker quita los enlaces internos a artículos que no están publicados (conserva el texto del enlace) y lo
  anota en el detalle de la corrida, con el mismo criterio que ya usa la corrección con IA.
- **El panel SEO señala las fuentes que apuntan a la portada de un dominio:** un aviso informativo nuevo,
  `link-source-root`, para enlaces externos sin ruta ni consulta. Es informativo: a veces enlazar la portada
  de una organización es lo correcto.

Fuera de alcance: el aviso de cifras sin fuente (ya está en `redaccion-con-experiencia`), comprobar que una
página externa contiene el dato y corregir el contenido ya publicado, que es trabajo editorial.

## Capabilities

### New Capabilities
- `article-link-hygiene`: enlaces del cuerpo de los artículos que funcionan para el visitante y respaldan lo
  que dicen. Cubre la normalización al guardar, los avisos del panel SEO y la limpieza que hace la
  automatización.

### Modified Capabilities
- Ninguna especificación vigente cambia. `ai-link-correction` (cambio `ia-respeta-enlaces-internos`) sigue
  igual; este cambio reutiliza su método para la automatización.

## Impact

- **HTML público:** no cambia el de ningún artículo ya guardado. Al volver a guardar uno, sus enlaces
  absolutos propios pasan a relativos; el destino es el mismo. Las instantáneas no cambian.
- **Código:**
  - `Application/Services/ArticleFormValidator.cs`: reconocer servidores locales.
  - Normalizador de enlaces nuevo en `Application/Services/`.
  - `Application/Services/ContentBodySanitizer.cs`: aplicar el normalizador.
  - `Application/Seo/SeoRules.cs` y `SeoContent.cs`: dos avisos nuevos.
  - `Application/Seo/InternalLinkGraph.cs`: los enlaces locales cuentan como internos para resolver el
    destino.
  - `Application/Services/ArticleAutomationService.cs`: quitar los internos inventados.
  - La configuración que lleva `Site:BaseUrl` hasta el saneador.
- **Pruebas:**
  - `tests/ContenidoBloques.Tests`: normalizador y saneador.
  - `tests/Seo.Tests` o `tests/CasosDeUso.Tests`: reglas del panel.
  - `tests/ArticleAutomation.Tests`: limpieza de la automatización.
- **Datos:** sin migración. Los avisos nuevos salen al consultar `content_health`.
- **Documentación:** `docs/operacion/panel-seo.md` con los dos avisos nuevos.
