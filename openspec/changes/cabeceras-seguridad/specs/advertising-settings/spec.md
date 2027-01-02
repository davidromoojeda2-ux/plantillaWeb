# Spec Delta

## Purpose

Separar la política de scripts, que se activa en el panel, de la protección contra marcos, que va siempre.

## MODIFIED Requirements

### Requirement: Content-Security-Policy

El sistema SHALL poder enviar en las páginas públicas una CSP con un nonce distinto en cada respuesta, también cuando la página sale de la caché.

#### Scenario: Página en caché

- **WHEN** dos visitas reciben la misma página de la caché con la CSP activa
- **THEN** cada una tiene su propio nonce, igual en la cabecera y en los scripts

#### Scenario: Modo inicial

- **WHEN** la CSP está desactivada
- **THEN** la cabecera solo lleva `frame-ancestors 'self'` y el HTML no lleva nonce
