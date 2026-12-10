# ADR-010 Motor de la calculadora solar en el dominio, con días tipo y datos incrustados

| Estado | Aceptada (decisión C1 del plan de la calculadora) |
|---|---|
| Fecha | 2026-12-10 |
| Referencias | `docs/plan-calculadora-solar.md`; cambio `calculadora-solar-motor`; `tools/solar/README.md` |

## Contexto
La calculadora da cifras de dinero (contenido YMYL). La misma estimación la usarán la página, el PDF, el bloque de artículos y el servidor MCP, y debe ser idéntica en todos. Necesita producción solar por hora sin depender de un servicio externo en cada visita.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Motor en C# en el dominio, 3 días tipo por mes y datos en el ensamblado | Un solo cálculo, probado; sin red ni base de datos | Regenerar datos exige un despliegue | Bajo |
| Motor en TypeScript en el navegador | Respuesta inmediata | Segunda copia de las fórmulas para PDF y MCP | Medio |
| Motor en Rust (WASM) | Rápido | Otra cadena de compilación para un cálculo de milisegundos | Alto |
| 8.760 horas por localidad | Sin simplificar | Diez veces más datos para ganar unos pocos puntos | Medio |
| Consultar PVGIS en cada estimación | Coordenadas exactas | Depende de un tercero y le envía la ubicación | Alto |

## Decisión
`SolarEstimator` es una función pura en `Domain/Solar`: recibe respuestas, parámetros, producción y fecha. `Infrastructure/Solar` lee un JSON incrustado generado con PVGIS 5.3 para 52 localidades y 11 superficies. Cada mes se resume en tres días tipo (tercio nublado, medio y soleado). La energía va en `double` y el dinero en `decimal`. El redondeo se hace una vez, en la aplicación.

## Consecuencias
- La simplificación se vigila con una prueba que la compara con la simulación hora a hora de 2019 a 2023 en Madrid y Bilbao: máximo aceptado, 5 %.
- Medido el 10-12-2026 en Release: la estimación más costosa (33 placas y comparación con batería) tarda unos 6 ms; la primera consulta, que además lee los datos (1,6 MB), unos 150 ms. No hace falta caché de resultados.
- La capital representa a toda la provincia: cada presentación debe avisarlo.
- Donde se muestren resultados debe verse la atribución a PVGIS.
