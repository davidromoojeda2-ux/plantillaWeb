# Plan de la calculadora solar

> **Estado: propuesta, pendiente de validar por una persona.** Fecha: 10 de diciembre de 2026.
> Entrega 1 (motor y datos) implementada e integrada en `proyecto-en-desarrollo`; nada visible. Las cifras siguen sin firmar: `docs/operacion/calculadora-solar.md`. C1 y C8 están decididas; C2–C6 siguen pendientes (sección 11).
> Entrega 2a (cambio `base-typescript`) implementada e integrada en `proyecto-en-desarrollo`. Entrega 2b (cambio `calculadora-solar-pagina`) implementada e integrada en `proyecto-en-desarrollo`, apagada por defecto; para encenderla faltan la firma de las cifras y los textos. Deja fuera de la primera versión la lista de qué dato pesa más en el resultado.
> Entrega 2c (cambio `calculadora-solar-pdf`) implementada e integrada en `proyecto-en-desarrollo`, apagada con la página; C7 queda decidida (ADR-012). Falta generar el PDF en la imagen de Docker y validar su accesibilidad con una herramienta.
> Accesos desde portada, categorías y artículos (cambio `calculadora-solar-accesos`): implementados; aparecen solo con la calculadora disponible. El del pie se retiró el 12 de diciembre de 2026 con el pie nuevo (`filtros-listados-y-pie`).

## 1. Qué se construye y por qué

Una página propia, `/calculadora-solar`, que responde a «¿cuánto ahorraría con placas solares y en cuántos
años las pago?» con un cálculo explicable, sin registro y sin pedir datos personales.

La calculadora ya está prevista: tiene maqueta (`docs/prototipos/rediseno-vistas/Calculadora.dc.html` y
`MovilCalculadora.dc.html`) y el plan de refactorización la dejó en un cambio aparte, a la espera de que una
persona revise las cifras (sección 8). Este plan conserva la maqueta y sustituye su motor, que es de ejemplo.

**Objetivos**
- Estimación creíble por provincia, con rango y supuestos a la vista.
- Contenido útil y difícil de copiar, que enlace con los artículos y dé motivos para enlazar el portal.
- Un solo motor probado que sirva para la página, el bloque de los artículos y el servidor MCP.

**Fuera de alcance**: captar contactos para instaladores, pedir dirección o CUPS, leer facturas en PDF, dibujar
el tejado en un mapa, tarifa 3.0TD, instalaciones de más de 15 kW y recomendar marcas o financiación.

**Sería un fracaso** si promete un ahorro que luego no llega, si muestra una ayuda caducada o si empeora la
velocidad de la página en móvil.

## 2. Qué falla en el cálculo de la maqueta

| Maqueta | Problema | Propuesta |
|---|---|---|
| Cuatro zonas con producción fija | Canarias usa 1.700 kWh/kWp y PVGIS da 1.609 en Las Palmas; «centro» usa 1.450 y Madrid da 1.610 | Datos de PVGIS por provincia |
| Autoconsumo fijo (45 %, o 75 % con batería) | No depende del tamaño: 4 placas y 20 placas aprovechan el mismo porcentaje | Balance hora a hora |
| Energía = 75 % de la factura | La parte fija no es proporcional: se equivoca más en facturas bajas | Restar el coste fijo de la potencia, o pedir los kWh |
| Excedentes limitados en el año | La compensación se liquida por periodo de facturación, de un mes como máximo | Límite mes a mes |
| Placas para cubrir todo el consumo | No es necesariamente el tamaño más rentable | Comparar tamaños y elegir |
| Una sola cifra, con céntimos | Aparenta una precisión que no existe | Rango y tres escenarios |

Valores de PVGIS 5.3 consultados el 10-12-2026 (1 kWp, sur, 30°, pérdidas del 14 %): Madrid 1.610 kWh/año,
Bilbao 1.165, Sevilla 1.667 y Las Palmas 1.609.

## 3. Enfoques

