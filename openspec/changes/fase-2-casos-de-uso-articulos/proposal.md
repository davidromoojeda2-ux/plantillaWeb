# Proposal

## Why

Primera iteración de la fase 2 del plan (`docs/plan-refactorizacion-proyecto-actual.md`, sección 14), con el alcance validado por el usuario el 9 de diciembre de 2026: núcleo de casos de uso y módulo de artículos.

- `ArticulosController` tiene 1.029 líneas, 14 acciones y 10 dependencias, con lógica de negocio (corrección con IA, reescritura, enlaces) dentro del controlador (P1).
- `Article` expone el estado con setters públicos y cualquiera puede publicarlo (P5).
- **La automatización publica o programa artículos generados con IA sin revisión humana** (ajuste `AutoPublish` y hora de publicación), lo que incumple una regla no negociable del proyecto.
- Los cambios se avisan con un bus en memoria (`CmsChangeBus`) que pierde los avisos si el proceso se reinicia (ADR-003).

## What Changes

- **Casos de uso (ADR-002)**: `Result`/`Result<T>` con error tipado, `ICommandHandler`/`IQueryHandler`, decoradores de *logging* y de traducción de excepciones de dominio, registro por escaneo del ensamblado.
- **`Article` con transiciones**: estado, fechas y revisión solo cambian con métodos (`Publicar`, `Programar`, `PasarABorrador`, `MarcarGeneradoPorIa`, `Aprobar`). Nuevo estado **`EnRevision`** y origen **`Manual`/`Ia`**.
- **Revisión humana del contenido de IA**: la automatización crea los artículos «En revisión» con la publicación que habría hecho (inmediata o programada) como propuesta. Nada de IA se publica ni se programa sin aprobación. Al aprobar, la persona decide: publicar ya, **programar en una fecha** (por defecto la propuesta) o dejarlo como borrador revisado.
- **Programación desde el formulario**: el estado «Programado» con fecha y hora pasa a estar disponible en el formulario del artículo para cualquier artículo revisado.
- **Casos de uso de artículos**: crear, actualizar, eliminar, destacar, aprobar, publicar programados, validar, corregir y reescribir con IA, quitar y sustituir enlaces.
- **`ArticulosController` dividido** en `ArticulosController` (CRUD, destacar, aprobar), `ArticulosIaController` (validar, corregir, reescribir), `ArticulosEnlacesController` y `ArticulosMediosController`, con las **mismas URL**.
- **Eventos de dominio con outbox (ADR-003)**: los cambios de artículos generan eventos que se guardan en la colección `outbox` y un despachador los entrega (tiempo real del admin e invalidación del menú). El despachador vive en la web hasta que la fase 5 lo mueva al worker.

## Capabilities

### New Capabilities

- `article-use-cases`: casos de uso del módulo de artículos con `Result` y controladores finos.
- `ai-article-review`: revisión humana obligatoria del contenido generado con IA y programación tras aprobar.
- `domain-events-outbox`: eventos de dominio persistidos y despachados desde el outbox.

### Modified Capabilities

<!-- Ninguna especificación vigente cubre estos comportamientos. -->

## Impact

- **Código**: `Domain/Entities/Article.cs`, `Application/Common`, `Application/Articles`, `Application/Services/ArticleService.cs` (solo lecturas), `ArticleAutomationService` (crea en revisión), `Infrastructure/Persistence` (mapeo y outbox), controladores y vistas del admin de artículos, worker de programados.
- **Comportamiento público**: ninguno; las instantáneas HTML no cambian.
- **Comportamiento del admin**: nuevo filtro y aviso «En revisión», panel de aprobación y estado «Programado» en el formulario.
- **Automatización**: `AutoPublish` y la hora de publicación ya no publican: se guardan como propuesta para la aprobación.
- **Persistencia**: campos nuevos en `articles` (`Origin`, `ReviewedBy`, `ReviewedAt`, `ProposedPublishAt`, `PublishOnApproval`) con valores por defecto compatibles; los artículos existentes cuentan como `Manual`. Colección nueva `outbox` con índice TTL.
- **Fuera de alcance (siguientes iteraciones de la fase 2)**: `Author` como entidad, casos de uso de categorías, páginas, medios, documentos, comentarios y ajustes, y la revalidación de sesión del admin (línea base `WebSinRepositorios`).
