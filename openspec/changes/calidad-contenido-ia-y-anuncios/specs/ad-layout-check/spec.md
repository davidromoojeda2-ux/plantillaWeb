# Spec Delta

## Purpose

Que un cambio de diseño se pueda comparar antes y después en espacios publicitarios, estabilidad y velocidad,
sin clics y sin generar impresiones artificiales en AdSense.

## ADDED Requirements

### Requirement: Medición de una página

La herramienta MUST medir una dirección en móvil (390 × 844) y escritorio (1366 × 768), varias veces y de una en
una, bajando la página poco a poco, y guardar la mediana de los espacios visibles, los llenos, el CLS y el LCP en
un archivo JSON. MUST NOT hacer clic en ningún elemento.

#### Scenario: Medición completa
- **WHEN** se mide un artículo de un entorno de pruebas
- **THEN** el archivo tiene los resultados de móvil y escritorio con las tres pasadas de cada uno

### Requirement: Sin impresiones artificiales

La herramienta MUST pedir anuncios solo si la página tiene unidades y todas llevan `data-adtest="on"`. En
cualquier otro caso MUST cortar las peticiones de anuncios, medir lo demás y decirlo en el resultado. MUST NOT
ofrecer una opción para saltarse esta comprobación.

#### Scenario: Página de producción
- **WHEN** se mide una página cuyas unidades no están en modo de prueba
- **THEN** no sale ninguna petición a los servidores de anuncios y los espacios llenos figuran como no medidos

### Requirement: Comparación

La herramienta MUST comparar dos mediciones y terminar con error si bajan los espacios o los llenos, si el CLS sube
más de 0,01 o pasa de 0,1 sin pasarlo antes, o si el LCP empeora más de un 10 % y de 200 ms. MUST rechazar la
comparación si una medición pidió anuncios y la otra no.

#### Scenario: Se pierde un espacio
- **WHEN** antes había tres espacios en móvil y después dos
- **THEN** la comparación lo señala y termina con código 1

#### Scenario: Variación normal
- **WHEN** el LCP pasa de 1.500 a 1.600 ms y lo demás no cambia
- **THEN** la comparación termina con código 0

#### Scenario: Mediciones distintas
- **WHEN** solo una de las dos mediciones pidió anuncios
- **THEN** la herramienta no compara y explica por qué