| Enfoque | A favor | En contra |
|---|---|---|
| **A. Motor en TypeScript, en el navegador** | Respuesta inmediata y sin servidor; tipos | Las fórmulas quedan fuera del dominio y de las pruebas .NET; sin decimales nativos; MCP y la página sin JavaScript necesitarían otro motor o Node; hay que enviar los datos solares al navegador |
| **B. Motor en C# y página Razor con interfaz en TypeScript** (recomendado) | Un motor, con `decimal` y pruebas; reutilizable; página ligera e indexable | Cada cambio hace una petición corta |
| **C. Blazor WebAssembly** | Mismo C# en el navegador | Descarga grande en móvil; choca con Core Web Vitals y con ADR-006, que deja Blazor para el admin |
| **D. Motor en Rust** (WebAssembly o biblioteca nativa) | Muy rápido; el mismo motor puede servir en navegador y servidor | Tercer lenguaje y otra compilación en Docker y CI; puente con .NET; decimales con librería externa; la CSP prevista en la fase 4 tendría que permitir WebAssembly; más difícil de mantener |

**Recomendación: B.** El cálculo es pequeño, así que el tiempo lo marca la red. El navegador espera 200 ms tras
el último cambio y cancela la petición anterior.

**Por qué no Rust**: su ventaja es la velocidad y aquí no hace falta. Unos 35 tamaños × 864 horas tipo × 3
escenarios × con y sin batería son unos 180.000 pasos; con 8.760 horas, 1,8 millones. C# debería resolver ambos
casos dentro del objetivo de la sección 10, que se comprueba en la entrega 1. Se reconsideraría con simulaciones
masivas, sombras en 3D o una aplicación sin conexión.

**Regla**: ninguna fórmula de energía o de dinero vive en TypeScript. El navegador valida lo básico, mueve los
pasos, pide la estimación y pinta lo que recibe. Si la respuesta se nota lenta, primero se ajustan la espera y la
caché.

## 4. Experiencia

Se mantiene el flujo de la maqueta: cuatro preguntas, resultado y panel «Tu recorrido».

1. **Inmueble**: casa, piso (participación en una instalación de la comunidad) o negocio con tarifa 2.0TD.
2. **Consumo**: factura mensual o kWh al año («si los sabes, el cálculo es mejor»), y cuándo gastas más.
3. **Tejado**: provincia (lista o botón «Usar mi ubicación»), orientación e inclinación (plano, normal,
   pronunciada).
4. **Batería**: no, sí o «compárame las dos».
5. **Resultado**.

**Ubicación**. La lista de provincias, con Ceuta y Melilla, es la vía principal y siempre funciona. El botón «Usar
mi ubicación» es una ayuda opcional:

- Pide permiso **solo al pulsarlo**, nunca al cargar la página.
- El navegador busca la más cercana de las 52 localidades con datos. **Las coordenadas no se envían al servidor, no
  se guardan y no van a la analítica**: solo se usa la provincia elegida.
- Muestra «Hemos elegido Sevilla. ¿Es correcto?» y deja cambiarla: cerca de un límite puede salir la provincia
  vecina, y la instalación puede estar en otra casa.
- Si se deniega el permiso, falla, tarda demasiado o el visitante está fuera de España, se explica en una frase y
  queda la lista. El botón no aparece si el navegador no admite la función.

**Por IP, descartado**: falla a menudo en la provincia, sobre todo con datos móviles y VPN, y el error pasaría
desapercibido en el resultado. Además trata un dato personal y obliga a servir esa parte fuera de la caché.

Un desplegable «Afinar el cálculo» permite cambiar potencia contratada, precio de la energía, pago por
excedentes, superficie útil, sombras, número de placas y presupuesto recibido. Nada de esto es obligatorio.

```text
┌───────────────────────────────────────────────┬──────────────────────┐
│ Resultado · estimación orientativa            │ Tu recorrido         │
│                                               │ ✓ Casa       Cambiar │
│ Recuperas la inversión en    X a Y años       │ ✓ 80 € al mes        │
│ Ahorro al año                A a B €          │ ✓ Madrid · sur       │
│ Instalación                  N placas, K kWp  │ ✓ Sin batería        │
│ Inversión                    C €, IVA incl.   │                      │
│                                               │ Supuestos            │
│ [Producción y consumo, mes a mes]             │ valor · fuente ·     │
│ [Sin batería | Con batería, lado a lado]      │ fecha de revisión    │
│ [Ahorro acumulado a 25 años]                  │                      │
│ Qué cambia más el resultado: …                │                      │
└───────────────────────────────────────────────┴──────────────────────┘
```

