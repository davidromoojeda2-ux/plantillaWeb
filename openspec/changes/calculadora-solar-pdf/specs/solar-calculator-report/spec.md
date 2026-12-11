# Spec Delta

## Purpose

Informe en PDF de la estimación solar: contenido, descarga, límites, privacidad y accesibilidad.

## ADDED Requirements

### Requirement: Descarga del informe

La página SHALL ofrecer la descarga de un informe en PDF cuando hay un resultado, sin pedir registro, correo ni nombre.

#### Scenario: Descargar

- **GIVEN** un resultado en pantalla
- **WHEN** el visitante pulsa «Descargar PDF»
- **THEN** recibe un archivo `estimacion-solar-AAAA-MM-DD.pdf`
- **AND** la URL no cambia y el resultado sigue en pantalla

#### Scenario: Sin resultado

- **WHEN** el visitante todavía no ha llegado al resultado
- **THEN** el botón no aparece

#### Scenario: Pulsaciones repetidas

- **WHEN** el visitante pulsa dos veces mientras se prepara
- **THEN** se genera un solo informe

#### Scenario: Fallo al generar

- **WHEN** el servidor falla, no responde en 10 segundos o rechaza la petición por exceso
- **THEN** un mensaje lo explica junto al botón
- **AND** el resultado se conserva y se puede reintentar

#### Scenario: Estado a la vista

- **WHEN** se prepara el informe, termina o falla
- **THEN** el mensaje se ve junto al botón sin desplazarse

### Requirement: Cifras recalculadas en el servidor

El sistema SHALL generar el informe solo a partir de las respuestas y con el mismo motor y los mismos textos que la página. No SHALL aceptar cifras de resultado.

#### Scenario: Igual que la página

- **WHEN** se piden la estimación y el informe con las mismas respuestas
- **THEN** ahorro, amortización, inversión, instalación y avisos coinciden palabra por palabra

#### Scenario: Cifras añadidas por el navegador

- **WHEN** la petición incluye un ahorro o una amortización propios
- **THEN** el informe no los contiene

#### Scenario: Respuesta inválida

- **WHEN** la factura es de 5 €
- **THEN** responde 400 con `ProblemDetails` que señala el campo, sin generar el PDF

#### Scenario: Calculadora no disponible

- **WHEN** la calculadora está apagada o sus cifras no están firmadas en producción
- **THEN** responde 404

### Requirement: Contenido del informe

El informe SHALL incluir las respuestas, el resultado en rango, la producción y el consumo por mes, el saldo a 25 años, los supuestos con su fuente y fecha, preguntas para el instalador, la atribución a PVGIS y el aviso de que no es un presupuesto ni asesoramiento financiero.

#### Scenario: Una propuesta

- **WHEN** el visitante pide el informe sin comparar baterías
- **THEN** el informe ocupa dos páginas A4, o tres si los datos opcionales y los avisos no caben

#### Scenario: Comparación en el peor caso

- **GIVEN** una comparación con todos los datos opcionales, ayuda y avisos
- **WHEN** se genera el informe
- **THEN** contiene las dos propuestas en tres páginas como máximo
- **AND** ningún texto se sale de la página ni se solapa con otro

#### Scenario: Dato del visitante

- **WHEN** el visitante indica un presupuesto recibido
- **THEN** la inversión aparece como dato aportado por él

#### Scenario: Caracteres españoles

- **WHEN** la provincia es A Coruña
- **THEN** el texto extraído del PDF contiene tildes, `ñ` y `€` correctos

### Requirement: Origen y fecha visibles

Cada página del informe SHALL mostrar la fecha de emisión, la versión de los parámetros, la dirección de la calculadora y el número de página.

#### Scenario: Cambio de día

- **GIVEN** las 23:30 UTC del 10 de diciembre de 2026
- **WHEN** se genera el informe
- **THEN** la fecha de emisión es el 11 de diciembre de 2026

#### Scenario: Vista previa sin firmar

- **GIVEN** un entorno de desarrollo con cifras sin firmar
- **WHEN** se genera el informe
- **THEN** cada página dice «Cifras sin revisar»

### Requirement: Informe accesible

El PDF SHALL estar etiquetado, declarar título e idioma español, marcar los encabezados de las tablas y dar un texto alternativo a cada gráfico. No SHALL declararse conforme con PDF/UA si una validación no lo confirma.

#### Scenario: Lectura con lector de pantalla

- **WHEN** se examina la estructura del informe
- **THEN** los títulos, párrafos, tablas y figuras están etiquetados en orden de lectura
- **AND** las cifras de cada gráfico están también en una tabla

#### Scenario: Servidor sin fuentes instaladas

- **WHEN** el informe se genera en la imagen de Docker de producción
- **THEN** usa las fuentes propias y se lee igual que en desarrollo

### Requirement: Uso acotado y privado

El sistema SHALL limitar los informes por IP y no SHALL guardarlos, registrar las respuestas ni permitir que se almacenen en caché.

#### Scenario: Petición abusiva

- **WHEN** una misma IP supera el límite de informes por minuto
- **THEN** responde 429 con un mensaje que pide esperar
- **AND** sigue pudiendo pedir estimaciones

#### Scenario: Sin rastro

- **WHEN** se genera un informe
- **THEN** la respuesta lleva `no-store`
- **AND** no se escribe nada en la base de datos ni en el almacenamiento, y los registros no contienen las respuestas
