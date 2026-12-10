# Tasks

## 1. Claves y auditoría

- [ ] 1.1 `ApiKey`, `ApiScopes` y `ApiKeyCall` con pruebas de dominio.
- [ ] 1.2 Casos de uso: crear, revocar, listar, autenticar y registrar llamada.
- [ ] 1.3 `ApiKeyRepository`, mapas BSON e índices (hash único, caducidad de la auditoría).

## 2. Casos de uso para agentes

- [ ] 2.1 Consultas de artículos, páginas, categorías, comentarios, salud del contenido y automatización.
- [ ] 2.2 Crear y editar borradores; `Article.MarcarEditadoPorIa`.
- [ ] 2.3 Importación de imágenes con descarga segura.
- [ ] 2.4 Auditoría SEO de páginas propias.
- [ ] 2.5 «Ejecutar ahora» rechaza si está ocupada.

## 3. Web

- [ ] 3.1 Esquema `McpApiKey`, políticas por ámbito, límite de peticiones e interruptor.
- [ ] 3.2 Herramientas y filtro de auditoría en `/mcp`.
- [ ] 3.3 Pantalla `/admin/claves-api`.

## 4. Cierre

- [ ] 4.1 Pruebas de integración con el cliente MCP oficial; regla de arquitectura de las herramientas.
- [ ] 4.2 Guía `docs/operacion/mcp.md`, precisión en ADR-008 y estado en el plan.
- [ ] 4.3 Suite completa e instantáneas en verde; prueba manual en local.
