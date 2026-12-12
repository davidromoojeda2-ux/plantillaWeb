# Spec Delta

## Purpose

Cifras de la calculadora versionadas, con propuestas de personas y agentes, aprobación y firma humanas.

## ADDED Requirements

### Requirement: Cifras vigentes

Las cifras vigentes SHALL salir de superponer la última versión aprobada al archivo `parametros-solares.json` y SHALL validarse como el archivo. Sin versiones, SHALL ser las del archivo.

#### Scenario: Sin versiones

- **WHEN** nadie ha aprobado ningún cambio
- **THEN** la estimación usa las cifras y la firma del archivo

#### Scenario: Versión aprobada

- **WHEN** se aprueba un precio de la energía de 0,18 €/kWh
- **THEN** la estimación siguiente en ese proceso usa 0,18 €/kWh
- **AND** las demás réplicas lo usan en 30 segundos como máximo

#### Scenario: Base de datos caída

- **WHEN** MongoDB no responde
- **THEN** la estimación usa las últimas cifras leídas y no falla

### Requirement: Propuestas

El sistema SHALL guardar una propuesta «En revisión» con un dato nuevo, su fuente, una dirección `https`, la fecha de consulta y el motivo, sin cambiar las cifras vigentes. SHALL rechazar la propuesta si el conjunto con el dato nuevo no pasaría la validación del archivo.

#### Scenario: Valor fuera de rango

- **WHEN** se propone un precio de la energía de 2 €/kWh
- **THEN** la propuesta se rechaza con un mensaje que dice el rango admitido
- **AND** no se guarda nada

#### Scenario: Prórroga de una ayuda

- **WHEN** se propone que la deducción `irpf-autoconsumo-vivienda` termine el 31-12-2027
- **THEN** queda una propuesta pendiente con el efecto en el ejemplo de la página

### Requirement: Aprobación

Solo una persona con permiso SHALL aprobar o rechazar una propuesta. Aprobar SHALL crear la versión siguiente aplicando el dato a la última versión y SHALL dejar sin efecto las demás propuestas pendientes del mismo dato.

#### Scenario: Aprobar

- **WHEN** una editora aprueba una propuesta pendiente
- **THEN** existe una versión nueva con el dato propuesto y su fuente
- **AND** la propuesta queda aprobada, con quién y cuándo

#### Scenario: Agente

- **WHEN** un agente intenta aprobar o firmar
- **THEN** no tiene herramienta ni permiso para hacerlo

### Requirement: Firma

Una versión creada al aprobar SHALL quedar firmada por quien aprueba solo si la anterior estaba firmada. «Firmar todas las cifras» SHALL firmar la versión vigente y SHALL exigir la confirmación de haber contrastado cada cifra.

#### Scenario: Base sin firmar

- **WHEN** se aprueba una propuesta sobre cifras sin firmar
- **THEN** la versión nueva sigue sin firmar y la calculadora sigue sin publicarse en producción

#### Scenario: Firmar todo

- **WHEN** un administrador marca la confirmación y firma
- **THEN** la versión vigente consta como revisada por esa persona en esa fecha

### Requirement: Vigilancia

El sistema SHALL avisar de cifras sin firmar, de datos consultados hace más de 60 días (precio de la energía y de los excedentes) o de 365 (el resto), de ayudas que vencen en 60 días o menos o ya vencidas, y de propuestas pendientes.

#### Scenario: Ayuda a punto de vencer

- **WHEN** hoy es 12-12-2026 y una ayuda termina el 31-12-2026
- **THEN** el aviso dice que vence en 19 días

### Requirement: Pantalla del admin

`/admin/calculadora` SHALL mostrar la firma, los avisos, las propuestas pendientes con su efecto, las cifras vigentes, un formulario para proponer y el historial. Solo quien tiene el permiso de aprobar SHALL ver los botones de aprobar, rechazar y firmar.

#### Scenario: Sin permiso

- **WHEN** una autora abre `/admin/calculadora`
- **THEN** el acceso se deniega
