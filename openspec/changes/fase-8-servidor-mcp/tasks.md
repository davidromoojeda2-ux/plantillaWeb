# Tasks

## 1. Claves y auditoría

- [x] 1.1 `ApiKey`, `ApiScopes` y `ApiKeyCall` con pruebas de dominio.
- [x] 1.2 Casos de uso: crear, revocar, listar, autenticar y registrar llamada.
- [x] 1.3 `ApiKeyRepository`, mapas BSON e índices (hash único, caducidad de la auditoría).

## 2. Casos de uso para agentes

- [x] 2.1 Consultas de artículos, páginas, categorías, comentarios, salud del contenido y automatización.
- [x] 2.2 Crear y editar borradores; `Article.MarcarEditadoPorIa`.
- [x] 2.3 Importación de imágenes con descarga segura.
- [x] 2.4 Auditoría SEO de páginas propias.
- [x] 2.5 «Ejecutar ahora» rechaza si está ocupada.

## 3. Web

- [x] 3.1 Esquema `McpApiKey`, políticas por ámbito, límite de peticiones e interruptor.
- [x] 3.2 Herramientas y filtro de auditoría en `/mcp`.
- [x] 3.3 Pantalla `/admin/claves-api`.

## 4. Cierre

- [x] 4.1 Pruebas de integración con el cliente MCP oficial; regla de arquitectura de las herramientas.
- [x] 4.2 Guía `docs/operacion/mcp.md`, precisión en ADR-008 y estado en el plan.
- [x] 4.3 Suite completa e instantáneas en verde; prueba manual en local.
