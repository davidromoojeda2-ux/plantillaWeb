# Calculadora solar

> **Las cifras no están revisadas.** Son puntos de partida. Mientras nadie las firme, la estimación devuelve `ParametersReviewed = false` y la página responde 404 en producción aunque se encienda.

## Encender y apagar la página

La página es `/calculadora-solar`. Apagada, no existe, no se enlaza y no sale en el sitemap. Encendida, aparece en el menú, la portada, las categorías y los artículos (el pie no la enlaza desde el 12 de diciembre de 2026: no repite el menú).

Antes de encenderla, una persona tiene que:

1. Firmar las cifras (sección siguiente) y desplegar ese cambio.
2. Leer la página entera en desarrollo. Los textos están en `paginaWeb/Views/Calculadora/` y `Application/Solar/Presentation/SolarTexts.cs`; los del informe, en `Application/Solar/SolarReport.cs`.
3. Publicar el cambio de la política de privacidad (más abajo).
4. Descargar el PDF en un móvil real, también desde dentro de Instagram o Facebook, y revisar las preguntas para el instalador.

| Variable en Dokploy | Para qué | Por defecto |
|---|---|---|
| `SolarCalculator__Enabled` | `true` la enciende | `false` |
| `SolarCalculator__RelatedCategorySlug` | Categoría de los tres artículos relacionados. Vacía, no salen | vacía |
| `SolarCalculator__EstimatesPerMinute` | Cálculos por minuto e IP | `120` |
| `SolarCalculator__ReportsPerMinute` | Informes en PDF por minuto e IP | `20` |

- **Da 404 estando encendida**: faltan las firmas. El registro de arranque lo avisa.
- **`SolarCalculator__RequireReview`** solo sirve en desarrollo; en producción siempre se exige la firma. En desarrollo la página se ve con la banda «Cifras sin revisar» y `noindex`.
- **Apagarla**: `SolarCalculator__Enabled=false`. Si Google ya la indexó y no va a volver, añade una redirección.
- **Publicidad**: la ubicación «Calculadora solar, bajo el método» está en `/admin/publicidad`. Sin unidades, no sale nada.

### Texto propuesto para la política de privacidad

> **Calculadora solar.** Las respuestas que escribes se envían a nuestro servidor solo para hacer el cálculo y, si lo pides, el informe en PDF: no las guardamos ni las asociamos a ti. Si pulsas «Usar mi ubicación», tu navegador elige la provincia más cercana en tu propio dispositivo y no recibimos tus coordenadas. Para evitar abusos, contamos las peticiones por dirección IP en memoria durante un minuto.

Es una propuesta sin revisión jurídica. Se publica desde el panel, en las páginas informativas.

## Informe en PDF

«Descargar PDF» vuelve a calcular con las mismas respuestas y entrega el archivo sin guardarlo. Ocupa dos páginas; tres si se comparan baterías o hay muchos datos.
Repite las frases del resultado, salvo la tabla de «qué pesa más», y sin batería omite los supuestos de la batería.

- **Cada página** lleva fecha, versión de los parámetros y dirección de la calculadora. Sin firma, también «Cifras sin revisar».
- **No subas la versión de PDFsharp**: desde la 6.5.0 cambia de licencia ([ADR-012](../adr/ADR-012-informe-solar-pdfsharp.md)).
- **Accesibilidad**: está etiquetado para lectores de pantalla, pero falta validarlo con veraPDF o PAC. No lo anuncies como PDF/UA.
- **Si al cambiar fuentes o supuestos falla `Cabe_en_sus_paginas_sin_salirse_ni_solaparse`**, algún texto es demasiado largo: acórtalo o revisa la maquetación.

## Archivos de datos

La calculadora usa dos archivos incrustados en `Infrastructure/Solar/Data/`:

| Archivo | Qué contiene | Cómo se cambia |
|---|---|---|
| `parametros-solares.json` | Precios, costes, ayudas y curvas de consumo. Es la versión 0 de las cifras | Las cifras, en `/admin/calculadora`; etiquetas, unidades, escenarios, curvas, nombres de las ayudas y qué inmuebles cubren, en un PR |
| `produccion-solar.json` | Producción de PVGIS por localidad y superficie | Solo con `tools/solar/generar_produccion.py` (ver su [README](../../tools/solar/README.md)) |

## Cambiar y firmar las cifras

Las cifras se cambian en **`/admin/calculadora`** (Administrador y Editor), sin desplegar (ADR-013):

