## ADDED Requirements

### Requirement: Gestión de autores
El sistema SHALL permitir crear, editar, desactivar y borrar autores a quien tenga el permiso de gestionar autores, y SHALL registrar cada acción en la auditoría.

#### Scenario: Dirección repetida
- **WHEN** se guarda un autor con el slug de otro
- **THEN** se rechaza y no cambia nada

#### Scenario: Autor con artículos
- **WHEN** se intenta borrar un autor que firma algún artículo o que usa la automatización
- **THEN** se rechaza y se propone desactivarlo

#### Scenario: Cambio de nombre
- **WHEN** se cambia el nombre de un autor
- **THEN** sus artículos muestran el nombre nuevo

#### Scenario: Enlaces no seguros
- **WHEN** un perfil o la foto no es una dirección `https` o, en la foto, una ruta del sitio
- **THEN** se rechaza

### Requirement: Autor de un artículo
El sistema SHALL guardar en el artículo una referencia al autor y SHALL rechazar un autor que no exista.

#### Scenario: Autor desactivado
- **WHEN** se elige un autor desactivado para un artículo que no era suyo
- **THEN** se rechaza; un artículo que ya firmaba se puede seguir editando

#### Scenario: Artículo generado con IA
- **WHEN** la automatización o un agente crea un artículo
- **THEN** lo firma el autor de su sección con los datos actuales del panel, y el equipo si esa persona está desactivada

### Requirement: Página pública de autor
El sistema SHALL mostrar en `/autores/{slug}` la biografía, las credenciales, los perfiles y los artículos publicados de un autor con biografía.

#### Scenario: Autor sin biografía
- **WHEN** se visita la página de un autor sin biografía
- **THEN** responde 404 y sus artículos muestran el nombre sin enlace

#### Scenario: Borradores
- **WHEN** un autor tiene artículos sin publicar
- **THEN** no aparecen en su página

#### Scenario: Cambio de dirección
- **WHEN** cambia el slug de un autor con página
- **THEN** la dirección anterior redirige con 301 a la nueva

#### Scenario: Datos estructurados
- **WHEN** Google lee un artículo o una página de autor
- **THEN** encuentra `Person` u `Organization` según el tipo de autor, con su página y sus perfiles

### Requirement: Migración de las firmas actuales
El sistema SHALL crear al arrancar un autor por cada firma distinta y enlazar los artículos sin autor, sin cambiar su fecha de actualización.

#### Scenario: Repetir la migración
- **WHEN** la aplicación vuelve a arrancar
- **THEN** no se duplican autores ni se sobrescribe lo editado en el panel
