# Design

- `Domain/Entities/Redirect.cs`: normaliza y valida. Origen y destino son rutas del propio sitio; admitir otros dominios abriría la puerta a redirecciones hacia sitios ajenos. No se pueden redirigir `/`, `/admin`, `/mcp`, `/health` ni los archivos de SEO.
- **El contenido manda**: el middleware consulta las redirecciones solo cuando la respuesta iba a ser 404 en `GET` o `HEAD`. Una redirección nunca tapa una página que existe y las páginas normales no pagan ninguna consulta.
- `RedirectRegistrar` (aplicación) da de alta las automáticas: aplana las que apuntaban a la dirección antigua y borra la que salía de la nueva, de modo que volver al slug original no crea un bucle.
- En un artículo se crea solo si `PublishedAt` tiene valor: una dirección que nunca fue pública no necesita redirección.
- Respuesta 301 con `Cache-Control: public, max-age=86400`: los navegadores guardan un 301 sin límite si no se indica, y un error no tendría arreglo. La cadena de consulta se conserva.
- El uso se cuenta con un incremento atómico; no se guarda ningún dato del visitante.
