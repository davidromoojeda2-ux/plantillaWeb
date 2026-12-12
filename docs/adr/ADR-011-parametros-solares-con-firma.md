# ADR-011 Parámetros de la calculadora en el repositorio, con fuente, vigencia y firma

| Estado | Aceptada |
|---|---|
| Fecha | 2026-12-10 |
| Referencias | `docs/operacion/calculadora-solar.md`; cambio `calculadora-solar-motor` |

## Contexto
Los precios, costes y ayudas cambian y deciden el resultado. Las cifras de partida son supuestos sin contrastar, y el proyecto no publica datos económicos sin revisión humana.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| JSON en el repositorio, incrustado | Cada cambio pasa por un PR y queda en el historial | Cambiar un precio exige desplegar | Bajo |
| MongoDB con pantalla en el admin | Cambios sin desplegar | Pantalla, permisos y auditoría antes de tener la página | Medio |
| Constantes en el código | Nada que leer | Sin fuente ni vigencia junto al valor | Alto |

## Decisión
`parametros-solares.json` guarda cada valor con unidad, IVA, fuente y fecha de consulta, y cada ayuda con su vigencia. La lectura rechaza los valores incompletos, desconocidos o fuera de un rango creíble y dice cuál. `revisadoPor` y `fechaRevision` nacen vacíos, y el resultado expone `ParametersReviewed`. Las ayudas no entran en los escenarios.

## Consecuencias
- La página no podrá activarse mientras `ParametersReviewed` sea falso (entrega 2b).
- Cualquier cambio de un valor exige renovar la firma: es una regla de revisión del PR, no la comprueba el código.
- Una ayuda deja de aplicarse sola al pasar su fecha, en hora peninsular.
- El error de datos aparece en las pruebas y en la primera consulta, no al arrancar: el worker comparte el registro y no los necesita.
- La edición desde el admin queda para la entrega 3, tras el mismo puerto `ISolarParametersSource`.

## Ampliación
El [ADR-013](ADR-013-cifras-solares-versionadas-con-propuestas.md) convierte el archivo en la versión de partida: las cifras se cambian con propuestas que una persona aprueba y firma en el admin.
