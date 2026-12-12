# Spec Delta

## Purpose

Permite saber si la aplicación está viva y lista para recibir tráfico, para que los despliegues no corten el servicio y un monitor externo avise de caídas.

## ADDED Requirements

### Requirement: Endpoint de vida

La aplicación SHALL responder `200` con el texto `Healthy` en `GET /health/live` mientras el proceso atienda peticiones, sin consultar dependencias externas.

#### Scenario: Proceso en marcha

- **WHEN** se pide `/health/live`
- **THEN** la respuesta es `200` y no depende de MongoDB

### Requirement: Endpoint de disponibilidad

La aplicación SHALL responder en `GET /health/ready` con `200` si MongoDB responde a un *ping* y con `503` si no responde, sin incluir en el cuerpo nombres de servidores, cadenas de conexión ni excepciones.

#### Scenario: MongoDB disponible

- **WHEN** MongoDB responde
- **THEN** `/health/ready` devuelve `200` y `Healthy`

#### Scenario: MongoDB no disponible

- **WHEN** MongoDB no responde
- **THEN** `/health/ready` devuelve `503` y `Unhealthy`, sin detalles internos

### Requirement: Imagen con comprobación de salud

La imagen Docker SHALL declarar un `HEALTHCHECK` contra `/health/live`, de modo que el orquestador solo retire el contenedor anterior cuando el nuevo esté sano.

#### Scenario: Despliegue con arranque previo

- **WHEN** Dokploy despliega una versión nueva con la política `start-first`
- **THEN** el contenedor anterior sigue atendiendo hasta que el nuevo está sano
