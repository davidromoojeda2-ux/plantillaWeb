# Spec Delta

## Purpose

Definir la paleta del sitio en un solo lugar para poder cambiarla sin buscar códigos de color.

## ADDED Requirements

### Requirement: Paleta única en los tokens

Los colores de marca SHALL definirse solo en `@theme` de `paginaWeb/Styles/tailwind.css`. Las vistas, los estilos, los componentes y los scripts SHALL usar los tokens.

#### Scenario: Código de marca suelto

- **WHEN** una vista, un estilo o un script contiene un código hexadecimal de la paleta de marca, anterior o vigente
- **THEN** la prueba de arquitectura falla e indica el archivo

### Requirement: Contraste suficiente

El texto sobre los fondos de marca SHALL cumplir WCAG 2.1 AA (4,5:1 en texto normal).

#### Scenario: Texto atenuado sobre amarillo

- **WHEN** un panel amarillo muestra texto secundario
- **THEN** usa un color con contraste de al menos 4,5:1 sobre ese amarillo
