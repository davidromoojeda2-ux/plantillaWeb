# Design

## Guardián de entorno de la base de datos

- Documento único `{ _id: "environment", name: "production" | "development", markedAt }` en la colección `_environment`.
- Se ejecuta en `Program.cs` **antes** de `MongoDbIndexer` (índices, migración y siembra), que hoy escriben al arrancar.
- `Production`: marca la base como `production` (siempre gana, por si alguien la marcó por error).
- Resto de entornos: solo lee. Continúa si la marca es `development`; si no hay marca y la base está vacía, la marca como `development`; en cualquier otro caso detiene el arranque con un mensaje accionable.
- `MongoDB:ClaimAsDevelopment=true` solo marca una base **sin marca**, pensado para una copia restaurada de producción (que se restaura excluyendo `_environment`).
- Alternativas descartadas: lista de servidores de producción en configuración (expone nombres de servidores en el repositorio y falla al cambiar de clúster); comprobar solo el nombre de la base (producción y desarrollo usan `portal_noticias`).

## Health checks

- `Microsoft.Extensions.Diagnostics.HealthChecks` (incluido en ASP.NET Core); comprobación propia de MongoDB con el comando `ping`, sin paquetes de terceros.
- `/health/live` no ejecuta comprobaciones (`Predicate = _ => false`); `/health/ready` ejecuta las etiquetadas `ready`.
- La respuesta es el texto de estado por defecto, sin detalles.
- El `HEALTHCHECK` de Docker usa `/health/live`: el arranque ya falla si MongoDB no está disponible, y vigilar MongoDB desde Docker reiniciaría el contenedor ante cortes breves de Atlas.

## Pruebas de integración

- `WebApplicationFactory<Program>` con entorno `Testing`.
- MongoDB efímero con **EphemeralMongo** (descarga `mongod` como paquete NuGet), porque Docker no está disponible en todos los equipos; en CI funciona igual.
- El worker de automatización se retira de los servicios en las pruebas para que no llame a proveedores externos.
- Datos de prueba deterministas (categorías, artículos, páginas, ajustes) sembrados antes de arrancar.
- Instantáneas con **Verify.Xunit**; el HTML se normaliza (sufijos `?v=` de recursos, tokens antiforgery, fechas del año en curso) para que solo cambie cuando cambia el marcado.

## Pruebas de arquitectura

- **NetArchTest.Rules** sobre los ensamblados `Domine`, `Aplication`, `Infrastructure` y `paginaWeb`.
- Línea base en `KnownViolations.cs`; la prueba falla con violaciones nuevas y con entradas de la línea base que ya no violan la regla.
