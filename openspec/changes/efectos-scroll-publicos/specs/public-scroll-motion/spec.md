# Spec Delta

## Purpose

Que el sitio público tenga movimiento al hacer scroll sin que el contenido dependa de un script para verse,
sin molestar la lectura y sin tocar los anuncios.

## ADDED Requirements

### Requirement: Movimiento sin script y sin ocultar contenido

Los efectos de scroll del sitio público MUST hacerse solo con CSS ligado al scroll. Ningún bloque MUST quedar
oculto si falta un script, si el navegador no soporta las animaciones ligadas al scroll o si la página se
imprime. El HTML público MUST NOT cambiar por estos efectos.

#### Scenario: Navegador sin animaciones ligadas al scroll

- **WHEN** un navegador sin soporte de `animation-timeline` abre la portada
- **THEN** todas las tarjetas, cabeceras y temas se ven desde el principio, sin animación

#### Scenario: Bloque en la mitad superior de la pantalla al cargar

- **WHEN** una tarjeta está en la mitad superior de la pantalla al cargar la página
- **THEN** se ve entera, con opacidad completa y en su sitio, sin necesidad de hacer scroll

#### Scenario: Instantáneas

- **WHEN** se ejecutan las pruebas de instantáneas HTML
- **THEN** ninguna cambia

### Requirement: Movimiento reducido

Con `prefers-reduced-motion: reduce`, el sitio público MUST NOT aplicar ninguno de estos efectos.

#### Scenario: Movimiento reducido activado

- **WHEN** quien visita tiene activado el movimiento reducido y baja por la portada
- **THEN** ningún bloque cambia de opacidad, posición ni tamaño al hacer scroll

### Requirement: Bloques que se animan

Con soporte y sin movimiento reducido, el sitio público MUST animar al entrar en pantalla:
- las cabeceras de sección (aparecen subiendo y su raya se dibuja);
- las tarjetas de «Lo último», los listados, «Sigue leyendo» y «Más leídos», en cascada por columna, con su
  imagen pasando de un ligero zoom a su tamaño;
- las guías esenciales, con su número entrando desde la izquierda;
- los temas de «Explora por temas», en cascada;
- el panel de la calculadora;
- en el artículo, solo las imágenes, las tablas y la ficha del autor.

En el hero de la portada, al bajar, el fondo MUST desplazarse más despacio que la página y el texto MUST
desvanecerse.

#### Scenario: Fila de tarjetas en escritorio

- **WHEN** una fila de tres tarjetas entra en pantalla en una ventana de 1280 px de ancho
- **THEN** la segunda empieza a aparecer después que la primera y la tercera después que la segunda

#### Scenario: Párrafos del artículo

- **WHEN** se baja por el cuerpo de un artículo
- **THEN** los párrafos, títulos y listas no se animan

### Requirement: Lo que no se mueve

Los huecos de anuncio y cualquier elemento que contenga uno MUST NOT llevar animación, ni cambio de opacidad, ni
transformación por scroll. Tampoco MUST animarse la barra de navegación ni el índice del artículo.

#### Scenario: Anuncio entre las tarjetas de un listado

- **WHEN** se baja por un listado con más de seis publicaciones, con un hueco de anuncio entre los dos bloques
- **THEN** las tarjetas se animan y el hueco de anuncio no tiene ninguna animación, ni la tiene ningún
  antecesor suyo

#### Scenario: Anuncio dentro del cuerpo del artículo

- **WHEN** el cuerpo de un artículo tiene un hueco de anuncio entre sus bloques
- **THEN** el hueco no tiene ninguna animación, ni la tiene ningún antecesor suyo
