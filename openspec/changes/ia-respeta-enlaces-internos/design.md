## Contexto

El parche original (worktree `jolly-falcon`) cambiaba `ArticulosController`. Desde la fase 2 esa lógica vive en `ValidateArticleHandler`, `CorrectArticleWithAiHandler`, `RemoveBrokenLinksHandler` y `ApplyLinkActionsHandler`; el controlador solo traduce a JSON.

## Decisiones

- **Dónde se decide qué es interno**: en los casos de uso. `ArticleValidationReport` añade `InternalLinkUrls` y el controlador solo comprueba si la URL de cada observación está en ese conjunto; no llama a `ArticleFormValidator`.
- **Observaciones de corrección**: la tupla `(Code, Message)` pasa a `ArticleCorrectionIssue(Code, Message, Severity, Url)` para poder filtrar por gravedad y por enlace.
- **Qué se manda a la IA**: los avisos de enlaces (no errores) y los enlaces internos caídos se quedan fuera; se conservan los internos existentes aunque estén caídos.
- **Enlaces inventados**: tras la corrección se quitan los enlaces internos nuevos cuyo slug no está entre los candidatos de enlace interno; el texto del enlace se conserva.
- **Propuestas**: solo para enlaces externos que siguen en el cuerpo corregido y que están caídos; las acciones `replace`/`remove` sobre enlaces internos o sanos se descartan.
