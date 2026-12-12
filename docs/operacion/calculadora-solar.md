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

Todos los importes llevan IVA.

| Parámetro | Qué es | Valor | Fuente actual | Qué confirmar |
|---|---|---|---|---|
| `precioEnergia` | Precio de la energía | 0,2 €/kWh | Supuesto de la maqueta, sin contrastar | Precio medio actual con peajes, impuesto eléctrico e IVA. Comparar con facturas recientes y con el PVPC publicado por Red Eléctrica. |
| `precioExcedentes` | Pago por excedentes | 0,06 €/kWh | Supuesto de la maqueta, sin contrastar | Precio de compensación actual de varias comercializadoras y del PVPC. |
| `potenciaContratada` | Potencia contratada | 4 kW | Supuesto editorial para una vivienda | Potencia habitual de una vivienda. |
| `costeFijoPorKw` | Parte fija de la factura por kW contratado | 60 €/kW al año | Ajuste a la maqueta: 25 % de una factura de 80 € con 4 kW, sin contrastar | Término de potencia de la 2.0TD, alquiler del contador e impuestos. |
| `costeFijoInstalacion` | Instalación, parte fija | 1.000 € | Ajuste propio a precios comerciales de 1.000 a 1.500 €/kWp, sin contrastar | Reparto entre parte fija y coste por kWp con presupuestos reales. |
| `costeInstalacionPorKwp` | Instalación, por potencia | 1.050 €/kWp | Ajuste propio a precios comerciales de 1.000 a 1.500 €/kWp, sin contrastar | Informes originales de APPA y UNEF y presupuestos reales. |
| `costeBateria` | Batería instalada | 4.000 € | Supuesto de la maqueta, sin contrastar | Presupuestos reales; no se ha encontrado una fuente oficial. |
| `capacidadBateria` | Capacidad útil de la batería | 5 kWh | Supuesto de la maqueta | Capacidad **útil**, no nominal, de un modelo habitual. |
| `potenciaBateria` | Potencia de la batería | 2,5 kW | Supuesto editorial | Ficha técnica de un modelo habitual. |
| `rendimientoBateria` | Rendimiento de la batería, ida y vuelta | 90 % | Supuesto editorial | Ficha técnica, incluido el inversor. |
| `potenciaPlaca` | Potencia de cada placa | 450 W | Supuesto de la maqueta | Potencia habitual de las placas que se venden hoy. |
| `superficiePlaca` | Superficie por placa, con separación | 2,5 m² | Supuesto editorial | Medidas de la placa más la separación y los pasillos. |
| `potenciaMaxima` | Potencia máxima que calcula la herramienta | 15 kWp | Límite de la calculadora | Es un límite nuestro: con más potencia cambian tarifa y trámites. |
| `placasMaximasPiso` | Placas máximas de un piso en una instalación compartida | 4 placas | Supuesto de la maqueta | Parte razonable de una cubierta comunitaria. |
| `mantenimiento` | Mantenimiento | 50 € al año | Supuesto editorial, sin contrastar | Precio de una revisión y periodicidad. |
| `degradacion` | Pérdida de producción de las placas | 0,5 % al año | Supuesto editorial, sin contrastar | Garantía de producción de los fabricantes. |
| `anoCambioInversor` | Cambio del inversor | Año 13 | Supuesto editorial, sin contrastar | Vida útil y garantía habituales. |
| `costeCambioInversor` | Coste de cambiar el inversor | 250 €/kWp | Supuesto editorial, sin contrastar | Precio con mano de obra. |
| `anoCambioBateria` | Cambio de la batería | Año 13 | Supuesto editorial, sin contrastar | Garantía en años y ciclos. |
| `costeCambioBateria` | Coste de cambiar la batería | 3.000 € | Supuesto editorial, sin contrastar | Precio previsto; es una suposición sobre el futuro. |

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

`dia`, `repartido` y `noche` son supuestos editoriales: no se ha localizado el perfil 2.0TD oficial ni su licencia. Los pesos son relativos y no tienen que sumar 100.

## Ayudas

| Identificador | Ayuda | Importe | Vigencia |
|---|---|---|---|
| `irpf-autoconsumo-vivienda` | Deducción del IRPF por autoconsumo (10 %) | 10 % de hasta 5.000 € | 2026-03-22 a 2026-12-31 |
| `irpf-autoconsumo-edificio` | Deducción del IRPF por autoconsumo en edificios residenciales (20 %) | 20 % de hasta 5.000 € | 2026-03-22 a 2026-12-31 |

Salen del [Real Decreto-ley 7/2026](https://www.boe.es/eli/es/rdl/2026/03/20/7/con), **leído solo en resumen**. Hay que confirmar en el texto vigente:

- las fechas de inicio y fin, y si se ha prorrogado; la fecha de inicio es una estimación;
- el porcentaje, la base máxima y si se aplica por vivienda o por edificio;
- si un piso con autoconsumo compartido entra en la deducción de edificios;
- si incluye las baterías.

Desde el 1 de enero de 2027 la calculadora deja de mostrarlas sola: la casilla «Cumplo los requisitos de las ayudas» solo aparece para los tipos de inmueble con alguna ayuda vigente ese día. Si la página está en caché y alguien la marca sin ayuda aplicable, el resultado lo dice.

## Reglas del cálculo que también hay que confirmar

- **Compensación**: los excedentes de un mes no pueden valer más que la energía tomada de la red ese mes, ni reducir la parte fija. Procede del artículo 14 del [RD 244/2019](https://www.boe.es/buscar/act.php?id=BOE-A-2019-5089), leído en resumen.
- **Precio único**: no distingue punta, llano y valle.
- **Precio de la luz constante** durante 25 años y sin descuento financiero.
- **Piso**: se calcula tu parte de las placas como si fuera solo tuya, sin el reparto horario con los vecinos; el aviso lo dice.
- **Tres días tipo por mes**: suele exagerar algo el ahorro. Una prueba limita la desviación al 5 %.