1. **Proponer.** En «Proponer un cambio», elige el dato, el valor o la fecha nueva, la fuente, su dirección `https`, el día
   de la consulta y el motivo. Un agente propone lo mismo por MCP (`mcp.md`). La propuesta se valida igual que el
   archivo, con los rangos de cada valor, y no cambia nada todavía.
2. **Aprobar o rechazar.** Cada propuesta pendiente enseña el valor de ahora, el propuesto, la fuente y su efecto en el
   ejemplo de la página. Al aprobar se crea una versión nueva y la calculadora la usa en menos de un minuto en todas las
   réplicas. Las demás propuestas pendientes del mismo dato quedan sustituidas.
3. **Firmar.** Marca «He contrastado cada cifra con su fuente» y pulsa «Firmar todas las cifras». La firma lleva tu
   nombre visible y la fecha, y sale en la página pública. Al aprobar un cambio sobre cifras firmadas, la versión nueva la
   firma quien aprueba; sobre cifras sin firmar, sigue sin firma.

Mientras nadie apruebe nada, valen las cifras y la firma del archivo. Las versiones se guardan en `solar_figures` y las
propuestas en `solar_figure_proposals`; aprobar, rechazar, proponer y firmar quedan en la auditoría. Para volver a un valor
anterior, propónlo y apruébalo.

La pantalla avisa de lo mismo que `solar_parameters_health`: cifras sin firmar, precios de la luz consultados hace más de
60 días, el resto hace más de un año, y ayudas que vencen en 60 días o menos.

Si MongoDB no responde, la calculadora sigue con las últimas cifras que leyó; al arrancar, con las del archivo. Si un PR
cambia un rango del archivo y la última versión ya no cabe en él, la calculadora sigue con la anterior y lo registra como
error.

### Firmar en el archivo

Para cambiar algo que no se edita en el admin, o firmar antes de tener versiones en MongoDB:

1. Contrasta cada fila de las tablas siguientes con una fuente y anótala en `fuente`, `url` y `consultado`.
2. Cambia `version` por la fecha del día.
3. Rellena `revisadoPor` con el nombre de quien revisa y `fechaRevision` con la fecha (`AAAA-MM-DD`).
4. Ejecuta `dotnet test tests/Solar.Tests -c Release`. Si un valor está incompleto o fuera de rango, el error dice cuál.
5. Actualiza las tablas de esta página y abre un PR.

En cuanto hay una versión aprobada en el admin, sus cifras y su firma mandan sobre las del archivo.

## Valores

Contrastados y firmados el 12 de diciembre de 2026 por el Equipo de redacción de unautonomo. Todos los importes llevan IVA. La columna «Fuente» del JSON lleva un resumen corto, porque se imprime en el PDF; el detalle está aquí.

