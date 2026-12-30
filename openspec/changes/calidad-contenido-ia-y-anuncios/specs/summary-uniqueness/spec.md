# Spec Delta

## Purpose

Que los resúmenes de los artículos publicados se distingan entre sí en los resultados de búsqueda, en lugar de
repetir la misma fórmula.

## ADDED Requirements

### Requirement: Aviso de resumen repetido

El panel SEO, el formulario de artículo y `content_health` MUST mostrar un aviso `summary-repeated` cuando el
resumen sea igual al de otro publicado, comparta un tramo de 6 palabras con al menos otros 4, o empiece con las
mismas 3 palabras que otros y el total pase de `max(4, publicados / 25)`. La comparación MUST ignorar tildes,
mayúsculas y signos. MUST salir un solo aviso por artículo y MUST NOT impedir guardar ni publicar.

#### Scenario: Mismo arranque en cinco artículos
- **WHEN** cinco artículos publicados empiezan su resumen con «Descubre cómo ahorrar»
- **THEN** los cinco tienen el aviso, que cita «descubre como ahorrar» y dice en cuántos sale

#### Scenario: Cuatro arranques iguales
- **WHEN** solo cuatro de 20 publicados empiezan igual
- **THEN** no sale el aviso

#### Scenario: Frase común en mitad del resumen
- **WHEN** cinco resúmenes contienen «todo lo que necesitas saber antes» con arranques distintos
- **THEN** los cinco tienen el aviso con esa frase

#### Scenario: Resumen idéntico
- **WHEN** dos artículos publicados tienen el mismo resumen
- **THEN** los dos tienen el aviso

#### Scenario: Artículo publicado que se está editando
- **WHEN** se revisa en el formulario un artículo ya publicado sin cambiar su resumen
- **THEN** no se compara consigo mismo
