# Spec Delta

## Purpose

Página pública de la calculadora solar, su punto de cálculo y las condiciones para publicarla.

## ADDED Requirements

### Requirement: Publicación condicionada

La calculadora SHALL estar disponible solo si su interruptor está encendido y una persona ha firmado las cifras. En producción la firma SHALL exigirse siempre, aunque la configuración diga lo contrario.

#### Scenario: Interruptor apagado

- **WHEN** el interruptor está apagado
- **THEN** la página y el punto de cálculo responden 404
- **AND** el menú y el sitemap no los mencionan
- **AND** el HTML de las demás páginas no cambia

#### Scenario: Encendida sin firma en producción

- **GIVEN** cifras sin firmar y la configuración que exime de la revisión
- **WHEN** se enciende el interruptor en producción
- **THEN** la página responde 404
- **AND** queda un aviso en el registro de arranque

#### Scenario: Vista previa en desarrollo

- **GIVEN** un entorno que no es producción y exime de la revisión
- **WHEN** se abre la página con cifras sin firmar
- **THEN** se muestra con `noindex` y una banda que dice que las cifras no están revisadas

#### Scenario: Disponible

- **WHEN** el interruptor está encendido y las cifras están firmadas
- **THEN** la página responde 200 y aparece en el menú y en el sitemap
- **AND** muestra quién revisó las cifras y cuándo

### Requirement: Recorrido por pasos

La página SHALL guiar al visitante por inmueble, consumo, tejado y batería hasta el resultado. SHALL permitir volver a un paso ya visto y conservar las respuestas.

#### Scenario: Cambiar una respuesta

- **WHEN** el visitante vuelve desde el resultado al consumo, cambia la factura y regresa
- **THEN** las demás respuestas se conservan
- **AND** el resultado corresponde a la factura nueva

#### Scenario: Paso sin ver

- **WHEN** el visitante todavía no ha llegado a la batería
- **THEN** no puede saltar a ese paso ni al resultado

#### Scenario: Cubierta plana

- **WHEN** el visitante elige cubierta plana
- **THEN** no se le pide la orientación

### Requirement: Punto de cálculo

El sistema SHALL calcular la estimación a partir de las respuestas en JSON, sin sesión ni cookies, y devolver los importes y textos en `es-ES`. No SHALL aceptar cifras de resultado enviadas por el navegador.

#### Scenario: Respuestas válidas

- **WHEN** se envían respuestas válidas
- **THEN** responde 200 con las mismas cifras que el caso de uso
- **AND** la respuesta no se guarda en ninguna caché

#### Scenario: Respuesta fuera de rango

- **WHEN** la factura es de 5 €
- **THEN** responde 400 con `ProblemDetails` que señala el campo de la factura

#### Scenario: Opción desconocida

- **WHEN** la orientación es `norte`
- **THEN** responde 400 que señala el campo de la orientación

#### Scenario: Petición abusiva

- **WHEN** una misma IP supera el límite por minuto
- **THEN** responde 429 con un mensaje que pide esperar

#### Scenario: Cuerpo demasiado grande

- **WHEN** el cuerpo supera 4 KB
- **THEN** responde 413 sin calcular nada

### Requirement: Resultado en rango

La página SHALL presentar el ahorro y la amortización como rango entre los escenarios prudente y favorable, con las cifras que devuelve el motor y sin volver a redondearlas. Junto al resultado SHALL indicar que es una estimación y no un presupuesto ni asesoramiento financiero.

#### Scenario: Los tres escenarios se recuperan

- **WHEN** las amortizaciones son 13,5, 8,5 y 6,5 años
- **THEN** la página muestra de 6,5 a 13,5 años y el caso central de 8,5

#### Scenario: El caso prudente no se recupera

- **WHEN** el escenario prudente no recupera la inversión
- **THEN** la página lo dice con palabras y no muestra un número de años para ese caso

#### Scenario: Comparar baterías

- **WHEN** el visitante pide comparar
- **THEN** se muestran las dos propuestas completas
- **AND** si la batería no compensa, la página lo dice

#### Scenario: Ayuda aplicable

- **WHEN** el visitante marca que cumple los requisitos y hay una ayuda vigente
- **THEN** la ayuda aparece aparte, con su vigencia
- **AND** el rango principal no cambia

### Requirement: Supuestos a la vista

La página SHALL mostrar los supuestos usados con valor, unidad, fuente y fecha, y la atribución a PVGIS junto al resultado.

#### Scenario: Dato del visitante

- **WHEN** el visitante indica su propio precio de la energía
- **THEN** ese supuesto aparece como dato aportado por él y sin fuente

### Requirement: Ubicación opcional y privada

El botón «Usar mi ubicación» SHALL pedir permiso solo al pulsarlo y elegir la provincia en el navegador. Las coordenadas no SHALL enviarse, guardarse ni registrarse.

#### Scenario: Permiso concedido

- **WHEN** el visitante está en Arrecife y concede el permiso
- **THEN** se elige Las Palmas y se le pide confirmarlo
- **AND** ninguna petición contiene coordenadas

#### Scenario: Permiso denegado o sin respuesta

- **WHEN** el visitante deniega el permiso o pasan 10 segundos
- **THEN** la página lo explica en una frase y la lista de provincias sigue disponible

#### Scenario: Fuera de España

- **WHEN** el visitante está en París
- **THEN** no se elige ninguna provincia y la página pide elegirla en la lista

### Requirement: Accesibilidad

La página SHALL poder usarse solo con teclado y con lector de pantalla. Cada gráfico SHALL tener una tabla equivalente.

#### Scenario: Teclado

- **WHEN** el visitante recorre los cinco pasos sin ratón
- **THEN** llega al resultado con el foco siempre visible
- **AND** al cambiar de paso el foco está en el título del paso nuevo

#### Scenario: Pantalla de 390 px

- **WHEN** la página se abre a 390 px de ancho
- **THEN** no hay desplazamiento horizontal y las acciones no tapan el contenido

### Requirement: Degradación

La página SHALL conservar las respuestas si el cálculo falla y SHALL ofrecer contenido útil sin JavaScript.

#### Scenario: El servidor no responde

- **WHEN** el punto de cálculo falla o tarda más de 10 segundos
- **THEN** la página lo indica, conserva las respuestas y permite reintentar

#### Scenario: Respuestas cruzadas

- **WHEN** el visitante cambia un dato antes de recibir la respuesta anterior
- **THEN** solo se muestra el resultado del último cambio

#### Scenario: Sin JavaScript

- **WHEN** el navegador no ejecuta JavaScript
- **THEN** se ven el método, los supuestos y un ejemplo calculado

### Requirement: Privacidad de las respuestas

Las respuestas no SHALL guardarse, aparecer en la URL, escribirse en los registros ni enviarse a la analítica.

#### Scenario: Recorrido completo

- **WHEN** el visitante completa la calculadora
- **THEN** la URL no cambia y los registros del servidor no contienen sus respuestas

### Requirement: Página ligera e indexable

La página SHALL tener canonical propia, migas de pan y datos estructurados válidos, y cargar menos de 20 KB de JavaScript propio comprimido. Las demás páginas no SHALL cargar ese script.

#### Scenario: Datos para buscadores

- **WHEN** la calculadora está disponible
- **THEN** su canonical es `https://unautonomo.com/calculadora-solar`
- **AND** el sitemap de páginas la incluye con la fecha de revisión de las cifras
