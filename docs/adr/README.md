# Registro de decisiones de arquitectura (ADR)

| ADR | Decisión | Estado |
|---|---|---|
| [ADR-001](ADR-001-monolito-modular-arquitectura-limpia.md) | Monolito modular con arquitectura limpia; el CMS como API queda aplazado | Aceptada |
| [ADR-002](ADR-002-casos-de-uso-handlers-result-decoradores.md) | Casos de uso con handlers propios, `Result` y decoradores (sin MediatR) | Aceptada |
| [ADR-003](ADR-003-eventos-de-dominio-outbox-mongodb.md) | Eventos de dominio con outbox en MongoDB | Aceptada |
| [ADR-004](ADR-004-worker-separado-hangfire-mongo.md) | Worker en un proceso aparte con Hangfire.Mongo | Aceptada |
| [ADR-005](ADR-005-componentes-de-vista-y-tokens.md) | Taxonomía de componentes de vista y tokens en Tailwind | Aceptada |
| [ADR-006](ADR-006-admin-blazor-editor-typescript.md) | Admin en Blazor; editor de bloques en TypeScript | Aceptada |
| [ADR-007](ADR-007-gestor-publicidad-allowlist-csp.md) | Gestor de publicidad con dominios permitidos y CSP con nonce | Aceptada |
| [ADR-008](ADR-008-mcp-con-claves-con-ambitos.md) | MCP en `/mcp` con claves con ámbitos | Aceptada |
| [ADR-009](ADR-009-base-de-datos-desarrollo-separada.md) | Base de datos de desarrollo separada y guardián de entorno | Aceptada |
| [ADR-010](ADR-010-motor-solar-dias-tipo-datos-incrustados.md) | Motor de la calculadora solar en el dominio, con días tipo y datos incrustados | Aceptada |
| [ADR-011](ADR-011-parametros-solares-con-firma.md) | Parámetros solares en el repositorio, con fuente, vigencia y firma | Aceptada |
| [ADR-012](ADR-012-informe-solar-pdfsharp.md) | Informe solar en PDF con PDFsharp 6.2.4, la última versión MIT | Aceptada |
| [ADR-013](ADR-013-cifras-solares-versionadas-con-propuestas.md) | Cifras de la calculadora versionadas, con propuestas de agentes y firma humana | Aceptada |
| [ADR-014](ADR-014-consentimiento-solo-mensaje-google.md) | El consentimiento de cookies lo pide solo el mensaje RGPD de Google | Propuesta |
| [ADR-015](ADR-015-claves-data-protection-en-mongodb.md) | Las claves de Data Protection se guardan en MongoDB, cifradas con un certificado | Propuesta |

Plantilla y pasos: skill `adr` (`.claude/skills/adr/SKILL.md`).
