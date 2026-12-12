# Proposal

## Why

El plan validado (`docs/plan-refactorizacion-proyecto-actual.md`) reorganiza el proyecto en 9 fases. Antes de mover código hace falta una red de seguridad: hoy el entorno local trabaja contra la base de datos de producción (y al arrancar crea índices, migra y siembra datos en ella), no hay *health checks*, los despliegues tienen corte (AdSense llegó a ver el sitio caído), el CI solo ejecuta las pruebas de imágenes y nada impide que una refactorización cambie el HTML que ven Google y AdSense.

## What Changes

- **Aislamiento de la base de datos de desarrollo (D6)**: un guardián al arrancar marca cada base de datos con su entorno y **impide que un entorno que no sea producción arranque contra una base marcada como producción o con datos sin marcar**, antes de crear índices o sembrar. MongoDB local con `docker-compose.dev.yml` y guía de uso.
- **Health checks**: `/health/live` (proceso vivo) y `/health/ready` (incluye *ping* a MongoDB), sin detalles internos en la respuesta.
- **Despliegue sin corte**: `HEALTHCHECK` en la imagen Docker y guía de configuración de Dokploy (`start-first` con *rollback*); el *smoke test* por SSH usa `/health/ready`.
- **Monitor de disponibilidad**: guía con las URL a vigilar (alta de la cuenta a cargo del usuario).
- **Pruebas de integración e instantáneas HTML**: nuevo proyecto `tests/Web.IntegrationTests` con `WebApplicationFactory`, MongoDB efímero y datos de prueba deterministas; comprueba rutas públicas, SEO, `ads.txt`, `robots.txt`, sitemaps y *health checks*, y guarda instantáneas del HTML de las páginas públicas.
- **Pruebas de arquitectura en modo informe**: nuevo proyecto `tests/Architecture.Tests` con las reglas de la sección 2.3 del plan; las violaciones actuales quedan en una línea base y solo fallan las nuevas.
- **CI**: ejecuta toda la solución de pruebas, no solo las de imágenes.
- **Base de trabajo con agentes**: copia del kit en `D:\claude-kit-unautonomo` (el original no se toca), adaptada a .NET y OpenSpec e instalada en `.claude/`; `CLAUDE.md` del proyecto; ADR-001 a ADR-009 en `docs/adr/`.

## Capabilities

### New Capabilities

- `operational-health`: endpoints de salud y despliegue sin corte.
- `development-database-isolation`: el entorno local no puede usar la base de producción.
- `public-site-regression-safety`: pruebas que fijan el comportamiento y el HTML del sitio público.
- `architecture-rules`: reglas de dependencia comprobadas en CI con línea base.

### Modified Capabilities

<!-- None. -->

## Impact

- **Código**: `paginaWeb/Program.cs` (guardián y *health checks*), `Infrastructure/Persistence` (guardián y comprobación de MongoDB), `Dockerfile`, `.github/workflows/deploy.yml`, `paginaWeb.slnx`, dos proyectos de pruebas nuevos.
- **Comportamiento público**: ninguno; solo se añaden `/health/live` y `/health/ready`.
- **Persistencia**: nueva colección `_environment` con un documento que indica el entorno de la base.
- **Entorno local**: tras este cambio el proyecto **no arranca** contra la base de producción; hay que usar MongoDB local o una base de desarrollo (ver `docs/operacion/base-de-datos-desarrollo.md`).
- **Fuera de alcance**: configurar Dokploy y crear la cuenta del monitor (acciones del usuario, documentadas).
