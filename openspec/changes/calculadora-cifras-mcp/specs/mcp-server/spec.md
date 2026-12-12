# Spec Delta

## Purpose

Herramientas MCP para vigilar y proponer cambios en las cifras de la calculadora (ADR-008, ADR-013).

## ADDED Requirements

### Requirement: Cifras de la calculadora por MCP

El ámbito `solar:read` SHALL dar `solar_parameters_get` y `solar_parameters_health`. El ámbito `solar:propose` SHALL dar `solar_parameters_propose`. Ninguna herramienta SHALL aprobar, rechazar ni firmar.

#### Scenario: Leer

- **WHEN** una clave con `solar:read` llama a `solar_parameters_get`
- **THEN** recibe la versión vigente, si está firmada, cada cifra con su fuente y fecha de consulta, las ayudas con su vigencia y las propuestas pendientes

#### Scenario: Proponer

- **WHEN** una clave con `solar:propose` llama a `solar_parameters_propose` con un dato válido y su fuente
- **THEN** recibe el identificador de la propuesta, su estado «En revisión», su efecto en el ejemplo y la dirección del admin donde se revisa
- **AND** las cifras vigentes no cambian

#### Scenario: Sin ámbito

- **WHEN** una clave con solo `content:read` pide la lista de herramientas
- **THEN** no aparece ninguna herramienta `solar_*`
