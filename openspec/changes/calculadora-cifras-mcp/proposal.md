# Proposal

## Why

Las cifras de la calculadora (precios, costes y ayudas) viven en `parametros-solares.json`: cambiar una exige un PR y un despliegue, y nada avisa de que se han quedado viejas. La deducción del IRPF que usa vence el 31-12-2026, a 19 días de hoy, y si se prorroga hay que cambiar una fecha y desplegar.

El informe del 12-12-2026 propuso el «nivel 2» de autonomía: un agente vigila las cifras y propone cambios con su fuente por MCP, y una persona los aprueba en el admin. Nunca se publica una cifra sin revisión humana (regla del proyecto y ADR-011).

## What Changes

- **Cifras versionadas en MongoDB.** Cada aprobación crea una versión con todas las cifras editables y su firma. El archivo del repositorio sigue siendo la versión de partida y aporta lo que no se edita: etiquetas, unidades, escenarios, curvas y qué inmuebles cubre cada ayuda.
- **Propuestas.** Un agente o una persona propone un dato nuevo (valor de un parámetro, o porcentaje, base máxima o fechas de una ayuda) con fuente, dirección `https`, fecha de consulta y motivo. Queda «En revisión» y no cambia nada.
- **Aprobación y firma en el admin.** Pantalla `/admin/calculadora` con el estado de la firma, las propuestas con su efecto en el ejemplo de la página, las cifras vigentes, un formulario para proponer y el historial. Aprobar crea la versión siguiente; si la anterior estaba firmada, la nueva la firma quien aprueba. «Firmar todas las cifras» firma la versión vigente.
- **MCP.** Ámbitos nuevos `solar:read` (`solar_parameters_get`, `solar_parameters_health`) y `solar:propose` (`solar_parameters_propose`). Ninguna herramienta aprueba ni firma.
- **Lectura.** Las cifras se leen con caché de 30 segundos por proceso y, si MongoDB falla, se sigue con las últimas conocidas, como la publicidad. El puerto `ISolarParametersSource` pasa a ser asíncrono.

No cambia el HTML público, las URL, canonical, JSON-LD, Consent Mode, GTM, AdSense ni `ads.txt`. Mientras nadie apruebe nada, la calculadora calcula igual que hoy.

## Capabilities

### New Capabilities

- `solar-figures`: versiones, propuestas, aprobación, firma y vigilancia de las cifras de la calculadora.

### Modified Capabilities

- `mcp-server`: tres herramientas y dos ámbitos nuevos.

## Impact

- **Fuera de alcance**: cambiar escenarios, curvas, nombres de ayudas o inmuebles, y añadir o quitar parámetros o ayudas (siguen por PR); leer fuentes externas desde el worker (ESIOS, BOE); volver a una versión anterior desde el admin; herramienta `solar_estimate`.
- **Archivos**: `Domain/Solar/SolarFigures*.cs`, `Domain/Entities/AuditEntry.cs`, `Domain/Entities/ApiKey.cs`, `Application/Solar/*`, `Application/Security/Permissions.cs`, `Infrastructure/Solar/EmbeddedSolarParametersFile.cs` (antes `EmbeddedSolarParametersSource.cs`), `Infrastructure/Repositories/SolarFigure*.cs`, `Infrastructure/Persistence/*`, `paginaWeb/Mcp/*`, `paginaWeb/Components/Admin/SolarFigures*.razor`, el menú y la pantalla del admin, sus pruebas, `docs/operacion/{calculadora-solar,mcp}.md`, `docs/plan-calculadora-solar.md` y el ADR-013.
