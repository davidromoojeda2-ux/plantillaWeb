# Design

## Context

Ver `proposal.md` (Why) y la auditoría `docs/auditoria-seo/aeo-findings.md` §3.

Estado actual que condiciona el diseño:

- `ArticleFormValidator.IsInternalLink(link, baseUri)` da por internos las rutas relativas, las anclas y los
  enlaces cuyo host y puerto coinciden con `baseUri`. `http://localhost:5034/…` no coincide con
  `https://unautonomo.com`, así que es «externo» para todo el sistema.
- `InternalLinkGraph` resuelve los enlaces internos de cada artículo (publicados y redirecciones) y alimenta
  `SeoRules` (`link-broken`, `links-none`, `not-linked`), que usan el editor, el panel SEO y `content_health`.
- `ContentBodySanitizer` (aplicación) sanea cada bloque al guardar, con `IHtmlSanitizer` para el HTML en
  línea. Todo lo que se guarda (editor, MCP y automatización) pasa por él. No conoce la dirección del sitio.
- `ArticleFormValidator.RemoveUnknownInternalLinks(blocks, knownSlugs, preservedUrls, baseUri)` ya quita
  enlaces internos a slugs desconocidos conservando el texto. La usa la corrección con IA.
- La automatización (`ArticleAutomationService`) le pasa a la IA candidatos de enlaces internos
  (`GetInternalLinkCandidatesAsync`) y valida el resultado con `GeneratedArticleValidator`, que solo
  comprueba que haya algún enlace.

## Goals / Non-Goals

**Goals:**
- Que ningún enlace a un servidor local llegue a un artículo sin un error visible.
- Que los enlaces al propio sitio se guarden de forma que no dependan del dominio ni del entorno.
- Que la automatización no deje enlaces internos a artículos que no existen.
- Que quien revisa vea las fuentes que no llevan a la página del dato.

**Non-Goals:**
- Reescribir el contenido ya publicado. Lo hace una persona con la lista de `content_health`.
- Comprobar el contenido de las páginas externas.
- Bloquear la publicación por un aviso informativo.

## Decisions

### D1. Un solo criterio de «servidor local», en `ArticleFormValidator`

`IsLocalHost(Uri)`: `localhost`, cualquier `*.localhost`, IPv4 `127.0.0.0/8` y `0.0.0.0`, e IPv6 `::1`.
No se incluyen las redes privadas (`10/8`, `192.168/16`): un artículo no debería enlazarlas, pero tampoco
aparecen en la evidencia, y tratarlas como locales confundiría el caso de un enlace externo legítimo con IP.
`IsInternalLink` devuelve verdadero para un host local. Así, `InternalLinkGraph` resuelve
`http://localhost:5034/articulos/x` como `/articulos/x`: si `x` existe, el enlace no se marca como roto. El
error de `link-local` dice igualmente que el visitante no puede abrirlo.

*Alternativa descartada:* tratar los locales como externos rotos. Sería un aviso más confuso («enlace externo
caído») y la corrección con IA intentaría cambiarlos por otra web.

### D2. Normalizar al guardar, en el saneador, sin tocar lo guardado

Un `LinkNormalizer` puro (aplicación) recibe el HTML en línea ya saneado y el host público del sitio. Cambia
el `href` de cada `<a>` cuyo destino sea un servidor local, o el host público con o sin `www`, por la ruta
relativa (`PathAndQuery` + fragmento). No toca enlaces externos, anclas ni `mailto:`. `ContentBodySanitizer`
lo aplica a los textos con HTML en línea y a las URL de los bloques `cta` y `quote` (`sourceUrl`). Para eso
`ContentSecurityOptions` recibe la dirección pública desde `Site:BaseUrl`, que ya existe. Si falta, solo se
normalizan los servidores locales.

`SafeUrl.CreateLinkUrl` rechaza hoy `http://`. Una URL de `cta` a `http://localhost` daría error al guardar,
así que la normalización va **antes** de crear el `SafeUrl`.

*Alternativa descartada:* corregir los enlaces al pintar la página. Escondería el problema en lo guardado,
cambiaría el HTML público de artículos sin editar y no ayudaría al MCP ni a las exportaciones.

### D3. Dos avisos nuevos en `SeoRules`

| Id | Gravedad | Texto | Cuándo |
|---|---|---|---|
| `link-local` | Error | «Enlace a un servidor local: «{link}» no lo puede abrir ningún visitante. Cámbialo por la ruta del artículo.» | Algún enlace del cuerpo con host local |
| `link-source-root` | Info | «Fuente sin página concreta: «{link}» lleva a la portada de {host}. Enlaza la página del dato.» | Algún enlace externo con ruta vacía o `/`, sin consulta |

`SeoContent` expone las dos listas a partir de `ArticleFormValidator.ExtractLinks`. Las dos salen una vez por
artículo, con el primer enlace como ejemplo y el número total si hay más de uno (`link-broken`, en cambio,
sale una vez por enlace).

### D4. La automatización quita los internos desconocidos antes de la revisión

Después de generar y antes de guardar, `ArticleAutomationService` llama a `RemoveUnknownInternalLinks` con
los slugs publicados (los candidatos ya se leen de la misma fuente) y sin enlaces que conservar. Si quita
alguno, lo guarda en el registro de la corrida (`GeneratedArticleInfo.RemovedInternalLinks`), que el
detalle de la corrida en `/admin/automatizacion` muestra junto al artículo, y lo escribe en el log. Si se queda sin enlaces y el plan los pide, la validación
existente («Faltan enlaces de referencia») activa el reintento correctivo que ya hay.

## Risks / Trade-offs

- **[Un enlace legítimo a `127.0.0.1` en un artículo técnico]** → Sale el error, pero no bloquea; quien
  revisa lo puede mantener. Si se repite, se podría añadir una excepción (por ejemplo, dentro de bloques de
  código, que no tienen enlaces).
- **[El aviso de portada salta en enlaces correctos a una organización]** → Por eso es informativo y no
  cuenta como pendiente en los filtros del panel.
- **[Un cambio de dominio del sitio]** → Los enlaces relativos lo aguantan mejor que los absolutos; es un
  beneficio.

## Migration Plan

Sin migración de datos. Tras desplegar, `content_health` lista los artículos con `link-local` y
`link-source-root`, y una persona los corrige en el editor. Al guardar, la normalización deja los enlaces
propios en relativo. Vuelta atrás: revertir el commit; lo guardado mientras tanto sigue siendo válido.

## Open Questions

- Ninguna que bloquee. La lista de hosts locales se puede ampliar en una tarea si aparece otro caso.
