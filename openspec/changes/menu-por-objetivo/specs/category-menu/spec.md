# Spec Delta

## Purpose

Guiar al lector hasta la categoría que necesita según lo que quiere hacer.

## ADDED Requirements

### Requirement: Categorías agrupadas por objetivo

El menú SHALL mostrar las categorías principales activas y marcadas para el menú, agrupadas bajo el título de su objetivo. Dentro de cada grupo SHALL respetar el orden configurado. Un grupo sin categorías no SHALL mostrarse.

#### Scenario: Categorías con grupo

- **WHEN** se abre el menú y todas las categorías tienen grupo
- **THEN** cada una aparece una sola vez, bajo el título de su grupo

#### Scenario: Categoría sin grupo

- **WHEN** unas categorías tienen grupo y otras no
- **THEN** las que no lo tienen aparecen al final, en «Más temas»

#### Scenario: Ninguna categoría tiene grupo

- **WHEN** ninguna categoría tiene grupo
- **THEN** aparecen todas, sin títulos de grupo

### Requirement: Contenido de cada categoría

Cada categoría SHALL mostrar su icono, su nombre enlazado a su página y, si lo tiene, su texto del menú. El texto del enlace SHALL ser solo el nombre. Sus subcategorías activas SHALL aparecer debajo como enlaces.

#### Scenario: Con texto del menú

- **WHEN** la categoría tiene texto del menú
- **THEN** se ve bajo el nombre, fuera del enlace y asociado a él como descripción accesible

#### Scenario: Sin texto del menú

- **WHEN** la categoría no tiene texto del menú
- **THEN** se muestran solo el icono y el nombre, sin usar la descripción de la categoría

### Requirement: Acceso a la calculadora

El menú SHALL terminar con un enlace a la calculadora solar solo cuando esté disponible.

#### Scenario: Calculadora no disponible

- **WHEN** la calculadora no está disponible
- **THEN** el menú no muestra la franja ni el enlace

### Requirement: Apertura y cierre

El estado que anuncia el botón SHALL coincidir siempre con lo que se ve. El menú SHALL poder usarse con teclado, ratón y pantalla táctil, y sin JavaScript.

#### Scenario: Cerrar con Esc

- **WHEN** el menú está abierto y se pulsa `Esc`
- **THEN** se cierra, el foco queda en el botón y `aria-expanded` es `false`

#### Scenario: Abrir con el ratón

- **WHEN** el ratón se detiene sobre «Categorías»
- **THEN** el menú se abre y `aria-expanded` es `true`

#### Scenario: Pasar de largo

- **WHEN** el ratón cruza el botón sin detenerse
- **THEN** el menú no se abre

#### Scenario: Cerrar fuera

- **WHEN** el menú está abierto y se pulsa fuera de él
- **THEN** se cierra

#### Scenario: Móvil

- **WHEN** se abre el menú en una pantalla estrecha
- **THEN** se ven los enlaces principales y los grupos de categorías sin abrir otro desplegable

#### Scenario: Sin JavaScript

- **WHEN** JavaScript no está disponible en escritorio
- **THEN** el menú se abre al pasar el ratón o al llevar el foco al botón

### Requirement: SEO sin cambios

El menú no SHALL alterar las URL, la canonical, la metadescripción, los datos estructurados ni los encabezados de las páginas.

#### Scenario: Página pública

- **WHEN** se compara una página pública antes y después del cambio
- **THEN** solo cambia la cabecera del sitio
