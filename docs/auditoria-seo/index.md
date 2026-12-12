# Auditoría SEO de unautonomo.com

Índice de trabajo de la auditoría SEO por lanes. Cada paso deja un documento con su estado, alcance, evidencia,
decisiones y límites.

| Paso | Documento | Estado | Responsable | Resultado |
|---|---|---|---|---|
| seo-content: revisión editorial | [content-review.md](content-review.md) | provisional | Dirección editorial (por designar) | 70 artículos inventariados y analizados de forma automática, 9 leídos a fondo; errores fiscales en el IRPF, un artículo fuera de mercado (kits en USD), comparativas sin fuente, enlaces rotos en 52 artículos, solapes y señales de autoría por confirmar |
| seo-content: decisiones y acciones | [content-decisions.md](content-decisions.md) | provisional | Dirección editorial (por designar) | 17 acciones priorizadas, 20 redirecciones listas, 4 briefs, primer lote de títulos y resúmenes, plantilla de experiencia propia y 7 decisiones pendientes |
| seo-content: reglas del proyecto, tono y experiencia propia | [content-review.md §3.9–3.11](content-review.md#39-los-artículos-frente-a-las-reglas-del-propio-proyecto-alto) · [content-decisions.md §10](content-decisions.md#10-experiencia-propia-y-sistema-de-redacción) | provisional | Dirección editorial (por designar) | 34 títulos y 43 resúmenes fuera de las reglas del propio panel, porque el generador no las conoce; tono irregular con 7 fugas del prompt; 0 de 70 artículos con experiencia propia y un caso presentado como real sin origen; qué se puede hacer ya y qué requiere un cambio de OpenSpec |
| seo-content: cambio de OpenSpec del sistema de redacción (C17) | [openspec/changes/redaccion-con-experiencia](../../openspec/changes/redaccion-con-experiencia/proposal.md) | redactado, sin implementar | `backend-implementer` + `razor-blazor-implementer` | Material de experiencia privado en el artículo, marcas `[… PENDIENTE: …]` que bloquean aprobar y publicar, plantilla «Caso práctico», contexto de España y tono amigable en los prompts, título y resumen con las reglas del panel SEO, sin densidad de palabra clave y aviso de cifras sin fuente |
| seo-technical: hallazgos | [technical-findings.md](technical-findings.md) | provisional | Técnico (por designar): `backend-implementer`, `devops-agent` | 88/88 URL de los sitemaps con 200 y canonical correcto; página 0 o negativa → error 500 (T1, corregido en la rama y pendiente de despliegue); paginación fuera de rango indexable y vacía (T2); el canonical copia mayúsculas y barra final (T3); 404 sin contenido (T4); artículos sin caché ni bfcache (T5); HEAD → 405, doble redirección desde `http://www` y sin HSTS; 7 acciones y 4 decisiones |
| seo-technical: entrega Markdown y `llms.txt` | [technical-findings.md §4](technical-findings.md#4-entrega-markdown-y-llmstxt) | no aplicable (bloqueado por D6) | — | No existe ninguna ruta Markdown; contrato técnico mínimo listo por si se aprueba D6 |
| seo-technical: verificación en vivo | [technical-findings.md §6](technical-findings.md#6-verificación-tras-cada-cambio) | línea base | Técnico (por designar) | Sin despliegue en esta lane: línea base del 12/12/2026 y comandos para repetir la captura tras cada cambio |
| seo-schema: datos estructurados y paridad | [schema-review.md](schema-review.md) | provisional | Plantillas: `backend-implementer`; datos: dirección editorial | Solo JSON-LD, válido en las 88 URL; paridad 70/70 con lo visible (título, resumen, fechas, autor, imagen, sección y migas); `sameAs` y botones sociales apuntan a las portadas de Facebook y X (S1); la organización no se identifica más allá del nombre (S2); `NewsArticle` en guías (S3); entidades enlazadas por `@id` ya hechas en la rama y pendientes de despliegue (S4); FAQ retirada por Google en 2026, no se añade |
| seo-images | — | pendiente | — | — |
| seo-aeo / seo-geo | — | pendiente | — | — |

- Fecha de la evidencia de seo-content, seo-technical y seo-schema: 12/12/2026.
- Las capturas HTML usadas están fuera del repositorio. Sus huellas están en content-review.md §1.
- Nada de esta auditoría se ha publicado ni cambiado en el sitio.
