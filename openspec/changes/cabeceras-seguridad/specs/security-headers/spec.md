# Spec Delta

## Purpose

Que el navegador aplique las mismas protecciones básicas a cualquier respuesta del sitio.

## ADDED Requirements

### Requirement: Cabeceras en todas las respuestas

El sistema SHALL enviar `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy`, `X-Frame-Options` y una
política aplicada con `frame-ancestors 'self'` en todas las respuestas de la aplicación, una sola vez cada una.

#### Scenario: Archivos, errores y redirecciones

- **WHEN** se pide un archivo estático, una dirección que no existe, una página que falla o una que redirige
- **THEN** la respuesta lleva las mismas cabeceras que una página correcta

#### Scenario: Marco en otro sitio

- **WHEN** otro sitio incrusta una página en un marco
- **THEN** el navegador no la muestra

#### Scenario: Calculadora solar

- **WHEN** alguien pulsa «Usar mi ubicación»
- **THEN** la política de permisos deja pedir la ubicación al propio sitio

### Requirement: HSTS en producción

El sistema SHALL enviar `Strict-Transport-Security` solo en producción y por HTTPS, sin `includeSubDomains` ni
`preload`, con una duración configurable que empieza en 300 segundos.

#### Scenario: Fuera de producción

- **WHEN** la aplicación corre en otro entorno
- **THEN** no se envía la cabecera

#### Scenario: Detrás del proxy

- **WHEN** el proxy reenvía una petición con `X-Forwarded-Proto: https` en producción
- **THEN** la respuesta lleva la cabecera

### Requirement: Política del panel en modo informe

El sistema SHALL enviar en las páginas del panel una CSP que solo informa, sin bloquear nada.

#### Scenario: Script de otro dominio

- **WHEN** una página del panel carga un script de otro dominio
- **THEN** la consola del navegador avisa y el script no se bloquea