- **Avisos según el caso**: batería que no se amortiza dentro de su vida útil, tejado pequeño, orientación norte.
- **Descargar PDF** y **Copiar resumen** para llevarlo al instalador (sección 7, «Informe en PDF»). No hay enlaces con las respuestas en la URL:
  acabarían en la analítica.
- **Accesibilidad**: campos nativos con `fieldset` y `legend`, foco en el título de cada paso, `aria-live` solo
  en el resumen y una tabla equivalente por gráfico. Los gráficos son SVG propios, sin librerías.
- **Sin JavaScript**: se ve el método, los supuestos y un ejemplo calculado en el servidor.
- **Publicidad**: un hueco `AdSlot` bajo la herramienta, lejos de los botones; no se recarga al cambiar de paso.

## 5. Motor de cálculo

Función pura: mismas respuestas, mismos parámetros y mismos datos solares dan siempre el mismo resultado.
Energía en `double`; importes en `decimal`.

1. **Consumo anual**: los kWh indicados, o `(factura × 12 − coste fijo anual) ÷ precio de la energía`, todo con
   impuestos. Si el coste fijo supera la factura, se pide revisar el dato en vez de devolver cero.
2. **Curva de consumo**: un día de 24 horas por mes, según el perfil elegido.
3. **Producción**: tres días tipo por mes (nublado, medio y soleado) para la provincia, orientación e inclinación, por los kWp y las sombras.
4. **Balance horario**: autoconsumo = mínimo de producción y consumo. La batería carga con lo que sobra y
   descarga después, con límites de capacidad útil, potencia y rendimiento.
5. **Liquidación mensual**:
   `ahorro = autoconsumo × precio + mín(excedentes × pago, energía de red × precio)`.
   Se usa un precio medio único, sin tramos horarios. El resultado nunca deja negativo el término de energía y no reduce la parte fija.
6. **Inversión**: coste por tramo de potencia, batería aparte y ayudas vigentes solo si el visitante marca que
   cumple los requisitos.
7. **Flujo a 25 años**: degradación de las placas, mantenimiento, cambio de inversor y de batería. El precio de
   la luz se mantiene constante en el escenario central.
8. **Tamaño**: se prueban todas las potencias hasta el límite del tejado y se propone la de mayor beneficio
   neto, sin producir más de lo que se consume al año. El visitante puede cambiarla.
9. **Escenarios**: prudente, central y favorable varían a la vez producción, precio y coste. La página muestra
   el rango, redondeado a decenas de euros y medios años.
10. **Qué pesa más**: con la misma instalación y en el caso central, cada dato se mueve un 20 % a peor y a mejor,
    de uno en uno, y se ordenan por su efecto en el beneficio a 25 años.
11. **Precio límite de la batería**: el beneficio baja una vez y la parte del cambio por cada euro que sube la
    batería, así que el precio con el que empata con no ponerla se despeja directamente.

**Precisión comprobada**: un solo día tipo por mes esconde los nublados e infla el ahorro hasta un 12 % en Bilbao.
Con tres, la desviación máxima frente a la serie horaria de 2019 a 2023 fue del 4,3 % (ensayo del 10-12-2026 en
Madrid y Bilbao, con curvas de consumo de prueba). El límite aceptado es el 5 % y lo vigila una prueba.

## 6. Datos

