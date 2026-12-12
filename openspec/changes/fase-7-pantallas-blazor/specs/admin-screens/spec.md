# Spec Delta

## Purpose

Gestionar el sitio desde pantallas coherentes que no recargan la página y que respetan los permisos de cada rol.

## ADDED Requirements

### Requirement: Permisos por pantalla

Cada pantalla SHALL abrirse solo con su permiso, y cada acción SHALL comprobarse en la capa de aplicación.

#### Scenario: Editor sin permiso de configuración

- **WHEN** una persona con rol Editor abre la automatización
- **THEN** puede ejecutarla y detenerla, pero no ve «Pausar» ni «Configuración»

#### Scenario: Autor en el inicio

- **WHEN** una persona con rol Autor abre el inicio
- **THEN** no recibe los comentarios pendientes ni los ajustes de comunidad

### Requirement: Configuración de la automatización

La configuración SHALL conservar las claves que no se cambian y SHALL rechazarse si está habilitada y le falta algo imprescindible.

#### Scenario: Guardar sin escribir las claves

- **WHEN** se guarda con las claves en blanco y ya estaban configuradas
- **THEN** se conservan

#### Scenario: Habilitada sin categorías

- **WHEN** se guarda habilitada y sin ninguna categoría
- **THEN** no se guarda nada, se dice qué falta y no se pierde lo escrito

#### Scenario: Guardar mientras está pausada

- **WHEN** se guarda la configuración con la automatización pausada
- **THEN** sigue pausada

### Requirement: Reglas de las categorías

Guardar una categoría SHALL respetar dos niveles y una dirección única, desde cualquier pantalla.

#### Scenario: Sin dirección

- **WHEN** se crea una categoría sin escribir la dirección
- **THEN** sale del nombre y, si ya existe, lleva un número

#### Scenario: Cambiar solo el orden

- **WHEN** se edita una categoría sin cambiar su nombre ni su dirección
- **THEN** conserva su dirección pública

#### Scenario: Tercer nivel

- **WHEN** se intenta colgar una categoría de una subcategoría, o convertir en subcategoría una que tiene las suyas
- **THEN** se rechaza y se explica por qué

#### Scenario: Borrar una principal

- **WHEN** se borra una categoría principal
- **THEN** se borran también sus subcategorías y el menú público se actualiza

### Requirement: Páginas fijas

La lista de páginas SHALL impedir borrar las páginas fijas.

#### Scenario: Contacto

- **WHEN** se abre la lista de páginas
- **THEN** «Contacto» no ofrece «Eliminar», y la aplicación rechaza su borrado

### Requirement: Sin recargas que pierdan texto

El panel SHALL NOT recargar por su cuenta una página con un formulario de artículo o de página.

#### Scenario: Otra persona publica mientras se escribe

- **WHEN** alguien guarda un artículo mientras otra persona escribe el suyo
- **THEN** la página de quien escribe no se recarga
