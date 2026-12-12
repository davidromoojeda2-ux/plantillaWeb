# Tasks

## 1. Datos y casos de uso

- [x] 1.1 `MenuGroup` y `MenuText` en `Category`, DTO, `CategoryMapper` y `MongoClassMaps`, con prueba de lectura de un documento sin los campos.
- [x] 1.2 `SaveCategoryCommand`: límite de 70 caracteres, grupo válido y campos vacíos en las subcategorías, con pruebas.
- [x] 1.3 `MenuService` entrega grupo, texto y subcategorías; agrupación con «Más temas» y sin títulos, con pruebas.

## 2. Admin

- [x] 2.1 Los dos campos en `CategoryTree.razor`, solo para categorías principales.
- [x] 2.2 Los dos campos en `_CategoryManagerModal.cshtml` y en `CategoriasController`, con prueba de que guardar desde la ventana los conserva.

## 3. Cabecera pública

- [ ] 3.1 Vista del menú: grupos, icono, nombre, texto, subcategorías y franja de la calculadora.
- [ ] 3.2 Estilos de escritorio y móvil en `navbar.css`; se borran los del panel amarillo. `pnpm run build:css`.
- [ ] 3.3 `site.js`: estado único, esperas del ratón, `Esc`, clic fuera y fondo; apertura por CSS solo sin JavaScript.
- [ ] 3.4 Datos de prueba con categorías con grupo y sin él. Instantáneas revisadas: solo cambia la cabecera.

## 4. Verificación y entrega

- [ ] 4.1 Compilación en Release y `dotnet test paginaWeb.slnx -c Release` en verde.
- [ ] 4.2 Comprobación en navegador: escritorio, 900 px y móvil; teclado, sin JavaScript y con movimiento reducido; contraste AA.
- [ ] 4.3 Contenido inicial cargado en la base de desarrollo y pasos para producción en `docs/operacion/`.
