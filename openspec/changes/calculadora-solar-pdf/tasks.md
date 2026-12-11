# Tasks

Rama: `feature/calculadora-solar-pdf`, desde `proyecto-en-desarrollo`. Cada tarea de código empieza por su prueba.

## 1. Preparación

- [x] 1.1 Comprobar que ninguna rama activa toca los archivos modificados de la propuesta.
- [x] 1.2 Con permiso, descargar `Inter-4.1.zip` de `github.com/rsms/inter` y quedarse con las dos fuentes y la licencia.
- [x] 1.3 Añadir `PDFsharp` `[6.2.4]` y `System.Security.Cryptography.Pkcs`; verificar que no hay paquetes vulnerables y que la licencia es MIT.

## 2. Aplicación

- [x] 2.1 Mover `SolarTexts` y `SolarEstimateResponse` a `Application/Solar/Presentation` en un commit propio; verificar que el ejemplo JSON no cambia.
- [x] 2.2 `GenerateSolarReportQuery` y `SolarReportContent`; verificar que sus textos son los de la estimación y los escenarios de «Origen y fecha visibles».

## 3. Generador

- [x] 3.1 Fuentes incrustadas; verificar que funciona sin fuentes del sistema.
- [x] 3.2 Primera página: respuestas, resultado, avisos, ayuda y meses.
- [x] 3.3 Segunda página: saldo, supuestos, preguntas y aviso.
- [x] 3.4 Comparación en columnas; verificar páginas, márgenes y solapes en el peor caso.
- [x] 3.5 Etiquetas, idioma, título y textos alternativos; verificar la estructura con PdfPig.

## 4. Web

- [x] 4.1 `POST /calculadora-solar/informe` con su límite; verificar los escenarios de «Cifras recalculadas en el servidor» y «Uso acotado y privado».
- [x] 4.2 Botón y `report.ts`: espera, doble pulsación, error, 429 y error de campo.
- [x] 4.3 Aceptar la instantánea, con el botón como única diferencia.

## 5. Verificación

- [x] 5.1 Revisar el PDF a la vista, en pantalla y en escala de grises: normal, con presupuesto, comparación y peor caso. En un móvil real lo prueba una persona (abajo).
- [ ] 5.2 Validar la accesibilidad con veraPDF o PAC y anotar el resultado. Las pruebas ya comprueban etiquetas, idioma, encabezados y textos alternativos.
- [ ] 5.3 Descargar desde el navegador (hecho) y generar el informe en la imagen de Docker (pendiente: solo se ha probado allí la biblioteca, con un documento parecido).
- [x] 5.4 Medir tiempo (menos de 100 ms en el servidor), tamaño (menos de 300 KB) y JavaScript de la página (sigue por debajo de 20 KB).
- [x] 5.5 `dotnet build` y `dotnet test` de la solución, `check:js` y `test:js` en verde.

## 6. Cierre

- [x] 6.1 ADR-012 y su fila en el índice.
- [x] 6.2 Guía de operación, propuesta de privacidad y estado en los dos planes.

## Antes de encenderla en producción

Las hace una persona: revisar las preguntas para el instalador y probar la descarga en un móvil real, también dentro de Instagram o Facebook.
