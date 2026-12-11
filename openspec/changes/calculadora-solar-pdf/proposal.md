# Proposal

## Why

Entrega 2c de `docs/plan-calculadora-solar.md`. El visitante ve su estimación, pero solo puede llevarse un resumen de texto. Un informe en PDF le sirve para guardarla, imprimirla y preguntar a un instalador con los supuestos delante.

## What Changes

- **Botón «Descargar PDF»** en el resultado, junto a «Copiar resumen». Sin registro ni correo.
- **Informe A4** con respuestas, resultado en rango, gráficos, cuentas a 25 años, supuestos con su fuente y preguntas para el instalador.
- **Punto `POST /calculadora-solar/informe`**: recibe las respuestas, recalcula y devuelve el PDF. No guarda nada.
- **PDF accesible**: etiquetado, con idioma, título y texto alternativo en los gráficos.
- **Textos del resultado en un solo sitio**: pasan de la web a la capa de aplicación para que página y PDF digan lo mismo. El JSON no cambia.
- **Cambio sobre el plan**: se usa PDFsharp sin MigraDoc y en la versión 6.2.4. Las posteriores dejan la licencia MIT y MigraDoc no genera PDF accesibles (`design.md`, D1).

## Capabilities

### New Capabilities

- `solar-calculator-report`: informe en PDF de la estimación solar.

### Modified Capabilities

<!-- La página y el motor no cambian su comportamiento. El botón se especifica en la capacidad nueva. -->

## Impact

- **HTML público**: solo la página de la calculadora, con un botón y una línea de estado. Cambia su instantánea. Sigue apagada en producción.
- **URL nueva**: `/calculadora-solar/informe`, solo `POST`. No es indexable.
- **Consent Mode, GTM, AdSense y `ads.txt`**: sin cambios. No se mide la descarga.
- **Datos personales**: el PDF no pide ni contiene nombre, dirección ni textos libres. No se guarda ni se registra.
- **Dependencias**: `PDFsharp` 6.2.4 (MIT), `System.Security.Cryptography.Pkcs` 10.0.16 para sustituir una versión vulnerable, y `PdfPig` (Apache 2.0) solo en las pruebas.
- **Fuentes**: dos archivos de Inter 4.1 (licencia OFL) dentro del repositorio. Obtenerlos exige descargar `Inter-4.1.zip` (34 MB) de la página oficial en GitHub.
- **MongoDB y R2**: sin cambios.
- **Depende de** `calculadora-solar-pagina`, ya integrada.
- **Fuera de alcance**: enviar el informe por correo, guardarlo, enlaces para compartir, código QR y marca de terceros.

### Lista cerrada de archivos

**Nuevos**
- `Application/Solar/SolarReport.cs` (consulta, handler, modelo del informe y puerto `ISolarReportRenderer`)
- `Infrastructure/Solar/Report/**` (generador, resolutor de fuentes, `Inter-Regular.ttf`, `Inter-Bold.ttf` y `OFL.txt`)
- `paginaWeb/Scripts/calculadora/report.ts` y su prueba
- `tests/Solar.Tests/Informe/**`, `tests/Solar.Tests/Reloj.cs` y `tests/Web.IntegrationTests/SolarReportEndpointTests.cs`
- `docs/adr/ADR-012-informe-solar-pdfsharp.md`

**Movidos, sin cambiar su contenido**
- `paginaWeb/Models/Calculadora/{SolarTexts,SolarEstimateResponse}.cs` → `Application/Solar/Presentation/`

**Modificados**
- `Application/Solar/SolarCalculatorOptions.cs`, `Application/Solar/EstimateSolarSavings.cs` (la fecha peninsular se comparte)
- `Infrastructure/DependencyInjection.cs`, `Infrastructure/Infrastructure.csproj`
- `paginaWeb/Controllers/CalculadoraController.cs`, `paginaWeb/PublicSite/SolarCalculatorRegistration.cs`, `paginaWeb/Models/PublicPageMappings.cs`, `paginaWeb/Models/Calculadora/CalculatorPageViewModel.cs`, `paginaWeb/appsettings.json`
- `paginaWeb/Views/Calculadora/Index.cshtml`, `paginaWeb/Scripts/calculadora/{app,api,main}.ts` y `app.test.ts`
- `paginaWeb/Styles/components/calculadora.css` y el CSS compilado
- `tests/Solar.Tests/Solar.Tests.csproj`, `tests/Solar.Tests/CasoDeUso/EstimarAhorroTests.cs`, `tests/Web.IntegrationTests/Web.IntegrationTests.csproj`, `tests/Web.IntegrationTests/SolarCalculatorTextTests.cs` y la instantánea `calculadora-solar.verified.html`
- `docs/adr/README.md`, `docs/operacion/calculadora-solar.md` y los dos planes
