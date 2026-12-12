# Spec Delta

## ADDED Requirements

### Requirement: Explicación del retroceso

Si en algún escenario un cambio de equipo deshace la recuperación, el resultado SHALL explicarlo en una frase: en qué año se recuperaba, qué cambio lo deshace y cuándo se recupera del todo.

#### Scenario: Cambio de inversor

- **GIVEN** un caso prudente que se recupera a los 11 años y retrocede con el cambio de inversor del año 13
- **WHEN** se muestra el resultado
- **THEN** una frase dice que en el caso prudente se recuperaba a los 11 años y que el cambio de inversor del año 13 lo retrasa

### Requirement: Qué pesa más, a la vista

Cada propuesta SHALL decir en una frase qué dato mueve más el resultado y cómo cambia la amortización si empeora un 20 %. SHALL ofrecer una tabla plegada con los cuatro datos, su valor, y la amortización y el beneficio a 25 años en cada extremo.

#### Scenario: Frase principal

- **WHEN** el dato que más pesa es el precio de la luz, a 0,20 €/kWh
- **THEN** la frase nombra el precio de la luz y el valor de 0,16 €/kWh

### Requirement: Batería en «Afinar el cálculo»

«Afinar el cálculo» SHALL ofrecer el precio y la capacidad útil de la batería solo si el visitante ha elegido batería o comparar. Con «Sin batería», los campos SHALL ocultarse y no enviarse.

#### Scenario: Sin batería

- **WHEN** el visitante elige «Sin batería»
- **THEN** los campos de la batería no se ven y la petición no los incluye

#### Scenario: Precio límite

- **WHEN** el resultado incluye una propuesta con batería
- **THEN** dice a partir de qué precio compensaría y cuánto cuesta la batería usada en el cálculo

### Requirement: Valoración del presupuesto

Con un presupuesto, el resultado SHALL decir su precio por kWp sin la batería, la referencia para esa instalación y si queda por debajo, dentro o por encima, con una recomendación.

#### Scenario: Presupuesto caro

- **WHEN** el presupuesto supera la referencia más alta
- **THEN** el resultado dice que está por encima y sugiere pedir el detalle y otro presupuesto

### Requirement: Ayudas solo cuando sirven

La casilla «Cumplo los requisitos de las ayudas» SHALL verse solo para los tipos de inmueble con alguna ayuda vigente ese día. Si el visitante la marca y no aplica ninguna ayuda, el resultado SHALL decirlo.

#### Scenario: Negocio

- **WHEN** ninguna ayuda vigente es para negocios y el visitante elige «Negocio»
- **THEN** la casilla no se ve y la petición no la incluye

#### Scenario: Ayuda caducada con la página en caché

- **WHEN** la petición marca la casilla y ninguna ayuda está vigente
- **THEN** el resultado dice que hoy no hay ayuda que calcular para su tipo de inmueble

### Requirement: Aviso del piso

Para un piso, el resultado SHALL decir que se calcula la parte del visitante como si fuera solo suya y que el precio y el reparto reales dependen del proyecto de la comunidad.

#### Scenario: Piso

- **WHEN** el visitante elige «Piso»
- **THEN** el aviso habla de aproximación y del acuerdo de la comunidad
