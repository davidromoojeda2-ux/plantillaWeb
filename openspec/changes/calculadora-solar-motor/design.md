# Design

## Context

El plan (`docs/plan-calculadora-solar.md`) fija el enfoque: motor en C#, sin fórmulas en el navegador. Este diseño concreta la primera entrega. Lo usarán más tarde la página, el PDF, el bloque de artículos y el servidor MCP, así que el resultado debe llevar todo lo que necesitan y redondearse en un solo sitio.

## Goals / Non-Goals

**Goals**
- Mismas respuestas, parámetros y datos: mismo resultado.
- Error del ahorro por simplificar el tiempo igual o inferior al 5 % frente a la simulación hora a hora.
- Cambiar un precio sin tocar código.

**Non-Goals**
- Precio distinto por horas, 3.0TD, coordenadas exactas y sombras detalladas.
- Decidir las cifras: las firma una persona.

## Decisions

### D1. Capas

| Capa | Piezas |
|---|---|
| `Domain/Solar` | `SolarEstimator` (fachada pura), `HourlyBalance`, `Battery`, `MonthlySettlement`, `CashFlow`, `SystemSizing` y los tipos de entrada y salida |
| `Application/Solar` | `EstimateSolarSavingsQuery` y su handler; puertos `ISolarProductionCatalog` y `ISolarParametersSource`; redondeo |
| `Infrastructure/Solar` | `EmbeddedSolarProductionCatalog` y `EmbeddedSolarParametersSource` |

El dominio no lee archivos ni el reloj: recibe datos, parámetros y fecha. El handler toma la fecha de `TimeProvider` en `Europe/Madrid`. La consulta no lleva `RequiresPermission`: será pública.

Energía en `double` (kWh); dinero en `decimal`. La conversión se hace una vez por mes, en `MonthlySettlement`.

### D2. Tres días tipo por mes, no uno

Un día medio esconde los nublados y exagera el autoconsumo. Se ensayó el 10-12-2026 con series horarias de PVGIS 2019–2023 (sur, 30°, 3.600 kWh al año, 1,8 a 4,5 kWp, con y sin batería de 5 kWh, dos curvas de consumo de prueba). Desviación máxima del ahorro frente a la serie completa:

| Días tipo por mes | Madrid | Bilbao |
|---|---|---|
| 1 | +5,3 % | **+11,9 %** |
| 3 | +2,9 % | +4,3 % |
| 5 | +2,2 % | +3,7 % |

Se usan **tres** (tercio nublado, medio y soleado de cada mes), cada uno con su número de días: 864 horas por año. Cinco apenas mejoran y aumentan los datos. La desviación es siempre al alza, así que se documenta y la cubre el escenario prudente. No hace falta el factor de corrección que preveía el plan.

*Alternativa descartada*: 8.760 horas por localidad y orientación; multiplica por diez los datos incrustados.

### D3. Datos solares

- 52 localidades (capitales de provincia, Ceuta y Melilla) × 11 superficies: inclinación de 30° y 45° con orientación sur, sureste, suroeste, este y oeste, y cubierta plana (10° al sur). El norte no se ofrece.
- Forma del día: `seriescalc` de 2019 a 2023, pasada de UTC a hora local (`Atlantic/Canary` en Canarias, `Europe/Madrid` en el resto) y agrupada en tercios.
- Total del mes: `PVcalc`, que usa la serie larga. Los días tipo se escalan para que sumen ese total.
- Pérdidas del sistema: 14 %, el valor usado en las consultas del plan. Las sombras las aplica el motor.
- Son 572 combinaciones de unos 4 MB cada una. La herramienta va de cuatro en cuatro (de una en una tardaba más de dos horas), guarda las respuestas en una caché local ignorada por git, reintenta 429 y 5xx y se puede reanudar.
- El archivo lleva versión, fecha, parámetros de consulta, atribución y total anual por superficie. Solo guarda horas con producción.

### D4. Balance horario

Por cada día tipo: `autoconsumo = mín(producción, consumo)`. La batería carga con el excedente y descarga en el déficit, limitada por capacidad útil, potencia y rendimiento de ida y vuelta (la pérdida se aplica al cargar). El día empieza y acaba con la misma carga, así que no se crea ni se pierde energía entre días. Un día repetido se estabiliza desde la batería vacía o desde la llena, de modo que bastan cuatro pasadas.

