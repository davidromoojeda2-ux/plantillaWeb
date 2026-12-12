# Menú de categorías

El menú «Categorías» agrupa las categorías principales por lo que el lector quiere hacer. Cada una lleva un grupo y una
frase que explica qué hay dentro.

## Dónde se edita

En `/admin/categorias`, o en la ventana de categorías del editor de artículos:

- **Grupo del menú**: «Instalar y cuidar mis placas», «Pagar menos» o «Según dónde vivo». Sin grupo, la categoría sale al
  final, en «Más temas». Si ninguna tiene grupo, salen todas juntas y sin títulos.
- **Texto del menú**: una frase de hasta 70 caracteres. No es la «Descripción», que se publica en los buscadores.
- **Orden**: de menor a mayor dentro de cada grupo. También ordena las categorías en el resto del sitio.

Las subcategorías no tienen grupo ni texto: salen como enlaces bajo su categoría principal. Los grupos y sus títulos están
en `Application/Categories/CategoryMenu.cs`; añadir uno requiere programarlo.

## Al desplegar esta versión

No hay migración. Hasta rellenar los campos, el menú funciona sin grupos ni frases. Después del despliegue, edita cada
categoría en `/admin/categorias`:

| Categoría | Grupo del menú | Texto del menú |
|---|---|---|
| Placas solares | Instalar y cuidar mis placas | Qué placas e inversor elegir y cuánto producen |
| Baterías solares | Instalar y cuidar mis placas | Cuál elegir, cuánto cuesta y qué pasa en un apagón |
| Instalación y mantenimiento | Instalar y cuidar mis placas | Presupuestos, seguros, averías y limpieza |
| Ahorro y rentabilidad | Pagar menos | Cuánto baja tu factura y cuándo recuperas el dinero |
| Ayudas y subvenciones | Pagar menos | Subvenciones, rebajas de impuestos y trámites |
| Comunidades de vecinos | Según dónde vivo | Cómo aprobarlo en la junta y repartir los costes |
| Guías por comunidad autónoma | Según dónde vivo | Precios, ayudas y producción en tu zona |

Si se vuelve a la versión anterior, los campos se conservan mientras no se guarde la categoría: esa versión no los conoce
y al guardar los borra.
