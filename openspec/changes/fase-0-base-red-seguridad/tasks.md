# Tasks

## 1. Base de datos de desarrollo aislada (D6)

- [x] 1.1 Crear el guardián de entorno en `Infrastructure/Persistence` y llamarlo en `Program.cs` antes de índices, migración y siembra.
- [x] 1.2 Añadir `ClaimAsDevelopment` a `MongoDbSettings`.
- [x] 1.3 Añadir `docker-compose.dev.yml` con MongoDB local y `appsettings.Development.json` apuntando a él.
- [x] 1.4 Documentar en `docs/operacion/base-de-datos-desarrollo.md` cómo cambiar el secreto local, levantar MongoDB y copiar datos de producción de forma segura.

## 2. Health checks y despliegue sin corte

- [x] 2.1 Comprobación de MongoDB con `ping` y endpoints `/health/live` y `/health/ready`.
- [x] 2.2 `HEALTHCHECK` en el `Dockerfile` (con `curl` en la imagen).
- [x] 2.3 *Smoke test* por SSH contra `/health/ready`.
- [x] 2.4 Documentar en `docs/operacion/despliegue-sin-corte.md` la configuración de Dokploy y el monitor de disponibilidad.

## 3. Pruebas de integración e instantáneas

- [x] 3.1 Crear `tests/Web.IntegrationTests` con `WebApplicationFactory`, MongoDB efímero y datos deterministas.
- [x] 3.2 Pruebas de rutas públicas, 404, SEO, `ads.txt`, `robots.txt`, sitemaps y *health checks*.
- [x] 3.3 Instantáneas HTML normalizadas de las páginas públicas principales.
- [x] 3.4 Prueba del guardián de entorno.

## 4. Pruebas de arquitectura

- [x] 4.1 Crear `tests/Architecture.Tests` con NetArchTest y las reglas de dependencia.
- [x] 4.2 Línea base de violaciones actuales en modo informe.

## 5. CI

- [x] 5.1 Ejecutar todas las pruebas de la solución en `deploy.yml`.

## 6. Base de trabajo con agentes

- [x] 6.1 Clonar `D:\claude-kit` en `D:\claude-kit-unautonomo` (rama `unautonomo`) sin modificar el original.
- [x] 6.2 Adaptar la copia a .NET, Razor, Blazor y OpenSpec; eliminar Android.
- [x] 6.3 Instalar agentes y skills en `.claude/` y crear `CLAUDE.md`.
- [x] 6.4 Escribir ADR-001 a ADR-009 en `docs/adr/`.

## 7. Verificación

- [x] 7.1 `dotnet build paginaWeb.slnx` sin errores.
- [x] 7.2 `dotnet test paginaWeb.slnx` en verde.
- [x] 7.3 Comprobar con la aplicación completa que el arranque contra una base con datos y sin marca (como la de producción antes de desplegar) se detiene sin escribir; se prueba con MongoDB efímero, sin conectar con producción.

## 8. Pasos manuales (persona responsable, fuera del repositorio)

- [ ] 8.1 Quitar los secretos de usuario `MongoDB:ConnectionString` y `MongoDB:DatabaseName` y usar la base de desarrollo (`docs/operacion/base-de-datos-desarrollo.md`).
- [ ] 8.2 Configurar en Dokploy el *Health Check* y el *Update Config* de Swarm (`docs/operacion/despliegue-sin-corte.md`).
- [ ] 8.3 Dar de alta el monitor de disponibilidad sobre `/health/ready`, `/`, `/ads.txt` y `/robots.txt`.
