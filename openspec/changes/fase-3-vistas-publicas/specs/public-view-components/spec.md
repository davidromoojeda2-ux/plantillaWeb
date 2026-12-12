# Spec Delta

## Purpose

Que las vistas del sitio público se compongan de View Components, Tag Helpers y parciales con límites claros, sin servicios inyectados, y que el HTML resultante no cambie.

## ADDED Requirements

### Requirement: HTML público idéntico

La reorganización de vistas SHALL producir exactamente el mismo HTML en todas las páginas públicas cubiertas por las instantáneas, incluidos URL, canonical, JSON-LD, Consent Mode, GTM y AdSense.

#### Scenario: Instantáneas

- **WHEN** se ejecutan las pruebas de instantáneas de portada, artículo, categoría, publicaciones, políticas, quiénes somos y contacto
- **THEN** el HTML normalizado coincide con los archivos `.verified.html` sin modificarlos

### Requirement: Vistas públicas sin servicios inyectados

Ninguna vista, parcial o layout del sitio público SHALL usar `@inject`; los datos llegan por el modelo, por un View Component o por un Tag Helper.

#### Scenario: Regla de arquitectura

- **WHEN** se ejecutan las pruebas de arquitectura
- **THEN** fallan si algún `.cshtml` bajo `paginaWeb/Views` contiene `@inject`

### Requirement: Controladores de páginas y View Components solo con casos de uso

Los controladores que pintan páginas públicas y los View Components públicos SHALL depender solo de casos de uso, no de servicios de aplicación, puertos ni repositorios.

#### Scenario: Dependencia directa de un servicio

- **WHEN** un controlador de páginas o un View Component público recibe un servicio de `Application.Services` o `Application.Interfaces`
- **THEN** la prueba de arquitectura falla

### Requirement: Layout dividido

El layout público SHALL componerse de piezas separadas para metadatos SEO, etiquetas de consentimiento y GTM, AdSense, datos estructurados del sitio, cabecera, pie, botón de WhatsApp y aviso de cookies.

#### Scenario: Cambiar el pie

- **WHEN** se modifica el componente del pie
- **THEN** no hace falta tocar el layout ni las etiquetas de Google

### Requirement: Saneado al pintar

El HTML enriquecido de los bloques de contenido SHALL sanearse al pintarse con un Tag Helper, con el mismo resultado que el saneado anterior.

#### Scenario: Marcado no permitido

- **WHEN** un párrafo guardado contiene un `<script>`
- **THEN** la página no lo incluye

### Requirement: Catálogo de componentes en desarrollo

El sitio SHALL ofrecer `/dev/componentes` con los componentes públicos y sus variantes solo en el entorno de desarrollo.

#### Scenario: Desarrollo

- **WHEN** se visita `/dev/componentes` en desarrollo
- **THEN** se muestra el catálogo con `noindex`

#### Scenario: Otros entornos

- **WHEN** se visita `/dev/componentes` fuera de desarrollo
- **THEN** la respuesta es 404
