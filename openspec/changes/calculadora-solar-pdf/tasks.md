# Tasks

Rama: `feature/calculadora-solar-pdf`, desde `proyecto-en-desarrollo`. Cada tarea de código empieza por su prueba.

## 1. Preparación

- [ ] 1.1 Comprobar que ninguna rama activa toca los archivos modificados de la propuesta.
- [ ] 1.2 Con permiso, descargar `Inter-4.1.zip` de `github.com/rsms/inter` y quedarse con las dos fuentes y la licencia.
- [ ] 1.3 Añadir `PDFsharp` `[6.2.4]` y `System.Security.Cryptography.Pkcs`; verificar que no hay paquetes vulnerables y que la licencia es MIT.

## 2. Aplicación

- [ ] 2.1 Mover `SolarTexts` y `SolarEstimateResponse` a `Application/Solar/Presentation` en un commit propio; verificar que el ejemplo JSON no cambia.
- [ ] 2.2 `GenerateSolarReportQuery` y `SolarReportContent`; verificar que sus textos son los de la estimación y los escenarios de «Origen y fecha visibles».

## 3. Generador

- [ ] 3.1 Fuentes incrustadas; verificar que funciona sin fuentes del sistema.
- [ ] 3.2 Primera página: respuestas, resultado, avisos, ayuda y meses.
- [ ] 3.3 Segunda página: saldo, supuestos, preguntas y aviso.
- [ ] 3.4 Comparación en columnas; verificar páginas, márgenes y solapes en el peor caso.
- [ ] 3.5 Etiquetas, idioma, título y textos alternativos; verificar la estructura con PdfPig.

## 4. Web

- [ ] 4.1 `POST /calculadora-solar/informe` con su límite; verificar los escenarios de «Cifras recalculadas en el servidor» y «Uso acotado y privado».
- [ ] 4.2 Botón y `report.ts`: espera, doble pulsación, error, 429 y error de campo.
- [ ] 4.3 Aceptar la instantánea, con el botón como única diferencia.

## 5. Verificación

- [ ] 5.1 Revisar el PDF a la vista, en pantalla, a 390 px y en escala de grises: normal, comparación y peor caso.
- [ ] 5.2 Validar la accesibilidad con veraPDF o PAC y anotar el resultado.
- [ ] 5.3 Descargar desde el navegador y generar el informe en la imagen de Docker.
- [ ] 5.4 Medir tiempo (menos de 100 ms en el servidor), tamaño (menos de 300 KB) y JavaScript de la página (sigue por debajo de 20 KB).
- [ ] 5.5 `dotnet build` y `dotnet test` de la solución, `check:js` y `test:js` en verde.

## 6. Cierre

- [ ] 6.1 ADR-012 y su fila en el índice.
- [ ] 6.2 Guía de operación, propuesta de privacidad y estado en los dos planes.

## Antes de encenderla en producción

Las hace una persona: revisar las preguntas para el instalador y probar la descarga en un móvil real, también dentro de Instagram o Facebook.
