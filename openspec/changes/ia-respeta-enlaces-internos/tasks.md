## 1. Validador

- [ ] 1.1 `IsInternalLink` y `RemoveUnknownInternalLinks` en `ArticleFormValidator`, con pruebas.

## 2. Casos de uso

- [ ] 2.1 `ArticleValidationReport.InternalLinkUrls` y `isInternal` en el JSON de validación.
- [ ] 2.2 `ArticleCorrectionIssue` con gravedad y URL; filtro de observaciones de enlaces.
- [ ] 2.3 La corrección quita internos inventados y propone solo sobre externos caídos.
- [ ] 2.4 Quitar enlaces y aplicar cambios ignoran internos y sanos.

## 3. Editor y prompt

- [ ] 3.1 El script del editor envía gravedad y URL y no ofrece corregir internos.
- [ ] 3.2 El prompt del corrector pide conservar los enlaces internos.

## 4. Cierre

- [ ] 4.1 Pruebas de casos de uso de enlaces internos.
- [ ] 4.2 Compilación y suite completa en verde.
