# Spec Delta

## Purpose

Escritura de contenido por agentes, siempre pendiente de revisión humana.

## ADDED Requirements

### Requirement: Borradores en revisión

Todo artículo creado o editado por un agente SHALL quedar «En revisión» y marcado como generado con IA. Ninguna herramienta SHALL publicar, programar, aprobar ni borrar.

#### Scenario: Crear

- **WHEN** un agente crea un borrador
- **THEN** el artículo queda «En revisión» y no es visible en el sitio público

#### Scenario: Editar un borrador ya aprobado

- **WHEN** un agente edita un borrador que una persona había aprobado
- **THEN** la aprobación se anula y el artículo vuelve a «En revisión»

### Requirement: Contenido publicado intocable

Un agente no SHALL poder modificar un artículo publicado o programado, ni cambiar el slug de uno que estuvo publicado.

#### Scenario: Artículo publicado

- **WHEN** un agente intenta editar un artículo publicado
- **THEN** la herramienta responde con un error y el artículo no cambia

### Requirement: Importación segura de imágenes

`media_import_from_url` SHALL aceptar solo URL `https` que resuelvan a direcciones públicas, con un máximo de 10 MB, y SHALL exigir texto alternativo.

#### Scenario: Dirección interna

- **WHEN** la URL o una redirección apunta a una dirección privada o local
- **THEN** la importación se rechaza

### Requirement: Corridas de automatización

`automation_run` SHALL pedir una corrida manual solo si no hay otra en curso ni pedida.

#### Scenario: Corrida en curso

- **WHEN** ya hay una corrida en curso
- **THEN** la herramienta responde que está ocupada y no encola otra
