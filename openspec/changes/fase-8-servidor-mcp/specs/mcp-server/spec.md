# Spec Delta

## Purpose

Servidor MCP en `/mcp` para que un agente consulte el portal (ADR-008).

## ADDED Requirements

### Requirement: Acceso con clave

`/mcp` SHALL exigir una clave válida en `Authorization: Bearer`. La sesión del admin no SHALL dar acceso a `/mcp` y una clave no SHALL dar acceso a `/admin`.

#### Scenario: Sin clave

- **WHEN** una petición llega a `/mcp` sin clave o con una desconocida
- **THEN** la respuesta es 401

### Requirement: Ámbitos por herramienta

El sistema SHALL listar solo las herramientas que permiten los ámbitos de la clave y SHALL rechazar la llamada a cualquier otra.

#### Scenario: Clave de solo lectura

- **WHEN** una clave con solo `content:read` pide la lista de herramientas
- **THEN** no aparece ninguna herramienta de escritura
- **AND** llamar a `articles_create_draft` falla sin crear nada

### Requirement: Límite de peticiones

El sistema SHALL limitar las peticiones por clave y minuto (`Mcp:RequestsPerMinute`, 60 por defecto) y SHALL responder 429 al superarlo.

#### Scenario: Límite superado

- **WHEN** una clave supera su límite en un minuto
- **THEN** las peticiones siguientes reciben 429 hasta el minuto siguiente

### Requirement: Interruptor

Con `Mcp:Enabled=false` el sistema no SHALL exponer `/mcp`.

#### Scenario: Desactivado

- **WHEN** la web arranca con `Mcp:Enabled=false`
- **THEN** `/mcp` responde igual que una ruta que no existe

### Requirement: Datos personales

Las herramientas no SHALL devolver nombre, correo ni IP de los visitantes.

#### Scenario: Comentarios

- **WHEN** un agente lista los comentarios pendientes
- **THEN** recibe el texto, el estado, la fecha y el artículo, sin datos del autor

### Requirement: Auditoría SEO limitada al sitio

`seo_audit_url` SHALL analizar solo páginas públicas del propio sitio.

#### Scenario: Otro dominio

- **WHEN** un agente pide auditar una URL de otro dominio o de `/admin`
- **THEN** la herramienta la rechaza sin hacer ninguna petición