### D5. Compensación mensual y precio único

```text
ahorro del mes = autoconsumo × precio + mín(excedentes × pago, energía de red × precio)
```

Precios con impuestos. Se usa un precio medio único: la mayoría de visitantes conoce su factura, no su reparto por periodos. Es una simplificación visible en los supuestos. El límite mensual procede del artículo 14 del RD 244/2019, leído solo en resumen: **la persona que firma debe confirmarlo en el BOE**.

### D6. Consumo desde la factura

`kWh al año = (factura × 12 − coste fijo) ÷ precio`. El coste fijo depende de la potencia contratada (valor por defecto en los parámetros). Si el resultado baja de 500 kWh, devuelve un error en el campo de la factura en lugar de una cifra absurda.

### D7. Tamaño

Se prueba cada número de placas, desde 2, hasta el menor de estos límites: superficie útil, 15 kW, máximo de placas por tipo de inmueble y producción anual no superior al consumo. Gana el de mayor beneficio neto a 25 años en el escenario central; en empate, el más pequeño. Si ni dos placas caben en la regla de producción, se proponen dos y se avisa. Si el visitante fija las placas, no se busca.

Los escenarios se calculan sobre el tamaño ya elegido, para que los tres describan la misma instalación.

### D8. Dinero

- Inversión = coste fijo + coste por kWp + batería. Esta forma evita que una instalación mayor salga más barata por un salto de tramo.
- Un presupuesto propio sustituye a la inversión y exige indicar el número de placas. No se admite al comparar con y sin batería: no se sabría a cuál corresponde.
- Flujo a 25 años con degradación, mantenimiento y cambio de inversor y batería. Precio de la luz constante y sin descuento financiero.
- **Amortización**: momento a partir del cual el saldo acumulado ya no vuelve a ser negativo. Si un cambio de batería lo hunde otra vez, cuenta la recuperación posterior. Si no llega en 25 años, no hay cifra: el resultado dice que no se recupera.
- Las ayudas no entran en ningún escenario. Se devuelven aparte, con importe y amortización alternativa, si el visitante dice que cumple los requisitos y la fecha está dentro de la vigencia.

### D9. Parámetros

JSON con `version`, `revisadoPor`, `fechaRevision` y, por valor: número, unidad, IVA incluido, fuente, URL y vigencia. `revisadoPor` empieza vacío y **el resultado lo refleja** (`ParametersReviewed`). La entrega 2b no podrá activar la página mientras sea falso.

Los parámetros incompletos o fuera de rango hacen fallar las pruebas y la primera lectura. No se añade un validador al arranque: el worker también usa `AddInfrastructure` y no necesita estos datos. Los dos adaptadores son `Singleton` con carga diferida.

### D10. Salida

`SolarEstimate` contiene una propuesta, o dos si se pide comparar, y cada una: tamaño, escenarios, 12 meses, 25 años, ayudas y avisos con código. Además, supuestos, versión de los datos y versión de los parámetros. El ahorro se redondea a decenas de euros y los años a medios, **solo en la aplicación**, para que web, PDF y MCP den la misma cifra. Los códigos de aviso no llevan texto: la redacción es de cada presentación.

## Risks / Trade-offs

- **Las cifras iniciales no están contrastadas** → `revisadoPor` vacío, ficha con fuentes en `docs/operacion/calculadora-solar.md` y página bloqueada.
- **No se ha localizado la curva 2.0TD oficial ni su licencia** → la curva «repartido» nace marcada como supuesto editorial. Las pruebas usan curvas propias, no las del archivo.
- **No se ha confirmado que PVGIS no añada condiciones de uso** → se comprueba antes de subir los datos al repositorio; se incluye la atribución.
- **La capital no representa a toda la provincia** → aviso en el resultado.
- **Piso en comunidad** → aproximación: tu parte de las placas, sin modelar el reparto horario con los vecinos. Aviso propio.

## Migration Plan

No hay datos que migrar. Se integra sin activar nada; revertir es quitar el commit.

## Open Questions

Ninguna bloquea esta entrega. Para la 2b: quién firma las cifras (C3 del plan) y la confirmación de C4; aquí se aplica la recomendación del plan, ayudas fuera del resultado central.
