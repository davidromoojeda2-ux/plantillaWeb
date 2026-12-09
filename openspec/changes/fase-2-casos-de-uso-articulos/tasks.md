# Tasks

## 1. Núcleo de casos de uso

- [x] 1.1 `Error`, `Result` y `Result<T>` con pruebas.
- [x] 1.2 Interfaces de comandos, consultas y handlers.
- [x] 1.3 Decoradores de *logging* y de excepciones de dominio; registro por escaneo con pruebas.
- [x] 1.4 Actualizar ADR-002 (decoradores sin Scrutor).

## 2. Dominio de artículos

- [x] 2.1 `EnRevision`, `ArticleOrigin`, campos de revisión y propuesta con setters privados.
- [x] 2.2 Transiciones e invariante de revisión con pruebas.
- [x] 2.3 Eventos de dominio de artículos.
- [x] 2.4 Mapeo de MongoDB (eventos fuera del documento) y datos de prueba con las transiciones.

## 3. Outbox

- [x] 3.1 Puerto `IDomainEventPublisher`, manejadores `IDomainEventHandler<T>` y registro de tipos de evento.
- [x] 3.2 Outbox en MongoDB con reclamación, reintentos e índice TTL.
- [x] 3.3 Despachador en segundo plano y manejadores de tiempo real y menú.
- [x] 3.4 Pruebas de integración del outbox.

## 4. Casos de uso de artículos

- [x] 4.1 Crear, actualizar, eliminar y destacar.
- [x] 4.2 Aprobar y publicar programados.
- [x] 4.3 Validar, corregir y reescribir con IA; quitar y sustituir enlaces.
- [x] 4.4 `IArticleService` solo con lecturas; automatización con `CreateArticleCommand` y propuesta de IA.

## 5. Admin

- [x] 5.1 Dividir `ArticulosController` en cuatro controladores con las mismas rutas.
- [x] 5.2 Panel de aprobación y estado «Programado» con fecha en el formulario.
- [x] 5.3 Estado y filtro «En revisión» en el listado.

## 6. Verificación

- [x] 6.1 Compilación en Release sin errores y pruebas en verde, con instantáneas sin cambios.
- [x] 6.2 Comprobación manual del admin en local (crear, aprobar, programar).
- [x] 6.3 Plan y documentación actualizados.
