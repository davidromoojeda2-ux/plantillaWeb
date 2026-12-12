# Auditoría SEO de unautonomo.com

Índice de trabajo de la auditoría SEO por lanes. Cada paso deja un documento con su estado, alcance, evidencia,
decisiones y límites.

| Paso | Documento | Estado | Responsable | Resultado |
|---|---|---|---|---|
| seo-content: revisión editorial | [content-review.md](content-review.md) | provisional | Dirección editorial (por designar) | 70 artículos inventariados y analizados de forma automática, 9 leídos a fondo; errores fiscales en el IRPF, un artículo fuera de mercado (kits en USD), comparativas sin fuente, enlaces rotos en 52 artículos, solapes y señales de autoría por confirmar |
| seo-content: decisiones y acciones | [content-decisions.md](content-decisions.md) | provisional | Dirección editorial (por designar) | 17 acciones priorizadas, 20 redirecciones listas, 4 briefs, primer lote de títulos y resúmenes, plantilla de experiencia propia y 7 decisiones pendientes |
| seo-content: reglas del proyecto, tono y experiencia propia | [content-review.md §3.9–3.11](content-review.md#39-los-artículos-frente-a-las-reglas-del-propio-proyecto-alto) · [content-decisions.md §10](content-decisions.md#10-experiencia-propia-y-sistema-de-redacción) | provisional | Dirección editorial (por designar) | 34 títulos y 43 resúmenes fuera de las reglas del propio panel, porque el generador no las conoce; tono irregular con 7 fugas del prompt; 0 de 70 artículos con experiencia propia y un caso presentado como real sin origen; qué se puede hacer ya y qué requiere un cambio de OpenSpec |
| seo-content: cambio de OpenSpec del sistema de redacción (C17) | [openspec/changes/redaccion-con-experiencia](../../openspec/changes/redaccion-con-experiencia/proposal.md) | redactado, sin implementar | `backend-implementer` + `razor-blazor-implementer` | Material de experiencia privado en el artículo, marcas `[… PENDIENTE: …]` que bloquean aprobar y publicar, plantilla «Caso práctico», contexto de España y tono amigable en los prompts, título y resumen con las reglas del panel SEO, sin densidad de palabra clave y aviso de cifras sin fuente |
| seo-technical | — | pendiente | — | — |
| seo-schema | — | pendiente | — | — |
| seo-images | — | pendiente | — | — |
| seo-aeo / seo-geo | — | pendiente | — | — |

- Fecha de la evidencia de seo-content: 12/12/2026.
- Las capturas HTML usadas están fuera del repositorio. Sus huellas están en content-review.md §1.
- Nada de esta auditoría se ha publicado ni cambiado en el sitio.
