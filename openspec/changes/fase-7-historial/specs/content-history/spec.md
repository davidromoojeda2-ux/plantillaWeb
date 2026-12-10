## ADDED Requirements

### Requirement: Versiones al guardar
El sistema SHALL guardar una versión con el contenido completo, quién y cuándo, cada vez que cambia el contenido de un artículo o de una página informativa, y SHALL conservar las 50 últimas de cada uno.

#### Scenario: Guardar sin cambios
- **WHEN** se guarda un artículo sin cambiar su contenido, o solo cambia su estado
- **THEN** no se crea una versión nueva

#### Scenario: Contenido anterior al historial
- **WHEN** se edita por primera vez un artículo que no tenía versiones
- **THEN** quedan dos: el estado anterior y el nuevo

#### Scenario: Edición de un agente
- **WHEN** un agente cambia un borrador por MCP
- **THEN** la versión lleva el nombre del agente y consta como pendiente de aprobación

#### Scenario: No se puede guardar la copia
- **WHEN** falla la copia del estado anterior
- **THEN** el artículo no se modifica

#### Scenario: Contenido borrado
- **WHEN** se borra un artículo o una página
- **THEN** se borran sus versiones

### Requirement: Comparación
El sistema SHALL mostrar qué cambia entre una versión y la anterior, o entre una versión y el contenido actual.

#### Scenario: Palabras cambiadas
- **WHEN** un párrafo cambia en parte
- **THEN** se señalan las palabras quitadas y las añadidas

#### Scenario: Solo cambia el formato
- **WHEN** el texto de un bloque es igual y cambia un enlace o la negrita
- **THEN** el bloque se señala como cambio de formato

### Requirement: Restauración
El sistema SHALL permitir restaurar una versión a quien pueda editar ese contenido, SHALL crear con ello una versión nueva y SHALL registrarlo en la auditoría, sin cambiar la dirección ni el estado.

#### Scenario: Restaurar un artículo publicado
- **WHEN** se restaura una versión revisada de un artículo publicado
- **THEN** la página pública muestra ese contenido en la misma dirección y las demás versiones se conservan

#### Scenario: Versión de IA sin aprobar
- **WHEN** se restaura una versión de IA que nadie aprobó en un artículo publicado o programado
- **THEN** se rechaza; en un borrador, el artículo vuelve a revisión

#### Scenario: Referencias que ya no existen
- **WHEN** la categoría, el autor o la portada de la versión ya no están disponibles
- **THEN** se mantienen los actuales y se avisa

#### Scenario: Sin permiso
- **WHEN** alguien que no puede editar el contenido pide ver o restaurar sus versiones
- **THEN** se deniega
