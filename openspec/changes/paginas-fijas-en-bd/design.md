## Decisiones

- **Misma colección que las políticas**: no hay entidad ni campo nuevos; `FixedPages` (dominio) dice qué slugs son fijos y cuál es la ruta pública de cada página.
- **Siembra al arrancar**: las políticas se siembran a mano porque llevan datos del titular. Estas dos ya están publicadas, así que deben existir en cuanto se despliega esta versión; si no, sus URL darían 404. Solo se inserta lo que falta y se tolera que dos instancias arranquen a la vez (índice único de `Slug`).
- **Sin valores de reserva en la vista**: si la página no existe se responde 404; el contenido tiene un único origen.
- **Equipo editorial**: el texto inicial sale de `EditorialAuthors`, que sigue firmando los artículos. Cambiar la página no cambia las firmas (la entidad de autores es de la fase 7).
- **JSON-LD igual que antes**: sin `dateModified`.
