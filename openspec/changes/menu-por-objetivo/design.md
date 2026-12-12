# Design

## Context

- El menú sale de `MenuService`, con caché de 5 minutos que se vacía al guardar una categoría. `OutputCacheInvalidator` vacía entonces la caché de las páginas públicas.
- Los iconos ya se deducen del nombre en `CategoryTheme`.
- Hay dos formularios de categoría: la pantalla `CategoryTree.razor` y la ventana `_CategoryManagerModal.cshtml` del editor de artículos. Los dos guardan con `SaveCategoryCommand`.
- Hoy el panel se abre con CSS (`:hover` y `:focus-within`) y con `site.js` (`is-open`). Al no coordinarse, `Esc` quita la clase, pero el foco mantiene el panel abierto.

## Goals / Non-Goals

**Goals**: que un lector nuevo encuentre su categoría sin conocer los términos del sector; un menú que se pueda usar con teclado, ratón, pantalla táctil y sin JavaScript.

**Non-Goals**: los que enumera la propuesta en «Fuera de alcance».

## Decisions

### D1. Grupos fijos en el código
`Category.MenuGroup` es un enumerado opcional del dominio, guardado como texto igual que `ArticleStatus`.

| Valor | Título en el menú |
|---|---|
| `Instalacion` | Instalar y cuidar mis placas |
| `Ahorro` | Pagar menos |
| `Ubicacion` | Según dónde vivo |

Los títulos están en un único sitio de `Application` y los usan el menú y el admin. Cambiar uno exige un despliegue.

Alternativas descartadas:
- **Categorías principales como grupos**: cada grupo tendría página pública propia. Además, al guardar un artículo, su categoría pasaría a ser la principal y cambiarían los listados.
- **Texto libre**: una errata crearía un grupo nuevo en el menú.
- **Colección de grupos con su pantalla**: demasiado para tres valores que casi no cambian.

### D2. Texto propio, no la descripción
`Category.MenuText` es opcional y admite 70 caracteres. `Description` no sirve: también es la metadescripción, el subtítulo de la página y un dato del JSON-LD, así que rellenarla para el menú cambiaría el SEO.

### D3. Solo en categorías principales
Las subcategorías aparecen como enlaces debajo de su categoría, como ahora. El formulario no les ofrece los dos campos y, al guardarlas, se vacían.

### D4. Categorías sin grupo
Salen al final, en «Más temas», para que ninguna desaparezca. Si ninguna tiene grupo, como justo después del despliegue, salen todas en la misma rejilla sin títulos.

### D5. Los dos formularios envían los campos
`SaveCategoryCommand` sustituye todos los valores. Si la ventana del editor no enviara los nuevos, guardar desde ella borraría el grupo y el texto. Por eso los incluye, y una prueba lo cubre.

### D6. El enlace contiene solo el nombre
El nombre de la categoría es el único texto del enlace; la frase va fuera, asociada con `aria-describedby`. Toda la casilla se puede pulsar con un pseudoelemento. Así no cambia el texto de los enlaces internos que leen los buscadores. Los títulos de grupo son párrafos que nombran su lista con `aria-labelledby`, no encabezados, para no alterar el esquema de cada página.

### D7. Un solo dueño del estado abierto
- Con JavaScript (`html.js`) solo cuenta `is-open`: clic inmediato, 140 ms de espera al entrar con el ratón y 280 ms al salir. Un clic en los 300 ms siguientes a abrirlo con el ratón no lo cierra. `Esc`, un clic fuera o en el fondo y salir con el tabulador lo cierran.
- Sin JavaScript sigue la apertura por CSS.
- La lógica se queda en `site.js`, que ya controla la cabecera: no es un script nuevo.

### D8. Aspecto
El prototipo manda. Colores con los tokens de marca, nunca con sus códigos (`ColoresDeMarcaTests`). El amarillo queda en la franja de la calculadora y en la línea del elemento activo. Con `prefers-reduced-motion` no hay transiciones.

## Contenido inicial

| Categoría | Grupo | Texto del menú |
|---|---|---|
| Placas solares | Instalar y cuidar mis placas | Qué placas e inversor elegir y cuánto producen |
| Baterías solares | Instalar y cuidar mis placas | Cuál elegir, cuánto cuesta y qué pasa en un apagón |
| Instalación y mantenimiento | Instalar y cuidar mis placas | Presupuestos, seguros, averías y limpieza |
| Ahorro y rentabilidad | Pagar menos | Cuánto baja tu factura y cuándo recuperas el dinero |
| Ayudas y subvenciones | Pagar menos | Subvenciones, rebajas de impuestos y trámites |
| Comunidades de vecinos | Según dónde vivo | Cómo aprobarlo en la junta y repartir los costes |
| Guías por comunidad autónoma | Según dónde vivo | Precios, ayudas y producción en tu zona |

Dentro de cada grupo manda el campo «Orden». Con el actual, «Instalación y mantenimiento» sale antes que «Placas solares»; para verlas como en el prototipo hay que cambiar ese orden, que también afecta a los demás sitios donde se listan las categorías.

Franja: «¿Cuánto ahorrarías con placas? Cuatro preguntas y un minuto.», con el enlace «Abrir la calculadora».

## Risks / Trade-offs

- **Entre el despliegue y la edición, el menú sale sin grupos** → es utilizable (D4) y los valores están preparados.
- **Se vuelve a la versión anterior** → ignora los campos nuevos, pero si guarda una categoría los borra y hay que rellenarlos otra vez.
- **Conflictos en las instantáneas** con otras ramas que cambien la cabecera → se regeneran al integrar.