### 6.1 Producción solar
- **PVGIS 5.3**, del Centro Común de Investigación de la Comisión Europea. Su API [no admite llamadas desde el
  navegador y limita a 30 por segundo](https://joint-research-centre.ec.europa.eu/photovoltaic-geographical-information-system-pvgis/getting-started-pvgis/api-non-interactive-service_en).
- Una herramienta en `tools/solar/` descarga **una vez** los datos de las 50 capitales de provincia, Ceuta y
  Melilla, con las combinaciones de orientación e inclinación, y genera un archivo versionado. **La web no llama
  a PVGIS al atender visitas**: no puede caerse por su culpa.
- El total mensual sale de `PVcalc` y la forma del día de `seriescalc`, convertida de UTC a hora local
  (Canarias, con la suya).
- Se cita la fuente. El [aviso legal de la Comisión](https://commission.europa.eu/legal-notice_en) permite
  reutilizar con atribución (CC BY 4.0, salvo indicación contraria). Las condiciones de PVGIS, comprobadas el 10-12-2026, permiten el uso
  comercial con atribución visible junto a los resultados (`tools/solar/README.md`).

### 6.2 Precios, ayudas y normativa
Cada parámetro lleva **valor, unidad, si incluye IVA, fuente, fecha de revisión, persona que lo revisó y
vigencia**. En la primera versión viven en un JSON del repositorio: cambiarlos exige un PR, que ya pide
aprobación humana. Desde la entrega 3 (ADR-013), el JSON es la versión de partida: las cifras se cambian en
`/admin/calculadora`, un agente puede proponerlas por MCP y solo una persona las aprueba y las firma.

| Parámetro | Punto de partida | Qué debe revisar una persona |
|---|---|---|
| Energía, excedentes y potencia | 0,20 y 0,06 €/kWh de la maqueta | Precio actual, IVA e impuesto eléctrico; la rebaja del RDL 7/2026 vencía el 30-06-2026 y el texto se ha modificado después |
| Instalación | 1,30 €/W de la maqueta; las fuentes comerciales dan de 1.000 a 1.500 €/kWp | Informes originales de APPA y UNEF |
| Batería | 4.000 € por 5 kWh, de la maqueta | No se ha encontrado una fuente oficial de precio |
| Compensación | Límite económico mensual | Artículo 14 del [RD 244/2019](https://www.boe.es/buscar/act.php?id=BOE-A-2019-5089), leído solo en resumen |
| Deducción del IRPF | 10 % general, 20 % en edificios residenciales, base de 5.000 €, instalaciones acabadas en 2026 | [RDL 7/2026](https://www.boe.es/eli/es/rdl/2026/03/20/7/con), leído en resumen; comprobar requisitos y prórrogas |
| Curvas de consumo | Perfil 2.0TD del operador del sistema | Localizar el archivo oficial y su licencia |

**Vigencia**: una ayuda deja de aplicarse sola al pasar su fecha. La deducción del IRPF, tal como la hemos
leído, acaba el 31 de diciembre de 2026: lo prudente es publicar **sin ayudas en el resultado central** y
explicarlas aparte. El IBI y otras ayudas municipales se enlazan, no se calculan.

## 7. Arquitectura

| Capa | Piezas |
|---|---|
| `Domain/Solar` | `SolarEstimator`, `HourlyBalance`, `Battery`, `MonthlySettlement`, `CashFlow`, objetos de valor con sus límites |
| `Application/Solar` | `EstimateSolarSavingsQuery` y `GetSolarCalculatorPageQuery` con sus handlers y `Result`; `GenerateSolarReportQuery`; puertos `ISolarProductionCatalog`, `ISolarParametersSource` e `ISolarReportRenderer` |
| `Infrastructure/Solar` | Lectura de los dos JSON incrustados, validados en las pruebas y al leerlos; generador del PDF |
| `paginaWeb` | `CalculadoraController`, vista y parciales, estilos con los tokens actuales |
| `paginaWeb/Scripts/calculadora` | TypeScript: `api` (petición, cancelación y errores), `state` (pasos y respuestas), `location` (permiso y localidad más cercana), `charts` (SVG) y `main` |

- `GET /calculadora-solar`: página con caché de salida (`PaginaPublica`).
- `POST /calculadora-solar/estimacion`: JSON de entrada y salida, sin estado ni cookies; no escribe nada, así que
  no lleva antiforgery. Validación de rangos, cuerpo limitado y política de límite de peticiones propia por IP.
  Los errores usan `ProblemDetails`. El texto de los importes lo formatea el servidor en `es-ES`.
- **Contrato**: los tipos de entrada y salida se escriben en `Scripts/calculadora/contract.ts`. Una prueba de
  integración compara la respuesta real con un ejemplo JSON versionado, y `check:js` comprueba ese ejemplo contra los tipos:
  si C# y TypeScript se separan, falla.
- `POST /calculadora-solar/informe`: recibe las mismas respuestas y devuelve el PDF.
- La lista de localidades y sus coordenadas sale de `ISolarProductionCatalog` y viaja en la propia página: no se
  copia en TypeScript. La búsqueda de la más cercana no es una fórmula de energía, así que cumple la regla de la
  sección 3.
- La ubicación exige HTTPS. Hoy el código no define `Permissions-Policy`; si se añade, debe permitir
  `geolocation=(self)`.
- El controlador se añade a la lista vigilada por `VistasPublicasTests`.
- Tres ADR, con el siguiente número libre: motor en el dominio con datos incrustados, parámetros con vigencia y
  biblioteca de PDF.
- **Interruptor** `SolarCalculator:Enabled`, apagado por defecto: sin él la página responde 404 y no aparece en
  menú ni sitemap. Se enciende cuando alguien firma las cifras.

### Informe en PDF
Un documento A4 de dos páginas (tres al comparar baterías) que el visitante descarga desde el resultado, sin registro ni correo.

- **Contenido**: respuestas, instalación propuesta, ahorro e inversión en rango, gráfico mensual, flujo a 25 años,
  supuestos con fuente y fecha, preguntas para el instalador y el aviso de que no es un presupuesto. Lleva la
  fecha de emisión, la versión de los parámetros y la dirección de la página.
- **El servidor recalcula**: el navegador envía respuestas, nunca cifras. Así nadie puede fabricar un informe con
  la marca del portal y números inventados. El presupuesto recibido aparece como «dato aportado por ti».
- **Sin textos libres ni nombre**: el informe no contiene datos personales.
- **No se guarda**: se genera en memoria y se envía con `Cache-Control: no-store`. No usa R2 ni MongoDB.
- **Coste acotado**: límite por IP más estricto que el de la estimación.
- El botón muestra que se está preparando y, si falla, conserva el resultado y permite reintentar.

| Opción | A favor | En contra |
|---|---|---|
| **PDFsharp 6.2.4** (recomendada) | [Última versión MIT](https://www.nuget.org/packages/PDFsharp/6.2.4); genera PDF accesible y funciona en Linux sin navegador | Se maqueta a mano; desde la 6.5.0 la licencia es [AGPL o comercial](https://docs.pdfsharp.net/General/License/License.html) |
| MigraDoc 6.2.4 | MIT; maqueta solo | No genera PDF accesible (probado el 10-12-2026) |
| QuestPDF | Maquetación más cómoda | [Gratis solo por debajo de 1 M USD de ingresos anuales](https://questpdf.com/license/community.html) |
| Chromium en el servidor | Reutiliza el HTML | Mucho peso y memoria en el contenedor |
| Imprimir desde el navegador | Sin código de servidor | Resultado distinto en cada móvil |

Las fuentes se incrustan en el ensamblado, con una licencia que permita redistribuirlas, porque el contenedor no
trae las de Windows. El PDF va etiquetado para lectores de pantalla, pero no se anuncia como PDF/UA sin validarlo: **la
página web sigue siendo la versión de referencia**.

### Compilación de TypeScript
Sigue ADR-006 (esbuild y Vitest), pensado para el editor de bloques. Hoy `package.json` solo compila Tailwind.

- `pnpm run build:js` (esbuild, minificado, módulo ES), `pnpm run check:js` (`tsc --noEmit`, modo estricto) y
  `pnpm run test:js` (Vitest). esbuild no comprueba tipos: por eso `check:js` es obligatorio en CI.
- El resultado va a `paginaWeb/wwwroot/js/dist/` y **no se sube al repositorio**. Se carga solo en esta página,
  con versión en la URL.
- Cambian `paginaWeb.csproj` (compilar antes de `Build`, con su propio `SkipScripts`), el flujo de GitHub Actions
  (comprobar, probar y compilar) y la etapa `frontend` del `Dockerfile`, que debe copiar `Scripts/` y pasar `dist/`
  a la etapa de .NET como ya hace con el CSS. Sin esto último, la página funcionaría en local y no en producción.
- Solo hay dependencias de desarrollo: el visitante descarga JavaScript normal, sin librerías.
- Los scripts actuales de `wwwroot/js` no se migran en este plan.

## 8. SEO, privacidad y confianza

- Canonical propia, migas de pan y JSON-LD `WebPage` con los constructores actuales; entrada en
  `sitemaps/paginas.xml` con la fecha de revisión de los parámetros.
- Textos propios en la página: cómo se calcula, ejemplo resuelto, límites y fuentes. Autoría y fecha visibles.
- El enlace en el menú cambia todas las instantáneas HTML: va en un commit propio y se explica en el PR.
- Las respuestas no se guardan, no van en la URL y no se registran en logs. Si se mide el uso, solo eventos sin
  valores («calculadora completada») y con consentimiento.
- La política de privacidad explica el botón «Usar mi ubicación» antes de publicarlo. El texto lo revisa una persona.
- Texto fijo junto al resultado: es una estimación, no un presupuesto ni asesoramiento financiero.

## 9. Entregas

Cada una es un cambio de OpenSpec con su PR.

| Entrega | Contenido | Tamaño | Terminada cuando |
|---|---|---|---|
| **1. Motor y datos** | Herramienta PVGIS, parámetros, dominio, caso de uso y pruebas. Sin nada visible | M | Los casos de referencia y la comparación con 8.760 horas pasan |
| **2a. Base de TypeScript** | esbuild, `tsc` y Vitest en local, CI y Docker, con un módulo mínimo. Sin nada visible | S | La imagen de Docker contiene el módulo compilado y el CI falla con un error de tipos |
| **2b. Página pública** | Vista, interfaz en TypeScript, ubicación opcional, gráficos, endpoint, SEO y enlace en el menú, tras el interruptor | M | Funciona en móvil y teclado. Se integra apagada; para encenderla, una persona debe firmar cifras y textos |
| **2c. Informe en PDF** | Caso de uso, generador, fuentes, endpoint y botón de descarga | S–M | El PDF coincide con la pantalla, se genera en el contenedor Linux y se lee bien en móvil e impreso |
| **3. Admin de parámetros** | Pantalla Blazor con historial, aviso de vigencia próxima y auditoría; propuestas por MCP con firma humana (`calculadora-cifras-mcp`, ADR-013) | S–M | Se cambia un precio sin desplegar |
| **4. Bloque para artículos** | Bloque «calculadora» en versión corta: factura y provincia, con enlace a la completa | S–M | Se inserta desde el editor y no mueve el contenido |
| **5. Ampliaciones** | «¿Me compensa una batería?», «Compara dos presupuestos» y herramienta MCP `solar_estimate` | S cada una | Reutilizan el motor sin duplicar fórmulas |
| **6. Mejoras de la revisión** | Retraso de la amortización explicado, «qué pesa más», batería del visitante con su precio límite, valoración del presupuesto, ayudas solo cuando sirven y aviso del piso (`calculadora-solar-mejoras`) | S–M | Las frases salen en la página y en el PDF, que sigue en dos páginas |

La 1, la 2a y la 2b forman la primera versión útil; la 2c se añade justo después, sin retrasarla. La 2a puede ir en paralelo con la 1 y la aprovecha el editor
de bloques de la fase 7: se acuerda con esa rama para no montar dos compilaciones.

La 3 y la 4 tocan el admin, donde sigue en marcha la fase 7 (hoy, `feature/fase-7-autores`): se coordinan con ella.

### Tareas de la entrega 1
El detalle y el estado están en `openspec/changes/calculadora-solar-motor/tasks.md`. En resumen:

1. Cambio `calculadora-solar-motor` con escenarios y lista cerrada de archivos.
2. Prueba y código de consumo, balance horario, batería, liquidación mensual y flujo de caja, en ese orden.
3. Herramienta PVGIS y archivo de datos, con comprobación de las 52 localidades.
4. Archivo de parámetros con vigencias y validación al leerlo.
5. Caso de uso, comparación de tamaños y escenarios.
6. Simulación hora a hora solo para pruebas, con un 5 % de desviación máxima.
7. ADR y ficha de cifras para la revisión editorial.

## 10. Pruebas y riesgos

**Pruebas**
- *Reglas*: la energía cuadra cada hora; la batería nunca da más de lo que recibió; la compensación nunca supera
  la energía de red del mes; sin placas no hay ahorro; una ayuda caducada no se aplica.
- *Referencia*: producción anual a ±1 % de PVGIS y cuatro hogares resueltos aparte con un cálculo exacto (`tests/Solar.Tests/Precision/hogares.py`).
- *Integración*: página, endpoint, límites, interruptor apagado, sitemap e instantánea nueva.
- *PDF*: mismas cifras que la estimación, tildes y símbolo `€` correctos, importes en `es-ES`, dos páginas, rechazo
  de respuestas inválidas y generación dentro de la imagen de Docker.
- *Interfaz (Vitest)*: pasos, cancelación de peticiones y errores del servidor.
- *Ubicación*: permiso concedido, denegado y agotado; Canarias, Ceuta, Melilla y fuera de España; ninguna petición
  contiene coordenadas.
- *Navegador*: escritorio y 390 px, teclado, sin JavaScript y con el servidor sin responder.
- *Objetivos*: respuesta del endpoint por debajo de 100 ms en el servidor y menos de 20 KB de JavaScript
  comprimido.

| Riesgo | Mitigación |
|---|---|
| Cifras desactualizadas (contenido YMYL) | Vigencia por parámetro, revisión trimestral y fecha visible |
| Falsa precisión | Rango, redondeo y explicación de qué pesa más |
| La capital no representa a toda la provincia | Se avisa en el resultado. Calcular para el punto exacto queda fuera: exigiría enviar las coordenadas |
| La ubicación elige mal la provincia | Confirmación visible y cambio en un toque |
| Autoconsumo colectivo simplificado | El piso se presenta como aproximación con su parte de la instalación |
| Fórmulas duplicadas en la interfaz | Regla de la sección 3, revisada en cada PR |
| Abuso de los endpoints | Límite por IP, rangos cerrados, cálculo acotado |
| El PDF circula con cifras antiguas | Fecha de emisión y versión de parámetros en cada página |
| Choque con otras ramas | Código en carpetas nuevas; los archivos compartidos, en commits pequeños |

**Cómo se mide**: porcentaje de visitas que llegan al resultado, clics a artículos relacionados y posición en
búsquedas de «calculadora placas solares», revisados a los 90 días.

## 11. Decisiones

| # | Pregunta | Decisión o recomendación |
|---|---|---|
| C1 | ¿Qué enfoque? | **Decidida el 10-12-2026**: B, motor en C# e interfaz en TypeScript; Rust descartado |
| C2 | ¿Primera versión? | Entregas 1, 2a y 2b; la 2c (PDF) justo después y luego el resto |
| C3 | ¿Quién revisa y firma las cifras? | Una persona con nombre visible en la página; **sin ella no se publica** |
| C4 | ¿Ayudas en el resultado? | Fuera del resultado central; opcionales y con vigencia |
| C5 | ¿Captar contactos para instaladores? | No: cambia el modelo de ingresos y las obligaciones de RGPD |
| C6 | ¿URL? | `/calculadora-solar`, definitiva desde el primer día |
| C7 | ¿Biblioteca de PDF? | PDFsharp 6.2.4, por licencia y accesibilidad; sin MigraDoc ni versiones posteriores |
| C8 | ¿Cómo se sabe la provincia? | **Decidida el 10-12-2026**: lista y botón opcional «Usar mi ubicación»; por IP, no |
