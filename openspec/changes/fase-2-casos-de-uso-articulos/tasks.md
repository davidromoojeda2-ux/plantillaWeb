# Tasks

## 1. Núcleo de casos de uso

- [ ] 1.1 `Error`, `Result` y `Result<T>` con pruebas.
- [ ] 1.2 Interfaces de comandos, consultas y handlers.
- [ ] 1.3 Decoradores de *logging* y de excepciones de dominio; registro por escaneo con pruebas.
- [ ] 1.4 Actualizar ADR-002 (decoradores sin Scrutor).

## 2. Dominio de artículos

- [ ] 2.1 `EnRevision`, `ArticleOrigin`, campos de revisión y propuesta con setters privados.
- [ ] 2.2 Transiciones e invariante de revisión con pruebas.
- [ ] 2.3 Eventos de dominio de artículos.
- [ ] 2.4 Mapeo de MongoDB (eventos fuera del documento) y datos de prueba con las transiciones.

## 3. Outbox

- [ ] 3.1 Puerto `IDomainEventPublisher`, manejadores `IDomainEventHandler<T>` y registro de tipos de evento.
- [ ] 3.2 Outbox en MongoDB con reclamación, reintentos e índice TTL.
- [ ] 3.3 Despachador en segundo plano y manejadores de tiempo real y menú.
- [ ] 3.4 Pruebas de integración del outbox.

## 4. Casos de uso de artículos

- [ ] 4.1 Crear, actualizar, eliminar y destacar.
- [ ] 4.2 Aprobar y publicar programados.
- [ ] 4.3 Validar, corregir y reescribir con IA; quitar y sustituir enlaces.
- [ ] 4.4 `IArticleService` solo con lecturas; automatización con `CreateArticleCommand` y propuesta de IA.

## 5. Admin

- [ ] 5.1 Dividir `ArticulosController` en cuatro controladores con las mismas rutas.
- [ ] 5.2 Panel de aprobación y estado «Programado» con fecha en el formulario.
- [ ] 5.3 Estado y filtro «En revisión» en el listado.

## 6. Verificación

- [ ] 6.1 Compilación en Release sin errores y pruebas en verde, con instantáneas sin cambios.
- [ ] 6.2 Comprobación manual del admin en local (crear, aprobar, programar).
- [ ] 6.3 Plan y documentación actualizados.
