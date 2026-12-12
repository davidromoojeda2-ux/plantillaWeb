# Proposal

## Why

Entrega 2b de `docs/plan-calculadora-solar.md`. El motor ya calcula ahorro, inversión y amortización por provincia, pero nadie puede usarlo. Esta entrega añade la página `/calculadora-solar` de la maqueta, con el resultado explicado y sin registro.

Es contenido que influye en el dinero del lector (YMYL). Por eso **en producción no se puede abrir hasta que una persona firme las cifras**, y esa condición la comprueba el código.

## What Changes

- **Página** `/calculadora-solar`: cuatro preguntas, resultado y panel «Tu recorrido», en escritorio y móvil.
- **Resultado**: ahorro y amortización en rango, instalación, inversión, producción y consumo por mes, saldo a 25 años, comparación con y sin batería, avisos y supuestos con su fuente.
- **Afinar el cálculo**: potencia contratada, precios, superficie, sombras, número de placas y presupuesto recibido.
- **«Usar mi ubicación»**, opcional: elige la provincia en el navegador sin enviar las coordenadas.
- **Punto de cálculo** `POST /calculadora-solar/estimacion`, sin sesión ni cookies y con límite de peticiones.
- **Interruptor** `SolarCalculator:Enabled`, apagado por defecto. Apagado, la página no existe ni se enlaza.
- **SEO**: canonical, migas, JSON-LD, entrada en el sitemap y enlace en el menú, solo con la calculadora disponible.

## Capabilities

### New Capabilities

- `solar-calculator-page`: página pública de la calculadora, su punto de cálculo y las condiciones para publicarla.

### Modified Capabilities

<!-- El motor (solar-savings-estimate y solar-reference-data) no cambia su comportamiento. -->

## Impact

- **HTML público**: con el interruptor apagado no cambia nada y ninguna instantánea se modifica. Al encenderlo, el menú de todas las páginas gana el enlace «Calculadora». Se añade una instantánea nueva para la página.
- **URL nuevas**: `/calculadora-solar` y `/calculadora-solar/estimacion`. La primera es definitiva desde el primer día.
- **Consent Mode, GTM, AdSense y `ads.txt`**: sin cambios. Se añade la ubicación de anuncio «Calculadora» al panel de publicidad de la fase 4; no pinta nada hasta que alguien configure una unidad ahí. El script de la página lleva `nonce`. No se añade ningún evento de analítica.
- **Datos personales**: las respuestas no se guardan ni se registran. El límite de peticiones usa la IP en memoria durante un minuto.
- **MongoDB**: sin cambios.
- **Depende de** `base-typescript` (entrega 2a).
- **Fuera de alcance**: PDF (2c), editar cifras en el admin (3), bloque para artículos (4), MCP (5), enlace desde la portada, analítica de uso y medir qué dato pesa más en el resultado.

### Lista cerrada de archivos

**Nuevos**
- `Application/Solar/SolarCalculatorPage.cs` y `Application/Solar/SolarCalculatorOptions.cs`
- `paginaWeb/Controllers/CalculadoraController.cs`
- `paginaWeb/Models/Calculadora/**` (modelo de la vista, entrada y salida del punto de cálculo, textos)
- `paginaWeb/PublicSite/SolarCalculatorRegistration.cs` (opciones, aviso al arrancar, límite de peticiones y tamaño máximo)
- `paginaWeb/Views/Calculadora/**`
- `paginaWeb/Scripts/calculadora/**` (sobre lo creado en la 2a) y `paginaWeb/Scripts/html.d.ts`
- `paginaWeb/Styles/components/calculadora.css`
- `tests/Web.IntegrationTests/SolarCalculator{,Endpoint,Text}Tests.cs`, `Infraestructura/SolarCalculatorHost.cs` y la instantánea
- `tests/Solar.Tests/CasoDeUso/PaginaDeCalculadoraTests.cs`

**Modificados**
- `Application/PublicSite/SiteChrome.cs`, `Application/DependencyInjection.cs`
- `Application/Solar/{SolarPorts,SolarEstimateDto,EstimateSolarSavings}.cs` e `Infrastructure/Solar/EmbeddedSolarParametersSource.cs` (fecha de fin de las ayudas y años de cambio de equipo como supuestos)
- `Domain/Entities/AdvertisingSettings.cs` y `paginaWeb/Components/Admin/AdvertisingManager.razor` (ubicación «Calculadora»)
- `paginaWeb/Models/PublicPageMappings.cs`, `paginaWeb/vitest.config.ts`
- `paginaWeb/Program.cs`, `paginaWeb/appsettings.json`, `paginaWeb/appsettings.Development.json`
- `paginaWeb/ViewComponents/NavbarViewComponent.cs`, su modelo y `Views/Shared/Components/Navbar/Default.cshtml`
- `paginaWeb/Controllers/SeoController.cs`
- `paginaWeb/Styles/tailwind.css` y el CSS compilado
- `tests/Architecture.Tests/VistasPublicasTests.cs` (vigilar el controlador nuevo), `tests/Web.IntegrationTests/AdvertisingTests.cs`, `tests/Solar.Tests/CasoDeUso/EstimarAhorroTests.cs`
- `docs/operacion/calculadora-solar.md`, `docs/operacion/publicidad.md`, `docs/plan-calculadora-solar.md`, `docs/plan-refactorizacion-proyecto-actual.md`
