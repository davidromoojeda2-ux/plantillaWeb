# Spec Delta

## Purpose

Datos solares y parámetros económicos de la calculadora, con fuente, vigencia y revisión humana.

## ADDED Requirements

### Requirement: Cobertura de los datos solares

El sistema SHALL disponer de producción por kWp para las 50 capitales de provincia, Ceuta y Melilla, en todas las orientaciones e inclinaciones que ofrece la calculadora.

#### Scenario: Catálogo completo

- **WHEN** se consulta el catálogo
- **THEN** contiene 52 localidades con 11 superficies cada una
- **AND** los días de cada mes suman los días naturales de un año de 365 días

#### Scenario: Coincidencia con la fuente

- **WHEN** se suma la producción anual de una superficie
- **THEN** difiere un 1 % como máximo del total anual de PVGIS guardado con ella

#### Scenario: Hora local de Canarias

- **WHEN** se comparan Las Palmas y Madrid
- **THEN** cada una expresa sus horas en su propia hora local

### Requirement: Sin llamadas externas al calcular

El sistema SHALL calcular sin llamar a servicios externos.

#### Scenario: PVGIS no responde

- **WHEN** PVGIS está caído
- **THEN** la estimación funciona igual

### Requirement: Atribución de los datos solares

Los datos solares SHALL incluir su fuente, la versión del servicio, la fecha de obtención y los parámetros de consulta.

#### Scenario: Consulta de la fuente

- **WHEN** se lee el origen de los datos
- **THEN** indica PVGIS, del Centro Común de Investigación de la Comisión Europea, su versión y la fecha

### Requirement: Parámetros trazables

Cada precio, coste y ayuda SHALL llevar unidad, indicación de IVA cuando sea un importe, fuente y fecha de revisión. El sistema SHALL rechazar un conjunto de parámetros incompleto o fuera de rango.

#### Scenario: Parámetro sin fuente

- **WHEN** un parámetro no indica su fuente
- **THEN** la carga falla con el nombre del parámetro

#### Scenario: Ayuda sin fecha de fin

- **WHEN** una ayuda no indica hasta cuándo está vigente
- **THEN** la carga falla con el nombre de la ayuda

### Requirement: Firma humana de los parámetros

El sistema SHALL considerar revisados los parámetros solo si constan la persona y la fecha de revisión del conjunto vigente.

#### Scenario: Sin firma

- **WHEN** falta la persona o la fecha
- **THEN** los parámetros constan como no revisados
