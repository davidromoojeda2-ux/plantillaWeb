# Spec Delta

## Purpose

Estimación del ahorro, la inversión y la amortización de una instalación solar a partir de las respuestas del visitante.

## ADDED Requirements

### Requirement: Consumo anual

El sistema SHALL obtener el consumo anual de los kWh indicados o, si solo hay factura mensual, restando el coste fijo anual y dividiendo entre el precio de la energía. SHALL exigir exactamente uno de los dos datos.

#### Scenario: Desde la factura

- **GIVEN** un coste fijo de 240,00 € al año y un precio de 0,20 €/kWh
- **WHEN** la factura es de 80,00 € al mes
- **THEN** el consumo anual es de 3.600 kWh

#### Scenario: Factura que no cubre la parte fija

- **GIVEN** un coste fijo de 240,00 € al año
- **WHEN** la factura es de 20,00 € al mes
- **THEN** el sistema devuelve un error de validación en la factura
- **AND** no devuelve ninguna estimación

#### Scenario: Factura y kWh a la vez

- **WHEN** las respuestas incluyen la factura y los kWh
- **THEN** el sistema devuelve un error de validación

### Requirement: Validación de respuestas

El sistema SHALL rechazar las respuestas desconocidas o fuera de rango con un error que indique el campo, y no SHALL ajustarlas en silencio.

#### Scenario: Localidad inexistente

- **WHEN** la localidad no está entre las 52 disponibles
- **THEN** el sistema devuelve un error de validación en la localidad

#### Scenario: Presupuesto sin número de placas

- **WHEN** el visitante indica un presupuesto propio y no el número de placas
- **THEN** el sistema devuelve un error de validación en el número de placas

#### Scenario: Presupuesto al comparar baterías

- **WHEN** el visitante pide comparar con y sin batería e indica un presupuesto propio
- **THEN** el sistema devuelve un error de validación en el presupuesto

### Requirement: Balance de energía

El sistema SHALL repartir la producción entre autoconsumo, excedentes y pérdidas de la batería de forma que la energía cuadre en cada mes.

#### Scenario: Sin batería

- **WHEN** en una hora se producen 2 kWh y se consumen 3 kWh
- **THEN** 2 kWh son autoconsumo y 1 kWh viene de la red

#### Scenario: Con batería

- **GIVEN** una batería vacía de 5 kWh, sin límite de potencia que actúe y con un rendimiento del 90 %
- **WHEN** primero sobran 2 kWh y después faltan 3 kWh
- **THEN** la batería aporta 1,8 kWh y la red 1,2 kWh

#### Scenario: La batería no crea energía

- **WHEN** se calcula cualquier mes con batería
- **THEN** la carga al final de cada día tipo es igual a la del principio
- **AND** la batería nunca aporta más energía de la que recibió

### Requirement: Compensación mensual de excedentes

El sistema SHALL limitar cada mes el valor de los excedentes al valor de la energía tomada de la red ese mes. No SHALL trasladar el sobrante a otro mes ni reducir la parte fija de la factura.

#### Scenario: Por debajo del límite

- **GIVEN** un precio de 0,20 €/kWh y un pago por excedentes de 0,06 €/kWh
- **WHEN** en un mes hay 100 kWh de autoconsumo, 100 kWh de excedentes y 50 kWh de la red
- **THEN** el ahorro del mes es de 26,00 €

#### Scenario: Por encima del límite

- **GIVEN** los mismos precios
- **WHEN** en un mes hay 100 kWh de autoconsumo, 300 kWh de excedentes y 50 kWh de la red
- **THEN** la compensación es de 10,00 € y el ahorro del mes de 30,00 €

### Requirement: Tamaño propuesto

El sistema SHALL proponer el número de placas con mayor beneficio neto a 25 años que respete la superficie útil, los 15 kW, el máximo del tipo de inmueble y una producción anual no superior al consumo. En caso de empate SHALL proponer el menor.

#### Scenario: Tejado pequeño

- **WHEN** en la superficie útil solo caben 4 placas
- **THEN** la propuesta no supera las 4 placas
- **AND** incluye un aviso de superficie limitada

#### Scenario: Consumo muy bajo

- **WHEN** dos placas ya producen más de lo que se consume al año
- **THEN** se proponen dos placas con un aviso de consumo bajo

