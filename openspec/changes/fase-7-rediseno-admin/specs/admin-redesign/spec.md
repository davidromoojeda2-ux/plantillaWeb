# Spec Delta

## Purpose

Que el panel siga el prototipo `docs/prototipos/rediseno-vistas/` (`Main`, `Articulos` y `Editor`) sin perder pantallas, permisos ni datos, y sin enseñar cifras que el sistema no conoce.

## ADDED Requirements

### Requirement: Menú por grupos

El menú lateral SHALL agrupar las pantallas en General, Contenido, Operación y Sitio público, y SHALL enseñar cada entrada solo a quien tiene su permiso.

#### Scenario: Pantallas existentes

- **WHEN** una persona con rol Administrador abre el panel
- **THEN** el menú enlaza Panel, Estadísticas, Artículos, Páginas, Categorías, Medios (Imágenes y Documentos), Comentarios, Autores, Automatización, SEO y AdSense (SEO y Publicidad), Ajustes del sitio, Redirecciones, Claves de API, Usuarios, Auditoría y Ver portada

#### Scenario: Rol sin permisos de operación

- **WHEN** una persona con rol Autor abre el panel
- **THEN** no ve las entradas cuyo permiso no tiene ni un grupo sin entradas

#### Scenario: Entrada activa y migas

- **WHEN** se abre `/admin/articulos`
- **THEN** «Artículos» se marca como página actual (`aria-current="page"`) y la cabecera dice «PANEL / ARTÍCULOS»

#### Scenario: Sitio activo

- **WHEN** se abre el panel
- **THEN** «Sitio activo» muestra `unautonomo.com` como texto, sin selector

### Requirement: Inicio con datos reales

El inicio SHALL mostrar indicadores, últimos artículos, salud del sitio y camino a AdSense calculados por `GetSiteOverviewQuery`, y SHALL mostrar un estado vacío donde no hay datos.

#### Scenario: Por revisar

- **WHEN** hay artículos generados con IA en estado «En revisión»
- **THEN** el indicador «Por revisar» enseña cuántos son y enlaza a la pestaña «En revisión» de la lista

#### Scenario: URL en el sitemap

- **WHEN** quien edita todos los artículos abre el inicio
- **THEN** el indicador cuenta las mismas direcciones que publican los sitemaps

#### Scenario: Visitas sin GA4

- **WHEN** se abre el inicio
- **THEN** «Visitas al sitio» no enseña ninguna gráfica ni cifra y ofrece «Conectar GA4»

#### Scenario: Camino a AdSense

- **WHEN** quien gestiona la publicidad abre el inicio
- **THEN** ve los pasos deducidos de la configuración vigente, marcados como hechos o pendientes, y el recuento «N de 5»

#### Scenario: Sin permiso de publicidad

- **WHEN** una persona sin permiso de publicidad abre el inicio
- **THEN** no recibe ni ve los pasos de AdSense ni el estado de `ads.txt`

#### Scenario: Ajustes fuera del inicio

- **WHEN** quien gestiona los ajustes quiere editar los grupos de WhatsApp o las redes
- **THEN** los encuentra en «Ajustes del sitio» (`/admin/ajustes`)

### Requirement: Lista de artículos

La lista SHALL ofrecer pestañas por estado con su recuento, búsqueda por título, filtro de categoría y filtro de origen.

#### Scenario: Pestañas

- **WHEN** se elige «Programados»
- **THEN** solo quedan los artículos programados y la pestaña se marca como seleccionada

#### Scenario: Origen

- **WHEN** se elige «Automatización» en el filtro de origen
- **THEN** solo quedan los artículos generados con IA

#### Scenario: Desplegables nativos

- **WHEN** se abren los filtros de categoría y de origen
- **THEN** son `<select>` nativos con el aspecto de `select.css`

### Requirement: Editor según el prototipo

El editor SHALL tener una barra superior con el estado y las acciones de guardar, y una columna lateral con Publicación, SEO y «Antes de publicar», sin cambiar el JSON de los bloques.

#### Scenario: Guardar borrador

- **WHEN** se pulsa «Guardar borrador» en un artículo no publicado
- **THEN** se guarda en estado Borrador

#### Scenario: Publicar sin permiso

- **WHEN** una persona sin permiso de publicar edita un artículo
- **THEN** la acción principal es «Enviar a revisión»

#### Scenario: Vista previa

- **WHEN** el artículo no está publicado
- **THEN** «Vista previa» está desactivada y explica que la página pública existe al publicar

#### Scenario: Menú de bloques

- **WHEN** se pulsa el «+» de un bloque y se escribe en «Filtrar»
- **THEN** solo quedan los tipos de bloque que coinciden

#### Scenario: Menú de un bloque

- **WHEN** se abre el menú del asa de un bloque
- **THEN** ofrece «Ancho completo», «Mover arriba», «Mover abajo» y «Eliminar», y el ancho completo solo cambia la vista del editor

#### Scenario: JSON intacto

- **WHEN** se guarda un artículo tras usar los menús nuevos
- **THEN** el JSON de los bloques tiene la misma forma que antes
