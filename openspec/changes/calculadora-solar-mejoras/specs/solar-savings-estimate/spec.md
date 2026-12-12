# Spec Delta

## ADDED Requirements

### Requirement: Retroceso de la amortización

El flujo de caja SHALL guardar, además de la amortización definitiva, la primera vez que el saldo deja de ser negativo y el año en que un gasto lo vuelve a dejar en negativo después.

#### Scenario: Un cambio de equipo deshace la recuperación

- **GIVEN** una inversión de 4.000,00 €, un ahorro de 500,00 € al año, sin otros gastos, y un cambio de 3.000,00 € el año 10
- **WHEN** se calcula el flujo
- **THEN** la primera recuperación es a los 8 años
- **AND** el retroceso es en el año 10
- **AND** la amortización definitiva es a los 14 años

#### Scenario: Sin retroceso

- **WHEN** el saldo deja de ser negativo y no vuelve a serlo
- **THEN** la primera recuperación coincide con la amortización y no hay año de retroceso

### Requirement: Qué pesa más en el resultado

El sistema SHALL calcular, para la instalación propuesta y en el caso central, el resultado al empeorar y al mejorar un 20 % cada uno de estos datos por separado: precio de la energía, producción, coste de la instalación y pago por excedentes. SHALL ordenarlos de mayor a menor diferencia de beneficio a 25 años. No SHALL incluir el coste si el visitante indica un presupuesto.

#### Scenario: Orden por efecto

- **WHEN** se calcula cualquier estimación válida
- **THEN** cada dato tiene un caso peor y uno mejor con el mismo número de placas que la propuesta
- **AND** el beneficio del caso peor no supera al del central ni el central al del mejor
- **AND** la lista va de mayor a menor diferencia entre el mejor y el peor

#### Scenario: Con presupuesto

- **WHEN** el visitante indica un presupuesto
- **THEN** la lista no incluye el coste de la instalación

### Requirement: Batería del visitante

El sistema SHALL aceptar el precio de la batería instalada, entre 500 y 20.000 € con IVA, y su capacidad útil, entre 1 y 30 kWh. La capacidad SHALL exigir el precio. El cambio de batería SHALL costar la misma proporción del precio que en los supuestos.

#### Scenario: Capacidad sin precio

- **WHEN** el visitante indica la capacidad y no el precio
- **THEN** el sistema devuelve un error de validación en el precio de la batería

#### Scenario: Batería más barata

- **GIVEN** una propuesta con batería
- **WHEN** el visitante indica un precio menor que el de los supuestos
- **THEN** la inversión baja en la diferencia
- **AND** el cambio de batería baja en la misma proporción

#### Scenario: Supuestos del visitante

- **WHEN** el visitante indica el precio y la capacidad de la batería
- **THEN** los dos supuestos aparecen como datos aportados por él

### Requirement: Precio a partir del cual compensa la batería

Para cada propuesta con batería, el sistema SHALL calcular el precio de la batería con el que su beneficio a 25 años iguala al de la propuesta sin batería, redondeado a decenas de euros hacia abajo.

#### Scenario: Precio límite

- **WHEN** la batería cuesta exactamente su precio límite
- **THEN** los beneficios con y sin batería coinciden, con un margen de 10 €

#### Scenario: No compensa a ningún precio

- **WHEN** con la batería gratis el beneficio sigue siendo menor que sin ella
- **THEN** el precio límite es cero

### Requirement: Presupuesto con batería

Cuando el presupuesto incluye la batería, la propuesta sin batería SHALL usar el presupuesto menos el precio de la batería. Si quedan menos de 500 € (el presupuesto mínimo), el sistema no SHALL comparar ni dar precio límite.

#### Scenario: Comparación justa

- **GIVEN** un presupuesto de 9.000 € con batería y una batería de 4.000 €
- **WHEN** se decide si la batería compensa
- **THEN** la propuesta sin batería cuenta con una inversión de 5.000 €

#### Scenario: El presupuesto no cubre la batería

- **GIVEN** un presupuesto de 3.500 € con batería y una batería de 4.000 €
- **WHEN** se calcula la estimación
- **THEN** no hay aviso de que la batería no compensa ni precio límite

### Requirement: Aviso de ayuda no aplicable

Si el visitante dice cumplir los requisitos de las ayudas y ninguna está vigente para su tipo de inmueble en la fecha del cálculo, la propuesta SHALL llevar un aviso.

#### Scenario: Ayuda caducada

- **WHEN** el visitante marca las ayudas y la única ayuda venció el día anterior
- **THEN** la propuesta no tiene ayuda y lleva el aviso

### Requirement: Referencia del presupuesto

Con un presupuesto, el sistema SHALL devolver la referencia de precio de esa misma instalación: la parte de las placas multiplicada por los factores de coste favorable y prudente, más la batería si la hay.

#### Scenario: Rango de referencia

- **GIVEN** una parte fija de 1.000 €, 1.000 €/kWp, 1,8 kWp y factores de coste de 0,90 y 1,15
- **WHEN** el visitante indica un presupuesto sin batería
- **THEN** la referencia va de 2.520 € a 3.220 €
