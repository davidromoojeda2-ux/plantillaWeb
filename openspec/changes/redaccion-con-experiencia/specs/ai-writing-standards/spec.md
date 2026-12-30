# Spec Delta

## Purpose

Fija las normas de redacción que cumple todo texto que genera, reescribe o corrige la IA en el portal: el
contexto de España, el tono, la medida del título y del resumen según el panel SEO, el uso de la palabra clave
y el aviso de las cifras sin fuente.

## ADDED Requirements

### Requirement: Contexto del portal en todas las instrucciones a la IA

Las instrucciones de generación, reescritura y corrección SHALL describir el portal como un sitio de
divulgación en español de España sobre energía solar, baterías y autoconsumo para hogares y autónomos, con
precios en euros y normativa española. Cuando una fuente se refiera a otro país, el texto MUST indicarlo y
MUST NOT presentar como aplicables en España sus precios, ayudas, impuestos, tensiones de red ni medios de
pago.

#### Scenario: Tema con una fuente extranjera

- **WHEN** la IA redacta un artículo a partir de una fuente con precios en dólares y ayudas de otro país
- **THEN** el texto deja claro que son datos de ese país y no los presenta como precios ni ayudas en España

#### Scenario: Mismo contexto en el editor

- **WHEN** una editora usa «Reescribir con IA» o «Corregir con IA»
- **THEN** las instrucciones a la IA incluyen el mismo contexto de España que la automatización

### Requirement: Tono amigable, directo y claro

El tono «amigable» SHALL indicar a la IA: tuteo, frases cortas, empezar por la respuesta y no anunciar el
tono ni el estilo. El texto generado MUST NOT contener fórmulas que describan su propio tono («con un tono
cercano», «de forma didáctica»), y el resumen MUST NOT empezar por «Descubre», «Analizamos», «Aprende» ni «Te
explicamos».

#### Scenario: El texto anuncia su tono

- **WHEN** la IA devuelve un párrafo con «te contamos, con un tono cercano, todo lo que necesitas saber»
- **THEN** la validación lo rechaza citando la frase y el reintento pide quitarla

#### Scenario: Resumen que empieza por una fórmula

- **WHEN** el resumen generado empieza por «Descubre cómo…»
- **THEN** la validación lo rechaza y pide empezar por la respuesta o el dato principal

### Requirement: Tono y país por defecto

En las configuraciones de la automatización que se creen a partir de este cambio, el tono por defecto SHALL
ser «amigable» y el país, «es». Las configuraciones ya guardadas MUST conservar su tono y su país hasta que un
administrador los cambie.

#### Scenario: Instalación nueva

- **WHEN** se crea la configuración de la automatización por primera vez
- **THEN** el tono seleccionado es «amigable» y el país es «es»

#### Scenario: Configuración existente

- **WHEN** se despliega este cambio sobre una configuración guardada con el tono «informativo»
- **THEN** la configuración sigue con el tono «informativo» hasta que un administrador lo cambie

### Requirement: Título según el panel SEO

Todo título generado, reescrito o corregido por la IA MUST medir entre el mínimo y el máximo de caracteres
que usa el panel SEO (hoy, de 20 a 65), y MUST caber entero en el resultado de búsqueda con el sufijo del
nombre del sitio, con la misma medida que la vista previa del panel. Si no cumple, el sistema MUST tratarlo
como incumplimiento con reintento correctivo. Las instrucciones a la IA MUST incluir estos límites.

#### Scenario: Título demasiado largo

- **WHEN** la IA devuelve el título «Modelo de acta para aprobar una instalación solar en la comunidad: qué
  debe incluir y cómo redactarla» (101 caracteres)
- **THEN** la validación lo rechaza indicando la longitud y el máximo, y el reintento pide un título más corto

#### Scenario: Título que no cabe con el sufijo

- **WHEN** el título mide 63 caracteres pero, con « - unautonomo», no cabe en la vista previa del resultado de
  búsqueda
- **THEN** la validación lo rechaza con el mismo motivo que muestra el panel SEO

#### Scenario: Misma regla que el panel

- **WHEN** cambian los límites del título en las reglas del panel SEO
- **THEN** la validación y las instrucciones de la IA usan los límites nuevos sin otro cambio

### Requirement: El resumen es la metadescripción

El sistema SHALL pedir a la IA un único resumen, que es el texto que el sitio publica como metadescripción.
Debe medir entre el mínimo y el máximo del panel SEO (hoy, de 70 a 160 caracteres). El sistema MUST NOT pedir
ni exigir una metadescripción aparte. Los borradores pendientes de decisión guardados antes de este cambio
MUST poder abrirse y guardarse.

#### Scenario: Resumen demasiado largo

- **WHEN** la IA devuelve un resumen de 209 caracteres
- **THEN** la validación lo rechaza indicando el rango del panel SEO y el reintento pide acortarlo

#### Scenario: Borrador pendiente anterior

- **WHEN** un administrador abre una decisión pendiente guardada antes del cambio, con resumen y
  metadescripción
- **THEN** el borrador se carga y se guarda usando el resumen, sin error por la metadescripción

### Requirement: Palabra clave sin densidad fija

Las instrucciones a la IA MUST NOT fijar una densidad de palabra clave. SHALL pedir la palabra clave en el
título, en la introducción y donde sea natural, con variantes en lugar de repetir la frase exacta.

#### Scenario: Instrucciones de generación

- **WHEN** el sistema prepara las instrucciones para generar un artículo con una palabra clave principal
- **THEN** las instrucciones piden la palabra clave en el título y la introducción y no mencionan ningún
  porcentaje de densidad

### Requirement: Límite de repetición de la frase exacta

El sistema SHALL contar, sin distinguir mayúsculas ni tildes, las apariciones de la frase exacta de la
palabra clave principal, o del título cuando no hay palabra clave. Una frase con menos de tres palabras
significativas («placas solares») es el nombre del tema y MUST NOT contarse. Si supera el máximo entre 4 y una aparición cada 300 palabras, MUST tratarlo como
incumplimiento con reintento correctivo.

#### Scenario: Frase repetida en exceso

- **WHEN** un artículo generado de 1.700 palabras repite 10 veces «subvenciones para placas solares por
  comunidad autónoma»
- **THEN** la validación lo rechaza indicando el número de repeticiones y el máximo (5)

#### Scenario: Nombre corto del tema

- **WHEN** la palabra clave es «placas solares» y el artículo la usa 12 veces
- **THEN** la validación no lo marca

#### Scenario: Uso natural

- **WHEN** un artículo de 1.700 palabras usa la frase exacta 3 veces y variantes en el resto
- **THEN** la validación no lo marca

### Requirement: Aviso de cifras sin fuente

El sistema SHALL avisar, sin bloquear, de cada bloque que contenga importes en euros, porcentajes o precios
por kWh sin ningún enlace en el propio bloque (en las tablas también cuenta un enlace en el bloque anterior o
siguiente). El aviso MUST aparecer en la validación del editor y en las decisiones pendientes de la
automatización, con la referencia al bloque.

#### Scenario: Tabla de precios sin fuente

- **WHEN** un artículo tiene una tabla con «0,12 €/kWh» por comercializadora y ningún enlace en la tabla ni en
  los bloques de al lado
- **THEN** la validación muestra un aviso de cifras sin fuente que señala esa tabla, y el artículo se puede
  guardar

#### Scenario: Cifra con enlace

- **WHEN** un párrafo dice «la deducción llega al 40 %» con un enlace a la Agencia Tributaria en el mismo
  párrafo
- **THEN** la validación no muestra aviso para ese párrafo
