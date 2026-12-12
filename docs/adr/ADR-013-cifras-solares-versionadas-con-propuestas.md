# ADR-013 Cifras de la calculadora versionadas en MongoDB, con propuestas de agentes y firma humana

| Estado | Aceptada |
|---|---|
| Fecha | 2026-12-12 |
| Referencias | Cambio `calculadora-cifras-mcp`; amplía [ADR-011](ADR-011-parametros-solares-con-firma.md); [ADR-008](ADR-008-mcp-con-claves-con-ambitos.md); `docs/operacion/calculadora-solar.md` |

## Contexto
Con el ADR-011, cambiar un precio exige un PR y un despliegue, y nada avisa de que una cifra se ha quedado vieja. Se quiere que un agente vigile las cifras y proponga cambios por MCP sin que ninguna cifra llegue al público sin revisión humana.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Versiones en MongoDB sobre el archivo, con propuestas y aprobación en el admin | Sin desplegar; el archivo sigue mandando en el esquema; mismo patrón que la publicidad | Lectura asíncrona con caché; una pantalla más | Medio |
| El agente abre PR al archivo | Sin código nuevo | Despliegue por cada cambio; el agente necesita acceso al repositorio | Bajo |
| El agente aplica cambios dentro de márgenes | Máxima autonomía | Publica cifras económicas sin revisión: contra la regla del proyecto | Alto |

## Decisión
El archivo es la versión 0 y aporta todo lo que no se edita. Cada aprobación crea una versión con todas las cifras editables, que se superpone al archivo y se valida con el mismo lector. Agentes y personas proponen un dato con fuente; solo una persona con `SolarFiguresApprove` aprueba, rechaza o firma. La versión nueva hereda la firma solo si la anterior estaba firmada, y la firma quien aprueba. El MCP gana `solar:read` y `solar:propose`; ningún ámbito aprueba ni firma.

## Consecuencias
- `ISolarParametersSource` pasa a ser asíncrono, con caché de 30 segundos y la última versión conocida si MongoDB falla.
- Escenarios, curvas y la lista de parámetros y ayudas siguen cambiando por PR.
- La firma del archivo solo cuenta mientras no haya versiones en MongoDB.
- Leer fuentes externas (ESIOS, BOE) desde el servidor queda fuera: lo hace el agente, que cita la fuente.
