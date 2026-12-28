# Spec Delta

## Purpose

Que los enlaces internos ayuden a seguir leyendo sin amontonarse, repetirse ni quedar pegados a un anuncio, donde
provocarían clics por error.

## ADDED Requirements

### Requirement: Bloque de enlace

El sistema MUST considerar «bloque de enlace» un botón hacia un artículo del sitio, y un párrafo, un destacado o
una lista con enlaces a artículos en los que quedan 5 palabras o menos fuera de los enlaces (en una lista, en
cada elemento). Un enlace dentro de una frase más larga MUST NOT contar como bloque de enlace.

#### Scenario: «Lee también»
- **WHEN** un párrafo es solo «Lee también: » y un enlace a un artículo
- **THEN** cuenta como bloque de enlace

#### Scenario: Enlace en una frase
- **WHEN** un párrafo de 40 palabras enlaza a un artículo
- **THEN** no cuenta como bloque de enlace

### Requirement: Reparto de los bloques de enlace

Un artículo MUST tener como máximo 3 bloques de enlace, uno por sección de nivel 2, con al menos 4 bloques de
contenido entre dos seguidos y ninguno justo antes o después de un anuncio del cuerpo. Un bloque MUST NOT llevar a
un artículo que ya esté enlazado en el texto o en un bloque anterior.

#### Scenario: Dos en la misma sección
- **WHEN** una sección tiene dos bloques de enlace
- **THEN** el segundo incumple la regla

#### Scenario: Junto a un anuncio
- **WHEN** un bloque de enlace queda justo encima de una unidad activa del cuerpo
- **THEN** incumple la regla

#### Scenario: Publicidad apagada
- **WHEN** la publicidad está apagada o no hay unidades activas en el cuerpo
- **THEN** la regla del anuncio no se aplica

#### Scenario: Dirección antigua del mismo artículo
- **WHEN** un bloque enlaza a una dirección antigua que redirige a un artículo ya enlazado
- **THEN** cuenta como destino repetido

### Requirement: La automatización aplica el reparto

Antes de validar un artículo generado, la automatización MUST quitar los bloques de enlace que incumplan las
reglas y dejar un solo enlace en el texto a cada artículo, conservando el texto de los demás. El detalle de la
corrida MUST decir qué se quitó y por qué.

#### Scenario: Cuatro bloques generados
- **WHEN** la IA devuelve cuatro bloques de enlace bien separados
- **THEN** se guardan los tres primeros y la corrida menciona el cuarto

#### Scenario: Destino repetido en el texto
- **WHEN** dos párrafos enlazan al mismo artículo
- **THEN** el segundo conserva su texto sin enlace

### Requirement: Avisos en lo escrito a mano

En los artículos escritos o editados a mano, el panel SEO, el formulario y `content_health` MUST avisar con
`link-blocks` de los bloques de enlace que incumplan las reglas, y con `link-repeated`, de forma informativa, de los
destinos repetidos en el texto. MUST NOT cambiar el contenido ni impedir guardar.

#### Scenario: Aviso en el formulario
- **WHEN** alguien pone dos bloques «Lee también» seguidos
- **THEN** el formulario muestra un aviso `link-blocks` que apunta al editor de bloques

#### Scenario: Reparto correcto
- **WHEN** el artículo tiene dos bloques de enlace en secciones distintas y separados
- **THEN** no sale ningún aviso de reparto
