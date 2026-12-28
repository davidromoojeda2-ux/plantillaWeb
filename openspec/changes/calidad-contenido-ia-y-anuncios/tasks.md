# Tasks

## 1. Restos de la IA

- [x] 1.1 `AiResidueDetector` en `Application/Services`, conectado a `GeneratedArticleValidator`; pruebas en
  `tests/ArticleAutomation.Tests` de los cinco escenarios de «Restos del asistente de IA».
- [x] 1.2 Prueba de `ArticleAutomationService`: el resto llega a la corrección del segundo intento.

## 2. Resúmenes repetidos

- [x] 2.1 `SummaryIndex` en `Application/Seo`, con pruebas de los umbrales, de las tildes y del propio artículo.
- [x] 2.2 Regla `summary-repeated` en `SeoRules` y en la lista de tipos; pruebas del panel y del formulario.

## 3. Revisor de datos independiente

- [x] 3.1 Puerto `IAiArticleDataReviewer`, adaptador en `Infrastructure/Ai` y registro; pruebas del prompt (sin
  tema ni fragmento) y de la lectura de la respuesta.
- [x] 3.2 `GeneratedArticleInfo.DataReview` en el dominio, con su mapa de MongoDB; prueba de que una corrida
  antigua se lee sin él.
- [x] 3.3 Paso en `ArticleAutomationService` antes de guardar, con descarte de citas inventadas, suma de tokens,
  fallo sin bloqueo y cancelación; pruebas de cada caso.
- [x] 3.4 Observaciones en el detalle de la corrida; prueba en `AdminScreensTests`.

## 4. Enlaces internos

- [x] 4.1 `ArticleAdPositions` en `Application/Advertising`; la vista del artículo la usa; `AdPositionTests`
  solo cambia de clase y las instantáneas siguen igual.
- [x] 4.2 `InternalLinkPlacement` con pruebas de cada regla.
- [x] 4.3 La automatización aplica el reparto y lo anota en la corrida; prompt con 2 o 3 enlaces en secciones
  distintas. Pruebas.
- [x] 4.4 Reglas `link-blocks` y `link-repeated` en `SeoRules`; pruebas del panel y del formulario.

## 5. Prueba de anuncios

- [x] 5.1 `tools/publicidad/prueba_anuncios.py` (`medir` y `comparar`) con pruebas de la comparación y de la
  detección del modo de prueba.
- [x] 5.2 Comprobarla con un navegador real contra una página local: con modo de prueba y sin él.

## 6. Cierre

- [x] 6.1 `docs/operacion/panel-seo.md`, `worker.md` y `publicidad.md`, y `docs/plan-flujo-editorial-ia.md`.
- [x] 6.2 Compilación en Release y suite completa en verde; instantáneas sin cambios.
- [ ] 6.3 Tras desplegar, una corrida manual con un tema de prueba: el detalle muestra la revisión de datos.
