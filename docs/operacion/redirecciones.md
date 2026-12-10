# Redirecciones 301

Evitan que una dirección antigua acabe en un 404 y conservan su posición en Google. Se gestionan en
`/admin/redirecciones` (roles Administrador y Editor).

## Altas automáticas

Al cambiar el slug de un artículo publicado, de una categoría o de una página, la dirección antigua redirige a la
nueva sin hacer nada más. Un borrador que nunca se publicó no crea ninguna.

Si el slug cambia varias veces, todas las direcciones antiguas van directas a la última: no hay cadenas. Volver a un
slug anterior borra su redirección.

## Altas a mano

Escribe la dirección antigua y la nueva, las dos dentro del sitio y empezando por `/`. No se admiten destinos en
otros dominios, bucles, ni direcciones del panel, de `/mcp`, de los sitemaps, de `robots.txt` o de `ads.txt`.

## Cómo se aplican

- Solo cuando la dirección pedida no existe: **el contenido que existe siempre manda** sobre una redirección.
- Da igual si lleva mayúsculas o barra final. Los parámetros (`?utm_source=…`) se conservan.
- La respuesta es un 301 que el navegador guarda un día. Si borras una redirección, quien la visitó puede
  seguir viéndola ese tiempo.
- La pantalla muestra los usos y la fecha del último. Antes de borrar una, mira que lleve meses sin usarse.
