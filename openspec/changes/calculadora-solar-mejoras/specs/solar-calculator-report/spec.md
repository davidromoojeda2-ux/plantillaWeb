# Spec Delta

## ADDED Requirements

### Requirement: Frases nuevas del resultado en el informe

El informe SHALL incluir, cuando apliquen, la explicación del retroceso, la frase de qué pesa más, el precio límite de la batería, la valoración del presupuesto y el aviso de ayuda no aplicable, con las mismas palabras que la página. La tabla de qué pesa más no SHALL incluirse.

#### Scenario: Igual que la página

- **WHEN** se piden la estimación y el informe con las mismas respuestas
- **THEN** cada frase nueva de la página aparece en el informe

#### Scenario: Datos de la batería

- **WHEN** el visitante indica el precio y la capacidad de la batería
- **THEN** «Tus respuestas» los incluye

#### Scenario: Tamaño

- **WHEN** se genera el informe de una sola propuesta con presupuesto y todas las frases nuevas
- **THEN** ocupa dos páginas y ningún texto se sale ni se solapa

### Requirement: Supuestos del resultado

Si ninguna propuesta lleva batería, el informe no SHALL listar los supuestos de la batería. La sección «Supuestos y fuentes» de la página los sigue mostrando todos.

#### Scenario: Sin batería

- **WHEN** se genera el informe de una propuesta sin batería
- **THEN** ningún supuesto de la lista habla de la batería
