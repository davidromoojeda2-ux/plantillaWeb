# Spec Delta

## Purpose

Que el texto escrito por la IA llegue a la persona que lo revisa sin restos del asistente y con los datos
dudosos señalados. Ninguna de estas comprobaciones sustituye a la revisión humana.

## ADDED Requirements

### Requirement: Restos del asistente de IA

La validación de un artículo generado MUST dar un error por cada resto del asistente en el título, el resumen, la
metadescripción o los bloques: fórmulas de despedida o de presentación del asistente, menciones a sí mismo como
modelo y marcadores entre corchetes sin rellenar. El error MUST citar el resto y decir dónde está. MUST NOT
buscar en los bloques de código.

#### Scenario: Despedida del asistente
- **WHEN** el último párrafo generado termina con «Espero que te sirva»
- **THEN** la validación falla, cita «Espero que te sirva» y se aplica el reintento correctivo

#### Scenario: Mención al modelo
- **WHEN** un párrafo dice «Como modelo de lenguaje, no puedo consultar precios»
- **THEN** la validación falla y cita «Como modelo de lenguaje»

#### Scenario: Marcador sin rellenar
- **WHEN** el resumen contiene «[nombre de la empresa]»
- **THEN** la validación falla y cita el marcador

#### Scenario: Frases normales parecidas
- **WHEN** el texto dice «si no tengo acceso a la cubierta», «tecnologías como inteligencia artificial» o «aquí
  tienes la tabla de precios»
- **THEN** no se detecta ningún resto

#### Scenario: Corchetes que no son un resto
- **WHEN** el texto contiene `[1]`, `[sic]`, `[…]`, `[€/kWh]` o `[DATO PENDIENTE: precio del kWh]`
- **THEN** no se detecta ningún resto

### Requirement: Revisor de datos independiente

Antes de guardar un artículo generado, la automatización MUST pedir una revisión de datos en una llamada de IA
separada que solo reciba el título, el resumen, el cuerpo, el país configurado y el idioma. MUST NOT recibir el
tema de origen, el fragmento de la búsqueda ni el prompt de redacción. La revisión MUST señalar los lugares,
organismos y normas que no sean del país configurado y las cifras que se contradigan dentro del texto.

#### Scenario: Lugar de otro país
- **WHEN** el país es España y el texto recomienda pedir la ayuda en «la oficina de Guadalajara, Jalisco»
- **THEN** el detalle de la corrida muestra una observación de tipo lugar con esa cita y su motivo

#### Scenario: Sin observaciones
- **WHEN** el revisor no encuentra nada
- **THEN** el detalle de la corrida dice que la revisión de datos no encontró nada que señalar

#### Scenario: Cita que no está en el texto
- **WHEN** el revisor devuelve una observación cuya cita no aparece en el artículo
- **THEN** esa observación se descarta

### Requirement: La revisión de datos no decide

La revisión de datos MUST NOT cambiar el texto, publicar ni impedir que el artículo quede «En revisión». Sus
tokens MUST sumarse a los de la corrida. Si falla, el artículo MUST guardarse igual y el detalle de la corrida
MUST decir que la revisión no se pudo hacer.

#### Scenario: Con observaciones
- **WHEN** el revisor señala dos datos
- **THEN** el artículo se guarda «En revisión» sin cambios en el texto

#### Scenario: El proveedor falla
- **WHEN** la llamada de revisión da un error
- **THEN** el artículo se guarda «En revisión» y la corrida indica que los datos están sin revisar

#### Scenario: Corrida detenida
- **WHEN** alguien pulsa «Detener» durante la revisión
- **THEN** la corrida se detiene y no guarda ese artículo