#### Scenario: Placas fijadas por el visitante

- **WHEN** el visitante indica 8 placas que caben en el tejado
- **THEN** la estimación se calcula con 8 placas

### Requirement: Amortización

El sistema SHALL dar como amortización el momento a partir del cual el saldo acumulado no vuelve a ser negativo en 25 años. El flujo SHALL incluir degradación, mantenimiento y sustitución de inversor y batería.

#### Scenario: Caso simple

- **GIVEN** una inversión de 4.000,00 €, un ahorro de 500,00 € al año y ningún otro gasto ni degradación
- **WHEN** se calcula la amortización
- **THEN** es de 8 años

#### Scenario: No se recupera

- **WHEN** el saldo acumulado sigue siendo negativo a los 25 años
- **THEN** el resultado indica que no se recupera la inversión
- **AND** no da un número de años

#### Scenario: Cambio de batería

- **WHEN** el saldo ya era positivo y el cambio de batería lo deja negativo
- **THEN** la amortización es la recuperación posterior a ese cambio

### Requirement: Tres escenarios

El sistema SHALL devolver los escenarios prudente, central y favorable para la misma instalación. El ahorro prudente no SHALL superar al central ni el central al favorable.

#### Scenario: Orden de los escenarios

- **WHEN** se calcula cualquier estimación válida
- **THEN** los tres escenarios tienen el mismo número de placas
- **AND** el ahorro anual crece, o se mantiene, de prudente a favorable

### Requirement: Comparación con y sin batería

El sistema SHALL devolver dos propuestas completas cuando el visitante pida comparar, cada una con su propio tamaño.

#### Scenario: Comparar

- **WHEN** el visitante elige comparar
- **THEN** el resultado contiene una propuesta sin batería y otra con batería

#### Scenario: Batería que no compensa

- **WHEN** la propuesta con batería tiene menor beneficio neto a 25 años que la propuesta sin batería
- **THEN** la propuesta con batería incluye un aviso de que no compensa

### Requirement: Ayudas separadas

El sistema SHALL mantener las ayudas fuera de los tres escenarios. SHALL devolver su importe y la amortización alternativa solo si el visitante declara que cumple los requisitos y la ayuda está vigente para su tipo de inmueble.

#### Scenario: Ayuda vigente

- **WHEN** la ayuda está vigente y el visitante declara cumplir los requisitos
- **THEN** la inversión de los escenarios no cambia
- **AND** el resultado incluye aparte el importe de la ayuda

#### Scenario: Ayuda caducada

- **GIVEN** una ayuda vigente hasta el 31 de diciembre de 2026
- **WHEN** se calcula el 1 de enero de 2027 en hora peninsular
- **THEN** el resultado no incluye la ayuda

### Requirement: Resultado explicable

El sistema SHALL devolver con cada estimación los supuestos usados, con su fuente, y las versiones de los datos solares y de los parámetros. SHALL indicar si una persona ha revisado los parámetros.

#### Scenario: Parámetros sin revisar

- **WHEN** nadie ha firmado los parámetros
- **THEN** el resultado lo indica

#### Scenario: Dato del visitante

- **WHEN** el visitante indica su propio precio de la energía
- **THEN** el supuesto aparece como dato aportado por el visitante

### Requirement: Redondeo único

El sistema SHALL redondear el ahorro anual a decenas de euros y la amortización a medios años, una sola vez y después de todos los cálculos.

#### Scenario: Cifras presentadas

- **WHEN** el ahorro calculado es de 481,55 € y la amortización de 7,29 años
- **THEN** el resultado muestra 480 € y 7,5 años

### Requirement: Precisión temporal

La simplificación en días tipo SHALL desviar el ahorro anual un 5 % como máximo respecto a la simulación hora a hora de los mismos años.

#### Scenario: Comparación con la serie completa

- **WHEN** se comparan Madrid y Bilbao, con y sin batería, entre 1,8 y 4,5 kWp
- **THEN** ninguna desviación del ahorro supera el 5 %

### Requirement: Privacidad de las respuestas

El sistema no SHALL guardar las respuestas ni escribirlas en los registros.

#### Scenario: Estimación registrada

- **WHEN** se ejecuta una estimación, con éxito o con error
- **THEN** los registros no contienen la factura, el consumo ni la localidad