| Parámetro | Valor | Antes | Fuente y cálculo | Qué falta confirmar |
|---|---|---|---|---|
| `precioEnergia` | 0,20 €/kWh | 0,20 | PVPC medio de enero a noviembre de 2026: 0,154 €/kWh sin impuestos ([Preciluz](https://preciluz.com/2026/), [pvpc.es](https://pvpc.es/historico)). Con impuesto eléctrico (5,11 %) e IVA (21 %): 0,196. Los meses van de 0,117 (febrero) a 0,210 (noviembre) | Contrastar con ESIOS de Red Eléctrica; el mercado libre a precio fijo puede ser algo más barato |
| `precioExcedentes` | 0,06 €/kWh | 0,06 | Mercado libre, octubre de 2026: Naturgy 0,06, Nordy 0,05 e Imagina 0,04 €/kWh sin impuestos ([Alianza Energética](https://alianzaenergetica.com/blog/compensacion-excedentes/)); con impuestos, de 0,05 a 0,08. El PVPC paga el precio horario, muy bajo en horas de sol | Cifras de un blog comercial; comprobar las tarifas solares de dos o tres comercializadoras |
| `potenciaContratada` | 4 kW | 4 | Supuesto editorial: potencia habitual de 3,45 a 4,6 kW | — |
| `costeFijoPorKw` | **43 €/kW al año** | 60 | Peajes 2.0TD 2026: 23,32 (P1) + 0,44 (P2) €/kW año ([Resolución CNMC, BOE-A-2025-26348](https://www.boe.es/diario_boe/txt.php?id=BOE-A-2025-26348)). Cargos, segmento 1 = 2.0TD según el RD 148/2021: 4,38 + 0,28 ([Orden TED/1524/2025](https://www.boe.es/diario_boe/txt.php?id=BOE-A-2025-26705)). Margen del PVPC: 3,11. Suma: 31,5; con impuestos, 40,1. Contador: unos 0,8 € al mes con IVA (≈ 2,9 €/kW con 4 kW) | El alquiler del contador no está confirmado; en mercado libre el término de potencia suele ser algo mayor |
| `costeFijoInstalacion` + `costeInstalacionPorKwp` | 1.000 € + 1.050 €/kWp | igual | Guías de 2026: de 1.000 a 1.500 €/kWp llave en mano y de 5.000 a 7.500 € para 5 kWp ([miautoconsumo](https://miautoconsumo.com/blog/precio-instalacion-placas-solares/), [solarplus](https://solarplus.es/precios-de-placas-solares)). La fórmula da 4.150 € para 3 kWp y 6.250 € para 5 kWp | No hay informe público de UNEF ni del IDAE con precios: contrastar con dos o tres presupuestos reales |
| `costeBateria` | **3.750 €** | 4.000 | 5 kWh instalados, gama media: de 3.000 a 4.500 € ([Aholuz](https://aholuz.com/baterias-para-autoconsumo-solar-merecen-la-pena)); valor medio del rango | Presupuestos reales |
| `capacidadBateria`, `potenciaBateria`, `rendimientoBateria` | 5 kWh, 2,5 kW, 90 % | igual | Batería LFP doméstica habitual; potencia de 2,5 a 5 kW; rendimiento de 90 a 95 % con inversor | Ficha técnica de un modelo concreto |
| `potenciaPlaca`, `superficiePlaca` | 450 W, 2,5 m² | igual | Placas residenciales de 2026: de 435 a 500 W; una de 450 W mide unos 1,9 m² ([Selectra](https://selectra.es/energia/renovacion-energetica/placas-solares/medidas)) | — |
| `potenciaMaxima`, `placasMaximasPiso` | 15 kWp, 4 placas | igual | Límites de la calculadora | — |
| `mantenimiento` | **100 € al año** | 50 | Contratos para hogares de 3 a 6 kWp: de 100 a 250 € al año ([Cronoshare](https://www.cronoshare.com/cuanto-cuesta/mantenimiento-placas-solares)); se toma el mínimo | — |
| `degradacion` | 0,5 % al año | igual | Garantías de fabricantes: de 0,25 a 0,7 %; 0,5 es el valor más citado ([SolarReviews](https://www.solarreviews.com/es/blog/guia-sobre-garantias-paneles-solares)) | — |
| `anoCambioInversor` | **año 12** | 13 | Unos 10 años según la [OCU](https://www.ocu.org/vivienda-y-energia/paneles-fotovoltaicos/informe/durabilidad-paneles-fotovoltaicos), de 10 a 15 según fabricantes | — |
| `costeCambioInversor` | 250 €/kWp | igual | Inversor medio de 800 € según la OCU, más instalación | — |
| `anoCambioBateria`, `costeCambioBateria` | año 13, 3.000 € | igual | Supuestos: garantías de 10 años o 6.000 ciclos; precio futuro algo menor que el actual | Son suposiciones sobre el futuro |

**Efecto en el ejemplo de la página** (casa en Madrid, 80 € al mes, sin batería): antes salían 4 placas, 2.890 €, 390 € al año y 8,5 años. Ahora salen 5 placas, 3.363 €, 460 € al año y 9,5 años (rango de 7,5 a 16). El cambio viene sobre todo de la parte fija de la factura: con 43 €/kW, la misma factura equivale a más kWh. La curva oficial apenas mueve el caso central.

## Escenarios

| Escenario | Producción | Precio de la luz y excedentes | Inversión |
|---|---|---|---|
| Prudente | −8 % | −10 % | +15 % |
| Favorable | +5 % | +10 % | −10 % |

Supuesto editorial. El presupuesto y el precio de la batería que aporte el visitante no varían entre escenarios.

Los factores de inversión también dan la **referencia del presupuesto**: con un presupuesto, el resultado dice si queda por debajo, dentro o por encima de lo que costaría esa instalación del caso favorable al prudente. Si se cambian, cambia también esa valoración.

## Qué explica el resultado

- **Retraso de la amortización**: si un cambio de equipo vuelve a dejar el saldo en negativo, una frase dice cuándo se recuperaba y cuándo se recupera del todo. La amortización que se muestra sigue siendo la definitiva.
- **Qué pesa más**: cada propuesta cambia de uno en uno el precio de la luz, la producción, el precio de la instalación (salvo con presupuesto) y el pago por excedentes, un 20 % a peor y a mejor. El 20 % está en el código (`SolarSensitivity.Change`), no en los parámetros.
- **Batería**: el visitante puede dar su precio y su capacidad útil. El cambio de batería cuesta la misma proporción del precio que en los parámetros (hoy, 3.000 de 4.000 €). Con batería, el resultado da el precio a partir del cual compensa frente a no ponerla.
- **Presupuesto con batería**: la comparación sin batería usa el presupuesto menos el precio de la batería; si quedan menos de 500 €, no se compara.

## Curvas de consumo

- **Meses y «Repartido»**: perfil inicial P2.0TD de 2026 de Red Eléctrica, aprobado en la [Resolución de 22-12-2025 (BOE-A-2025-27012)](https://www.boe.es/diario_boe/txt.php?id=BOE-A-2025-27012), anexo III, «de aplicación a la categoría de consumidores con peaje de transporte y distribución 2.0TD». Las 8.760 horas se reducen a la media de cada hora local (la hora 1 es de 0:00 a 1:00; los días del cambio de hora se ajustan) y al consumo diario de cada mes relativo a la media anual. Comprobado el 12-12-2026.
- **«De día» y «Por la noche»**: supuestos editoriales. Red Eléctrica no publica esas variantes.
- El perfil oficial suma millones de hogares y es más plano que el de una casa concreta: reparte el consumo de forma más uniforme y puede exagerar algo el autoconsumo de quien elige «Repartido».

Los pesos son relativos y no tienen que sumar 100. Para el perfil de un año nuevo, se recalculan con la resolución de ese año.

## Ayudas

| Identificador | Ayuda | Importe | Vigencia |
|---|---|---|---|
| `irpf-autoconsumo-vivienda` | Deducción del IRPF por autoconsumo (10 %) | 10 % de hasta 5.000 € al año | 2026-01-01 a 2026-12-31 |
| `irpf-autoconsumo-edificio` | Deducción del IRPF por autoconsumo en edificios residenciales (20 %) | 20 % de hasta 5.000 € al año | 2026-01-01 a 2026-12-31 |

Comprobadas el 12-12-2026 en el texto consolidado del [Real Decreto-ley 7/2026](https://www.boe.es/eli/es/rdl/2026/03/20/7/con), artículo 36.tres, que crea la disposición adicional sexagésima segunda de la Ley del IRPF (versión del 21-11-2026):

- Cantidades pagadas del 1 de enero al 31 de diciembre de 2026, con la instalación acabada como tarde en 2026. Efectos desde el 1 de enero de 2026.
- 10 % en inmuebles propios; 20 % en viviendas de edificios de uso predominante residencial. Las dos no se suman en la misma instalación.
- Base máxima de 5.000 € al año. Puede incluir baterías. Excluye las instalaciones afectas a una actividad económica, así que no vale para «Negocio». Exige el certificado de instalación eléctrica (CIE).
- **Sin prórroga** (comprobado el 12-12-2026 en la [Ley del IRPF consolidada](https://www.boe.es/buscar/act.php?id=BOE-A-2006-20764), última actualización del 25-11-2026). Desde marzo, la disposición solo ha cambiado en el apartado 6, que fija el orden en que se restan las deducciones: primero el Real Decreto-ley 26/2026, derogado por el Congreso, y después el 29/2026. Las fechas siguen en 2026. La deducción del 60 % que llega a 2027 es la de rehabilitación energética de edificios, no esta.

Faltando menos de tres semanas, casi nadie que empiece ahora acabará la instalación en 2026. Si se aprueba una prórroga, hay que añadirla al JSON con sus nuevas fechas.

Desde el 1 de enero de 2027 la calculadora deja de mostrarlas sola: la casilla «Cumplo los requisitos de las ayudas» solo aparece para los tipos de inmueble con alguna ayuda vigente ese día. Si la página está en caché y alguien la marca sin ayuda aplicable, el resultado lo dice.

## Reglas del cálculo que también hay que confirmar

- **Compensación**: los excedentes de un mes no pueden valer más que la energía tomada de la red ese mes, ni reducir la parte fija. Procede del artículo 14 del [RD 244/2019](https://www.boe.es/buscar/act.php?id=BOE-A-2019-5089), leído en resumen.
- **Precio único**: no distingue punta, llano y valle.
- **Precio de la luz constante** durante 25 años y sin descuento financiero.
- **Piso**: se calcula tu parte de las placas como si fuera solo tuya, sin el reparto horario con los vecinos; el aviso lo dice.
- **Tres días tipo por mes**: suele exagerar algo el ahorro. Una prueba limita la desviación al 5 %.
