# ADR-012 Informe solar en PDF con PDFsharp 6.2.4

| Estado | Aceptada |
|---|---|
| Fecha | 2026-12-10 |
| Referencias | Cambio `calculadora-solar-pdf`; `docs/operacion/calculadora-solar.md` |

## Contexto
La calculadora ofrece su resultado en PDF. El contenedor no tiene navegador ni fuentes, el portal no es de código abierto y el documento debe poder leerse con un lector de pantalla.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| PDFsharp 6.2.4 | MIT; genera PDF etiquetado; pocos milisegundos por informe | Se maqueta a mano; sin garantía de arreglos para la rama 6.2 | Medio |
| PDFsharp 6.5.0 o posterior | Rama con mantenimiento | AGPL-3.0 o licencia comercial | Alto |
| MigraDoc 6.2.4 | MIT; maqueta solo | Falla al pedirle un PDF etiquetado | Alto en accesibilidad |
| QuestPDF | Maquetación cómoda | No es de código abierto; gratis solo por debajo de 1 M USD de ingresos anuales | Medio |
| Chromium | Reutiliza el HTML | Peso, memoria y superficie de ataque en el contenedor | Alto |

## Decisión
PDFsharp, fijado en `[6.2.4]`, tras el puerto `ISolarReportRenderer`. Las frases y las cifras se deciden en la capa de aplicación, que comparte sus textos con la página; infraestructura solo dibuja. Inter Regular y Bold van incrustadas con su licencia OFL.

## Consecuencias
- **No se sube la versión de PDFsharp** sin revisar antes su licencia. Si aparece un fallo grave sin arreglo en la 6.2, se cambia de biblioteca o se compra la licencia.
- Se fija `System.Security.Cryptography.Pkcs` 10: PDFsharp arrastra la 8.0.1, que tiene vulnerabilidades conocidas.
- Un texto más largo puede llevar el informe a una página más; las pruebas comprueban que nada se salga ni se solape.
- El informe no se anuncia como PDF/UA mientras una herramienta de validación no lo confirme.
