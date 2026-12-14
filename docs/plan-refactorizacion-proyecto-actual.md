# Plan de refactorización del proyecto actual

> Estado: **Validado, revisión 2**
> Fecha: 9 de diciembre de 2026
>
> **Decisiones validadas por el usuario** (detalle en la sección 15.3):
> D1 renombrar `Domine` → `Domain` y `Aplication` → `Application` · D2 admin en Blazor pantalla a pantalla ·
> D3 editor de bloques actual modularizado en TypeScript · D4 Hangfire.Mongo para las colas del worker ·
> D5 publicidad (fase 4) antes que el worker (fase 5) · D6 base de datos de desarrollo separada.
>
> **Alcance**: el proyecto tal como está hoy, un solo despliegue (`paginaWeb` con su área `Admin`) y un
> solo sitio (`unautonomo.com`), en .NET con MVC, Razor y Blazor.
>
> **Fuera de alcance**: el CMS como API externa, el multi-sitio y los clientes en otras tecnologías.
> Están en [`plan-futuro-cms-api.md`](plan-futuro-cms-api.md). Este plan **prepara el terreno** para
> ese paso sin adelantarlo (sección 13).
>
> **Reglas para todas las fases**
> 1. Cada fase deja producción funcionando y se puede desplegar sola.
> 2. Mismas URL y mismo HTML visible para Google, salvo las mejoras de UX planificadas. Lo comprueban
>    pruebas de instantánea antes de cada despliegue (fase 0).
> 3. Primero la red de seguridad (pruebas), después mover código.
> 4. Cada fase es un cambio de OpenSpec (`openspec/changes/<id>`) con su ADR cuando hay una decisión.

---

## Índice

1. [Diagnóstico medido](#1-diagnóstico-medido)
2. [Arquitectura objetivo](#2-arquitectura-objetivo)
3. [Patrones de diseño](#3-patrones-de-diseño)
4. [Capa de vistas del sitio público](#4-capa-de-vistas-del-sitio-público)
5. [Panel de administración y CMS enriquecido](#5-panel-de-administración-y-cms-enriquecido)
6. [Worker y automatización desacoplados](#6-worker-y-automatización-desacoplados)
7. [Gestor de publicidad y scripts autorizados](#7-gestor-de-publicidad-y-scripts-autorizados)
8. [UI y UX del sitio público](#8-ui-y-ux-del-sitio-público)
9. [Rendimiento, operación y seguridad](#9-rendimiento-operación-y-seguridad)
10. [Servidor MCP](#10-servidor-mcp)
11. [Pruebas](#11-pruebas)
12. [Kit de agentes (sobre una copia)](#12-kit-de-agentes-sobre-una-copia)
13. [Relación con el plan futuro](#13-relación-con-el-plan-futuro)
14. [Hoja de ruta por fases](#14-hoja-de-ruta-por-fases)
15. [ADR, riesgos y decisiones validadas](#15-adr-riesgos-y-decisiones-validadas)

---

## 1. Diagnóstico medido

### 1.1 Lo que ya está bien y se conserva

- Proyectos separados por capa (`Domine`, `Aplication`, `Infrastructure`, `paginaWeb`) con la dirección
  de dependencias correcta y un dominio sin MongoDB.
- Puertos en `Aplication/Interfaces` y adaptadores intercambiables (S3, R2 o disco; IA compatible con OpenAI).
- Contenido en bloques JSON polimórficos (11 tipos: párrafo, título, imagen, listas, cita, aviso, código,
  tabla, separador, documento…), con saneado y `SchemaVersion`.
- `Article` ya tiene estados (Borrador, Programado, Publicado…) y algunas validaciones.
- 287 pruebas en 4 proyectos y CI que compila, prueba y despliega desde `main`.

### 1.2 Problemas, con su medida

| # | Problema | Medida en el código | Fase |
|---|---|---|---|
| P1 | **Controladores gordos** | `ArticulosController.cs`: 1.030 líneas, 14 acciones y 10 dependencias (CRUD, IA, enlaces, subida de imágenes). Le siguen `ImagenesController` (343) y `CategoriasController` (340). | 2 |
| P2 | **La web usa infraestructura directamente** | 9 archivos de `paginaWeb` importan `Infrastructure.*`; `ImageService` (clase concreta) se usa desde controladores públicos y del admin. | 1 |
| P3 | **Raíz de composición monolítica** | `Program.cs`: 249 líneas con todos los registros a mano. | 1 |
| P4 | **`Aplication` atada a ASP.NET** | `FrameworkReference Microsoft.AspNetCore.App` solo para usar `IMemoryCache` en 2 servicios. | 1 |
| P5 | **Dominio con setters públicos** | `Article` 27 propiedades con `set` público; `AutomationSettings` 44; `AutomationRun` 28. Autor copiado dentro de cada artículo. | 2 |
| P6 | **Servicio «dios» de automatización** | `ArticleAutomationService`: 779 líneas que descubren temas, generan, corrigen, comprueban enlaces y guardan. | 5 |
| P7 | **Worker dentro del proceso web** | `BackgroundService` + `AutomationCoordinator` y `CmsChangeBus` en memoria: un despliegue corta la automatización y el tiempo real, y la IA compite con las visitas. | 5 |
| P8 | **Servicios inyectados en vistas** | `_Layout.cshtml` inyecta `IPageService`, `ICategoryService` e `ISiteSettingsService`; `Articulo.cshtml` también; 5 parciales de bloques inyectan el saneador. | 3 |
| P9 | **Vistas y modelos grandes** | `Articulo.cshtml` 338 líneas, `_Layout.cshtml` 320, `Index.cshtml` 245; `HomeViewModels.cs` 439 líneas con muchos modelos. | 3 |
| P10 | **Colores escritos a mano** | ≈ 370 clases con hexadecimal en las vistas: `[#00509D]` 130, `[#00296B]` 121, `[#FDC500]` 64, `[#003F88]` 26… | 6 |
| P11 | **CSS concentrado** | 6.748 líneas; `home.css` 1.805, `editor.css` 1.585, `article-prose.css` 1.259; más un `tokens-compat.css` de transición. | 6 |
| P12 | **Tres modelos de interfaz en el admin** | 36 vistas MVC (6.927 líneas; `_ImageManagerModal` 805, `_ArticleFormScripts` 723), 10 componentes Blazor y JavaScript con jQuery (`content-blocks-editor.js` 3.108 líneas). | 7 |
| P13 | **Publicidad y etiquetas fijas en el código** | GTM `GTM-PMSZK9SR` y AdSense `ca-pub-…` escritos en `_Layout.cshtml`; `ads.txt` estático en `wwwroot`. | 4 |
| P14 | **Sin caché de páginas públicas** | Solo el menú y los ajustes usan `IMemoryCache`; cada visita consulta MongoDB. | 3 |
| P15 | **Operación frágil** | Sin *health checks*, sin CSP, sin monitor de disponibilidad; los despliegues tienen corte (AdSense vio el sitio caído). | 0 |
| P16 | **Desarrollo contra la base de datos de producción** | El entorno local lee la base de Atlas de producción. Un error en local puede modificar contenido real. | 0 |

---

## 2. Arquitectura objetivo

**Monolito modular con arquitectura limpia (hexagonal).** Un repositorio y una solución, dos procesos
(web y worker), sin separar todavía el CMS en una API.

### 2.1 Vista general

```mermaid
flowchart LR
    subgraph Entrada["Adaptadores de entrada"]
        WEB[paginaWeb<br/>sitio público MVC + Razor]
        ADM[Área Admin<br/>Blazor + MVC en transición]
        MCP[/mcp/]
        WRK[Worker<br/>proceso aparte]
    end
    subgraph Nucleo["Núcleo"]
        APP[Application<br/>casos de uso por módulo + puertos]
        DOM[Domain<br/>entidades, value objects, eventos]
    end
    subgraph Salida["Adaptadores de salida"]
        INF[Infrastructure<br/>MongoDB, R2/S3, IA, Serper, Magick.NET, outbox]
    end
    WEB & ADM & MCP & WRK --> APP
    APP --> DOM
    INF -. implementa puertos .-> APP
    INF --> DB[(MongoDB Atlas)]
    INF --> R2[(R2 / S3)]
```

### 2.2 Estructura de la solución

```text
Domain/            (antes Domine)     Entidades con comportamiento, value objects, eventos de dominio
Application/       (antes Aplication) Casos de uso por módulo, puertos, DTOs, decoradores
  Articles/  Categories/  Pages/  Media/  Documents/  Comments/
  Automation/  Settings/  Ads/ (nuevo)  Seo/
Infrastructure/                       MongoDB, almacenamiento, IA, Serper, imágenes, outbox, bloqueos
paginaWeb/                            Sitio público + área Admin + /mcp (solo adaptadores de entrada)
Worker/            (nuevo)            Worker Service: automatización, medios, programados, outbox
tests/
  Architecture.Tests/ (nuevo)         Reglas de dependencia
  Web.IntegrationTests/ (nuevo)       Rutas públicas, instantáneas HTML, SEO
  ... (los 4 proyectos actuales)
```

El renombrado `Domine` → `Domain` y `Aplication` → `Application` (proyectos, carpetas y espacios de
nombres) se hace en **un único commit puramente mecánico** al inicio de la fase 1, sin ningún otro
cambio, para que sea fácil de revisar y de integrar en otras ramas (decisión D1).

### 2.3 Reglas de dependencia (comprobadas en CI con NetArchTest)

1. `Domain` no depende de ningún paquete de terceros.
2. `Application` depende solo de `Domain` y de `Microsoft.Extensions.*.Abstractions`; nada de ASP.NET
   ni de MongoDB.
3. `paginaWeb` y `Worker` no usan tipos de `Infrastructure` salvo en su raíz de composición.
4. Controladores, componentes Blazor y herramientas MCP **solo llaman a casos de uso**, nunca a
   repositorios.
5. Las vistas Razor no inyectan servicios (`@inject` solo para configuración y utilidades de vista).

### 2.4 Raíz de composición

`Program.cs` queda en unas pocas líneas gracias a métodos de extensión por capa y módulo:
`AddDomainEvents()`, `AddApplication()`, `AddInfrastructure(config)`, `AddPublicSite()`, `AddAdmin()`,
`AddMcp()`. El `Worker` reutiliza `AddApplication()` y `AddInfrastructure()`.

---

## 3. Patrones de diseño

| Patrón | Dónde se aplica | Qué resuelve |
|---|---|---|
| **Caso de uso (Command / Query)** | Un *handler* por operación: `CreateDraft`, `PublishArticle`, `GetArticlePage`, `ModerateComment`… | Controladores finos (P1); la misma lógica sirve al admin, al MCP y al worker. |
| **Dispatcher propio** | Interfaz `ICommandHandler<T>` / `IQueryHandler<T,R>` resuelta por DI | Sin dependencia de MediatR (pasó a licencia comercial en 2025). |
| **Decorator** (Scrutor) | Validación, autorización, auditoría, *logging* y caché alrededor de los *handlers* | Aspectos transversales sin tocar cada caso de uso. |
| **Result** | Retorno de los casos de uso (`Result<T>` con error tipado) | Errores de negocio sin excepciones; el controlador decide vista, 404 o mensaje. |
| **Entidad rica + State** | `Article.EnviarARevision()`, `Publicar()`, `Programar(fecha)`, `Archivar()`; transiciones válidas en el dominio | Corrige P5; impide publicar artículos de IA sin revisión. |
| **Value Object** | `Slug`, `MetaSeo`, `PublisherId`, `GtmContainerId`, `UrlPermitida` | Validación en un solo sitio (formatos de AdSense y GTM incluidos). |
| **Eventos de dominio + Outbox** | `ArticlePublished`, `ArticleUpdated`, `SettingsChanged`… guardados en MongoDB y despachados por el worker | Invalidación de caché, sitemap, IndexNow y tiempo real sin acoplar módulos (P7). |
| **Pipeline / Chain of Responsibility** | Automatización: descubrir → filtrar duplicados → generar → corregir → comprobar enlaces → validar → guardar borrador | Divide `ArticleAutomationService` (P6); cada paso se prueba y reintenta por separado. |
| **Strategy + Factory** | Proveedor de IA, almacenamiento y descubrimiento de temas (ya existe; se formaliza) | Cambiar de proveedor por configuración. |
| **Cache-Aside con invalidación por eventos** | Consultas públicas y *output cache* con etiquetas | Menos carga en MongoDB (P14) sin contenido viejo. |
| **Facade de lectura pública** | `IPublicContentReader`: lo único que usan los controladores públicos | Es la costura por donde pasará el CMS como API en el plan futuro (sección 13). |
| **Options validadas** | `ValidateDataAnnotations().ValidateOnStart()` en todas las opciones | Errores de configuración al arrancar, no en producción. |

---

## 4. Capa de vistas del sitio público

### 4.1 Controladores finos

- Cada acción llama a **una** consulta de página (`GetHomePage`, `GetArticlePage`, `GetCategoryPage`…)
  que devuelve todo lo que la vista necesita, y solo decide entre `View`, `NotFound` o `Redirect`.
- Se acaban las llamadas encadenadas a varios servicios por acción (hoy `HomeController` usa 6 servicios).
- `HomeViewModels.cs` (439 líneas) se divide en un archivo por modelo y por funcionalidad.

### 4.2 Taxonomía de componentes

| Tipo | Cuándo se usa | Ejemplos |
|---|---|---|
| **View Component** | Pieza con datos propios | Navbar, pie (secciones y páginas), más leídos, recomendados, banner de cookies, unidad de anuncio |
| **Tag Helper** | Marcado con lógica, sin datos propios | `<responsive-image>` (variantes y `srcset`), `<seo-head>`, `<json-ld>`, `<breadcrumbs>`, `<ad-slot>`, `<safe-html>` (saneado) |
| **Partial** | Solo marcado | Tarjetas de artículo, bloques de contenido, botones de compartir |

- Se elimina `@inject` de servicios en `_Layout.cshtml`, `Articulo.cshtml` y los 5 parciales de bloques
  (P8). El saneado al pintar pasa a `<safe-html>`.
- `_Layout.cshtml` se divide en `_Head` (SEO y metadatos), `_Tags` (consentimiento, GTM y AdSense desde
  configuración, sección 7), cabecera, pie y banner de cookies.
- **Catálogo de componentes** en `/dev/componentes`, solo en desarrollo, con cada componente en sus
  variantes. Sirve de referencia y de base para las pruebas visuales.
- **Aplicado en la fase 3**: View Components `Navbar`, `SiteFooter` y `SiteStructuredData`; Tag Helpers
  `<json-ld>` y `<safe-html>`; parciales `_Head`, `_ConsentTags`, `_AdSenseTag`, `_WhatsAppFloat` y
  `_CookieConsent`. AdSense va en su propio parcial y no en `_Tags` porque está después de la sección
  `Styles`, que solo el layout puede pintar. Los cortes siguen los prototipos de
  `docs/prototipos/rediseno-vistas/` (cabecera, pie, portada, categoría y artículo).

### 4.3 Estilos

- **Tokens de diseño** en el `@theme` de Tailwind v4, con la paleta de la maqueta (fase 6): `brand-ink` (#000E24),
  `brand-950` (#001933), `brand-900` (#003566), `brand-700` (#00427F), `brand-500` (#004F99), `brand-300`
  (#1565C0), `brand-100` (#CCE6FF), `brand-50` (#E5F3FF), `accent` (#FFC300), `accent-light` (#FFD500) y
  `accent-ink` (#664E00, texto secundario sobre amarillo).
- Sustitución de las ≈ 370 clases con hexadecimal por tokens mediante un script de reemplazo revisado,
  con comparación visual antes y después (P10).
- División de `home.css`, `editor.css` y `article-prose.css` por componente; retirada de
  `tokens-compat.css` al terminar (P11).

---

## 5. Panel de administración y CMS enriquecido

### 5.1 Un solo modelo de interfaz

- **Blazor (Interactive Server)** para todas las pantallas nuevas y las que se reescriban (decisión D2):
  ya hay 10 componentes, autenticación revalidada y tiempo real funcionando. Al terminar la migración el
  admin no tendrá vistas MVC.
- Migración pantalla a pantalla, empezando por las de más dolor: formulario de artículo
  (`_ArticleFormScripts` 723 líneas), gestor de imágenes (`_ImageManagerModal` 805),
  configuración de automatización (628).
- Retirada de jQuery al terminar cada pantalla.
- **Editor de bloques** (decisión D3): el editor actual, `content-blocks-editor.js` (3.108 líneas), se
  divide en módulos ES escritos en **TypeScript** (compilados con esbuild desde el `pnpm` que ya se usa
  para Tailwind) y probados con Vitest. Conserva el formato JSON de los bloques y todas sus funciones;
  se descarta adoptar Editor.js.
  - Un módulo por tipo de bloque, más el núcleo (estado, orden, arrastrar y soltar, serialización) y
    la barra de herramientas.
  - Tipos de TypeScript generados a partir de los bloques del dominio para que editor y servidor no se
    desincronicen.

### 5.2 Funciones para un CMS «muy enriquecido»

| Área | Funciones |
|---|---|
| **Flujo editorial** | Borrador → En revisión → Programado → Publicado → Archivado; revisión obligatoria para artículos de IA; comentarios internos del revisor |
| **Historial** | Versiones de cada artículo y página, comparación y restauración |
| **Edición** | Autoguardado, vista previa en la web real con token temporal, programación, plantillas de artículo, bloques reutilizables |
| **Bloques nuevos** | FAQ (con datos estructurados `FAQPage`), índice de contenidos, comparativa, llamada a la acción, vídeo de YouTube sin cookies, galería, cita con fuente, **calculadora** (ahorro, amortización, baterías), **anuncio** (sección 7) |
| **SEO** | Vista previa del resultado en Google, comprobaciones de título, descripción, `alt` y enlaces internos; sugerencias de enlaces internos; aviso de contenido desactualizado |
| **Redirecciones** | Gestor de redirecciones 301, con alta automática al cambiar un slug |
| **Autores** | Autor como entidad (biografía, credenciales, redes, foto) y página pública de autor (E-E-A-T) |
| **Medios** | Búsqueda, etiquetas, punto focal, `alt` obligatorio, «dónde se usa», acciones masivas |
| **Usuarios** | Roles (administrador, editor, autor, revisor) y registro de auditoría |
| **Panel de inicio** | Salud del contenido (sin imagen, sin `alt`, enlaces rotos, desactualizado), cola de automatización, comentarios pendientes |

---

## 6. Worker y automatización desacoplados

- **Nuevo proyecto `Worker`** (Worker Service), en la misma solución y desplegado como un contenedor más
  en Dokploy. Usa los mismos casos de uso que la web.
- **Hangfire con `Hangfire.Mongo`** (decisión D4) para colas, reintentos, trabajos recurrentes y un
  panel de trabajos dentro del admin, sin infraestructura nueva: usa el mismo MongoDB Atlas. Colas:
  - `automation`: pipeline de generación de artículos (sección 3).
  - `media`: variantes de imagen con Magick.NET, fuera de la petición del editor.
  - `publishing`: artículos programados, sitemap e IndexNow.
  - `outbox`: despacho de eventos de dominio (invalidación de caché, tiempo real).
  - `maintenance`: comprobación periódica de enlaces rotos.
- El `AutomationCoordinator` en memoria se sustituye por un **bloqueo distribuido** en MongoDB.
- El `CmsChangeBus` en memoria se sustituye por el **outbox**: el worker escribe eventos y la web los lee
  (con *change streams* de Atlas) para refrescar el admin en tiempo real.
- **Interruptor de transición** `Worker:Mode = InProcess | External`: si el worker externo falla, se
  vuelve al modo actual cambiando la configuración.

---

## 7. Gestor de publicidad y scripts autorizados

**Requisito**: poder introducir desde el admin el código de publicidad y los scripts de Google
autorizados, sin tocar código y sin permitir scripts arbitrarios.

### 7.1 Qué se configura (nueva sección «Publicidad y scripts» en Ajustes)

| Elemento | Campos | Qué genera la web |
|---|---|---|
| **AdSense** | ID de editor (validado `pub-` + 16 dígitos), anuncios automáticos sí/no | Script en `<head>` y línea de `ads.txt` |
| **Unidades de anuncio** | Nombre, slot, formato, ubicación (cabecera, tras el párrafo N, lateral, entre tarjetas, pie), dispositivos, activa | `<ad-slot>` con espacio reservado (sin saltos de diseño) y bloque «Anuncio» en el editor |
| **Google Tag Manager / GA4** | ID de contenedor (`GTM-…`), ID de medición (`G-…`) | Fragmento estándar con Consent Mode v2 (el que ya está en producción) |
| **Consentimiento** | Mensaje RGPD de Google activo, regiones con consentimiento previo | Valores por defecto de Consent Mode y botón «Publicidad de Google» |
| **Verificaciones** | Search Console y otras etiquetas `meta` | Etiquetas en `<head>` |
| **`ads.txt`** | Líneas adicionales validadas | `ads.txt` generado desde la configuración (sustituye al archivo estático) |
| **Scripts personalizados** | URL, ubicación (`head` o final de `body`), `async` / `defer`, categoría de consentimiento | Etiqueta `<script>` solo si cumple las reglas de 7.2 |

### 7.2 Reglas de seguridad

1. **Lista de dominios permitidos**, editable solo por el administrador principal. Valores iniciales:
   `pagead2.googlesyndication.com`, `googleads.g.doubleclick.net`, `tpc.googlesyndication.com`,
   `www.googletagmanager.com`, `www.google-analytics.com`, `fundingchoicesmessages.google.com`,
   `adservice.google.com`.
2. Scripts personalizados solo como **URL `https`** de un dominio permitido; **sin HTML libre**.
3. Código en línea solo para el administrador principal, con revisión, auditoría y hash para la CSP.
4. **Content-Security-Policy** generada desde esta configuración, con *nonce* por petición.
5. Cada script con su **categoría de consentimiento**; no se carga hasta que corresponde.
6. **Historial de versiones**, vista previa e **interruptor de emergencia** que apaga toda la publicidad.

### 7.3 Migración sin riesgo

Los valores actuales (`GTM-PMSZK9SR`, `ca-pub-6449877021454477` y el `ads.txt` vigente) se cargan como
valores iniciales, y una prueba de instantánea comprueba que el `<head>` y el `ads.txt` generados son
idénticos a los de hoy antes de desplegar.

---

## 8. UI y UX del sitio público

- **Core Web Vitals**: menos familias y pesos de Google Fonts (hoy Inter de 400 a 900 y Merriweather con
  cursivas), `preload` de la imagen principal, espacio reservado para los anuncios, carga diferida.
- **Lectura**: índice de contenidos, barra de progreso, fecha de «última actualización», resumen inicial y
  FAQ con datos estructurados.
- **Confianza (E-E-A-T)**: páginas de autor, fuentes citadas al final, página de política editorial.
- **Valor propio**: calculadoras como bloques del CMS (ahorro solar, amortización, baterías). La calculadora de la maqueta
  queda en un cambio aparte, cuando una persona revise las cifras que usa.
- **Búsqueda**: resultados con resaltado, sugerencias y página sin resultados útil.
- **Accesibilidad WCAG 2.1 AA**: contraste (el amarillo `accent` nunca como texto sobre blanco), foco visible,
  enlace «saltar al contenido», etiquetas ARIA en menús y diálogos.
- **Consentimiento** coordinado con el mensaje RGPD de Google para no mostrar dos avisos en la UE. Desde el cambio
  `consentimiento-solo-google` (ADR-014) solo queda el de Google; el aviso propio está comentado.

---

## 9. Rendimiento, operación y seguridad

| Tema | Cambio |
|---|---|
| **Caché** | *Output cache* de ASP.NET Core en páginas públicas con etiquetas (`article:{id}`, `category:{id}`, `site`), invalidadas por los eventos de dominio. |
| **Despliegue sin corte** | *Health checks* (`/health/live`, `/health/ready` con MongoDB) y despliegue con comprobación de salud en Dokploy, para que AdSense no vuelva a ver el sitio caído. |
| **Disponibilidad** | Monitor externo de uptime con aviso (portada, un artículo, `ads.txt`, `robots.txt`). |
| **Observabilidad** | Logs estructurados y trazas con OpenTelemetry; correlación entre web y worker. |
| **Seguridad** | CSP con *nonce* (sección 7.2), cabeceras de seguridad, límite de peticiones en comentarios y login, secretos fuera del repositorio. |
| **Base de datos de desarrollo** (decisión D6) | Base separada (Atlas de desarrollo o MongoDB en `docker-compose`) con datos de ejemplo; el entorno local deja de apuntar a producción (P16). Una comprobación al arrancar en `Development` impide usar la cadena de conexión de producción. |

---

## 10. Servidor MCP

- **Dentro de `paginaWeb`**, en `/mcp` (Streamable HTTP), con el SDK oficial de C#
  (`ModelContextProtocol.AspNetCore`, `MapMcp()`).
- Las herramientas llaman a los **mismos casos de uso** que el admin (por eso va después de la fase 2).
- **Claves de API con ámbitos** (`content:read`, `content:write`, `automation:run`, `settings:read`),
  guardadas con hash y gestionadas desde el admin. Límite de peticiones y auditoría de cada llamada.
- Empieza **en modo lectura y borradores**: nada se publica sin pasar por la revisión del admin.
- Registro en Claude Code (la clave nunca en el repositorio):

  ```powershell
  claude mcp add --transport http unautonomo https://unautonomo.com/mcp --header "Authorization: Bearer <clave>"
  ```

| Herramienta | Tipo |
|---|---|
| `articles_search`, `articles_get`, `pages_get`, `categories_list`, `comments_list` | Lectura |
| `seo_audit_url`, `content_health`, `automation_status` | Lectura |
| `articles_create_draft`, `articles_update_draft`, `media_import_from_url` | Escritura (borradores) |
| `automation_run` | Escritura con ámbito específico |
| `ads_settings_get`, `comments_moderate` | Pendientes (ver ADR-008) |

---

## 11. Pruebas

| Tipo | Herramienta | Qué protege |
|---|---|---|
| **Arquitectura** | NetArchTest | Las reglas de la sección 2.3 (primero en modo informe, luego bloqueantes) |
| **Integración del sitio** | `WebApplicationFactory` + Testcontainers (MongoDB) | Rutas públicas: código 200, canonical, JSON-LD, sitemap, `ads.txt`, `robots.txt` |
| **Instantáneas HTML** | Verify | Que refactorizar vistas no cambie el HTML de portada, artículo, categoría, páginas e `<head>` |
| **Visuales** | Playwright | La migración a tokens de diseño y los componentes del catálogo |
| **Unitarias** | xUnit | Máquina de estados de `Article`, value objects, *handlers*, pasos del pipeline |
| **Editor** | Vitest | Módulos TypeScript del editor de bloques |

---

## 12. Kit de agentes (sobre una copia)

- El original `D:\claude-kit` **no se modifica**. Se clona conservando el historial y se adapta la copia:

  ```powershell
  git clone D:\claude-kit D:\claude-kit-unautonomo
  ```

- En la copia (rama `unautonomo`) se adapta al stack .NET:
  - **Se usan tal cual**: analista de requisitos, arquitecto, revisor, revisor de seguridad, QA, UX;
    skills de ADR, consistencia y pruebas web.
  - **Se adaptan**: implementador backend (.NET 10, MongoDB, xUnit), `nuevo-modulo` y `nuevo-caso-uso`
    (estructura de la sección 2.2), DevOps (Docker, Dokploy, GitHub Actions, Atlas, R2).
  - **Se reescriben**: implementador Angular → implementadores Razor y Blazor.
  - **Se eliminan**: los de Android.
  - **Se completa** la skill de dominio (divulgación solar, es-ES, AdSense, YMYL, estados editoriales).
- Se crea el `CLAUDE.md` del proyecto desde la plantilla del kit, con OpenSpec como flujo de
  especificación y la regla de ramas (`proyecto-en-desarrollo` → `main`).

---

## 13. Relación con el plan futuro

Nada de este plan se tira cuando llegue el CMS como API; cada pieza encaja en
[`plan-futuro-cms-api.md`](plan-futuro-cms-api.md):

| Pieza de este plan | En el plan futuro |
|---|---|
| Casos de uso en `Application` | Los usa directamente la API del CMS |
| `IPublicContentReader` (facade de lectura) | Se convierte en `ICmsDeliveryClient` con implementación HTTP |
| `Worker` separado + outbox | Pasa a `Cms.Worker`; el outbox alimenta los webhooks |
| Configuración de publicidad y scripts | Se vuelve configuración por sitio |
| View Components y Tag Helpers | Se mueven a la librería `Cms.Rendering` |
| MCP sobre casos de uso | Se traslada a `Cms.Host` |

---

## 14. Hoja de ruta por fases

Tamaños orientativos: **S** ≈ 1 semana · **M** ≈ 2–3 semanas · **L** ≈ 4–6 semanas (una persona con
apoyo de agentes).

**Estado**: fase 0 hecha (`fase-0-base-red-seguridad`). Fase 1 implementada en el cambio
`fase-1-nucleo-limpio`, pendiente de PR: resuelve P2 (la línea base `WebSinInfraestructura` queda vacía;
`IDocumentService` ya existía, así que solo hizo falta `IImageService`), P3 (`Program.cs` de 274 a 173
líneas con `AddApplication()`, `AddInfrastructure()` e `InitializeDatabaseAsync()`) y P4
(`Application` sin ASP.NET, con una prueba que lo vigila). Fase 2 implementada en local en el cambio
`fase-2-casos-de-uso-articulos` con el alcance «núcleo + artículos»: handlers con `Result` y decoradores,
`Article` con transiciones y revisión humana de lo generado con IA (queda «En revisión» con la publicación
propuesta; al aprobar se publica, se programa o se deja como borrador), outbox en MongoDB y
`ArticulosController` dividido en cuatro con las mismas URL. Quedan para una iteración posterior de la
fase 2: `Author` como entidad y los casos de uso del resto de módulos. La fase 3 está en curso en otra
sesión. Fase 5 implementada en local en el cambio `fase-5-worker-separado`: proyecto `Worker` con
Hangfire.Mongo, interruptor `Worker:Mode` (por defecto `InProcess`, como antes), bloqueo distribuido en
MongoDB en lugar de `AutomationCoordinator`, progreso de la automatización por el outbox, panel en
`/admin/trabajos` e imagen `-worker` en CI; la publicación de programados ya no depende de que la
automatización esté habilitada. Quedan para otra iteración las colas `media` y `maintenance`, sitemap e
IndexNow y llevar el despacho del outbox al worker (ver ADR-004). Fase 8 implementada en local en el cambio
`fase-8-servidor-mcp`: `/mcp` con claves con ámbitos, 12 herramientas, borradores siempre «En revisión»,
auditoría y pantalla `/admin/claves-api`; quedan fuera `ads_settings_get` (hasta la fase 4) y
`comments_moderate` (ver ADR-008). Siguiente: PR de las fases implementadas en local.

| Fase | Contenido | Tamaño | Depende de |
|---|---|---|---|
| **0. Base y red de seguridad** | Copia y adaptación del kit; `CLAUDE.md`; ADR iniciales; base de datos de desarrollo separada; *health checks*, despliegue sin corte y monitor de uptime; pruebas de integración e instantáneas HTML de las páginas públicas; pruebas de arquitectura en modo informe. | S–M | — |
| **1. Núcleo limpio** | Renombrado `Domine` → `Domain` y `Aplication` → `Application` en un commit mecánico; quitar la `FrameworkReference` de `Application`; métodos de extensión de registro; interfaces para `ImageService` y `DocumentService`; la web deja de importar `Infrastructure`; división de `HomeViewModels.cs`. | M | 0 |
| **2. Casos de uso y dominio rico** | *Handlers* + `Result` + decoradores; división de `ArticulosController` (CRUD, acciones de IA, enlaces, medios); `Article` con transiciones y revisión; `Author` como entidad; eventos de dominio + outbox. | L | 1 |
| **3. Vistas públicas por componentes** | Consultas de página y controladores finos; View Components y Tag Helpers; fuera `@inject` de servicios; `_Layout` dividido; `IPublicContentReader`; *output cache* con etiquetas; catálogo de componentes. | M | 2 |
| **4. Publicidad y scripts** | Sección del admin, value objects, `<ad-slot>` y bloque «Anuncio», `ads.txt` generado, CSP con *nonce*, historial e interruptor de emergencia. | M | 3 |
| **5. Worker separado** | Proyecto `Worker` con Hangfire.Mongo; pipeline de automatización; bloqueo distribuido; medios, programados y outbox fuera de la web; interruptor de modo. | M | 2 |
| **6. Diseño y UX pública** | Tokens de diseño y sustitución de los hexadecimales; división del CSS; Core Web Vitals; mejoras de lectura, E-E-A-T, búsqueda y accesibilidad. | M | 3 |
| **7. CMS enriquecido y admin unificado** | Pantallas pesadas a Blazor; editor de bloques en TypeScript; bloques nuevos; historial de versiones; redirecciones; autores; roles y auditoría; panel SEO; biblioteca de medios. | L | 2 (en paralelo con 4–6) |
| **8. Servidor MCP** | `/mcp` con claves con ámbitos; herramientas de lectura y borradores; auditoría. | S–M | 2 |

**Fase 3 hecha** (adelantada en paralelo con la fase 2, cambio `fase-3-vistas-publicas`, pendiente de PR): controladores públicos finos sobre consultas de página y `IPublicContentReader`; vistas públicas sin `@inject`; `_Layout` dividido en parciales y View Components; Tag Helpers `<json-ld>` y `<safe-html>`; caché de salida con etiquetas invalidada por el bus de cambios; catálogo en `/dev/componentes`; reglas de arquitectura nuevas y estrictas (vistas sin `@inject`, controladores de páginas y View Components solo con casos de uso). El HTML público no cambia. Pendiente para otras fases: `<ad-slot>` (fase 4), `<responsive-image>`, `<breadcrumbs>` y el rediseño de los prototipos (fase 6), y la invalidación de páginas y ajustes por eventos (fase 2).

**Fase 4 implementada en local** (cambio `fase-4-publicidad`, pendiente de PR): `/admin/publicidad` con AdSense, unidades, GTM, GA4, regiones, verificaciones, `ads.txt` y scripts por dominio permitido; interruptor de emergencia, vista previa e historial; CSP con nonce, que empieza desactivada. Sin cambios en el HTML público con los valores iniciales. Más estricta que la sección 7 en dos puntos: sin código en línea y con la lista de dominios en el código (ADR-007). El bloque «Anuncio» llega con la entrega 6 de la fase 7. Queda fuera `ads_settings_get`. Guía `docs/operacion/publicidad.md`.

**Fase 6, primera entrega implementada en local** (adelantada a la fase 4, cambio `fase-6-diseno-publico`, pendiente de PR): paleta en tokens y prueba que impide códigos de marca sueltos (P10); portada por secciones, listados, artículo y pie según la maqueta; «Saltar al contenido», un solo `main`, índice claro, fecha de actualización y búsqueda sin resultados con sugerencias; menos pesos de fuente. Los huecos de anuncio (`AdSlot`) tienen ya su espacio reservado, pero solo se pintan con `AdSlots:ShowReserved` (desarrollo): la fase 4 pondrá las unidades reales. Pendiente: encender la página de la calculadora solar (cambios `calculadora-solar-pagina`, `calculadora-solar-pdf` y `calculadora-solar-accesos`, implementada y apagada hasta que una persona firme las cifras; guía `docs/operacion/calculadora-solar.md`), rediseño del admin (fase 7), política editorial, resaltado de resultados y terminar la división del CSS (P11).

**Fase 7, entregas 1 a 8 implementadas en local** (pendientes de PR): usuarios, roles, cambio de contraseña y auditoría (cambio `fase-7-usuarios-y-permisos`, guía `docs/operacion/usuarios-admin.md`), redirecciones 301 con alta automática (cambio `fase-7-redirecciones-301`, guía `docs/operacion/redirecciones.md`), autores con página pública (cambio `fase-7-autores`, guía `docs/operacion/autores.md`) e historial de versiones de artículos y páginas (cambio `fase-7-historial`, guía `docs/operacion/historial-versiones.md`). Los permisos se comprueban en la capa de aplicación; una prueba de arquitectura exige que todo comando declare el suyo. Las claves de API pasan a Blazor y la línea base de arquitectura queda vacía. La entrega 5 pasa el editor de bloques a módulos TypeScript sin cambiar su aspecto ni el JSON (cambio `fase-7-editor-typescript`, guía `docs/operacion/editor-de-bloques.md`). La entrega 6 añade los bloques de preguntas frecuentes, llamada a la acción, vídeo de YouTube y «Anuncio», y la fuente de las citas (cambio `fase-7-bloques-nuevos`). El índice de contenidos no se hace como bloque: el artículo ya lo genera solo. La entrega 7 pasa a Blazor las pantallas que no usan el editor ni la biblioteca de medios: inicio, automatización con su configuración, categorías, páginas, comentarios y artículos (cambio `fase-7-pantallas-blazor`). La entrega 8 añade la biblioteca de medios, con uso, punto focal y etiquetas, y sin borrar lo que está en uso (cambio `fase-7-biblioteca-medios`, guía `docs/operacion/biblioteca-de-medios.md`); el panel SEO con la revisión por artículo, la vista previa de Google y los enlaces internos (cambio `fase-7-panel-seo`, guía `docs/operacion/panel-seo.md`); y los formularios de artículo y de página en Blazor, que guardan sin recargar, conservan una copia local y avisan si otra persona guardó antes (cambio `fase-7-formularios-blazor`). En MVC solo quedan el acceso y «Mi cuenta». Siguiente entrega: bloques de galería, comparativa y calculadora. El rediseño del admin según el prototipo (menú por grupos, inicio con datos reales, lista de artículos con pestañas y editor con barra superior) va en el cambio `fase-7-rediseno-admin`; las visitas quedan como estado vacío hasta conectar GA4.

```mermaid
gantt
    dateFormat  YYYY-MM-DD
    title Hoja de ruta orientativa del proyecto actual
    section Base
    0 Base y red de seguridad      :f0, 2026-12-14, 10d
    1 Núcleo limpio                :f1, after f0, 14d
    2 Casos de uso y dominio       :f2, after f1, 30d
    section Sitio público
    3 Vistas por componentes       :f3, after f2, 14d
    4 Publicidad y scripts         :f4, after f3, 14d
    6 Diseño y UX pública          :f6, after f4, 14d
    section Plataforma
    5 Worker separado              :f5, after f2, 14d
    8 Servidor MCP                 :f8, after f5, 10d
    7 CMS enriquecido y admin      :f7, after f2, 40d
```

---

## 15. ADR, riesgos y decisiones validadas

### 15.1 ADR

| ADR | Decisión |
|---|---|
| ADR-001 | Monolito modular con arquitectura limpia; la separación del CMS queda para el plan futuro. |
| ADR-002 | Casos de uso con *handlers* propios, `Result` y decoradores (sin MediatR). |
| ADR-003 | Eventos de dominio con outbox en MongoDB. |
| ADR-004 | Worker en un proceso aparte con Hangfire.Mongo. |
| ADR-005 | Taxonomía de componentes de vista (View Components, Tag Helpers, partials) y tokens en Tailwind. |
| ADR-006 | Admin en Blazor; editor de bloques actual modularizado en TypeScript (Editor.js descartado). |
| ADR-007 | Gestor de publicidad con lista de dominios permitidos y CSP con *nonce*. |
| ADR-008 | MCP en `/mcp` con claves con ámbitos. |
| ADR-009 | Base de datos de desarrollo separada de producción. |

### 15.2 Riesgos

| Riesgo | Mitigación |
|---|---|
| Un cambio de vistas altera el HTML y afecta al SEO o a AdSense | Instantáneas HTML y pruebas de integración en CI antes de cada despliegue. |
| El worker separado falla y se para la automatización | Interruptor `Worker:Mode`, panel de trabajos y alertas. |
| La migración a tokens cambia el aspecto | Comparación visual con Playwright por componente y por página. |
| El renombrado de proyectos rompe ramas abiertas | Un único commit mecánico, sin otros cambios, al principio de la fase 1. |
| Scripts no autorizados en la web | Lista de dominios, sin HTML libre, CSP, roles y auditoría. |
| El MCP modifica contenido por error | Solo lectura y borradores; ámbitos por clave; auditoría. |
| Exceso de alcance en la fase 7 | Se divide en cambios de OpenSpec independientes, uno por función. |

### 15.3 Decisiones validadas

Validadas por el usuario el 9 de diciembre de 2026; todas siguen la recomendación propuesta.

| # | Pregunta | Decisión tomada | Dónde se aplica |
|---|---|---|---|
| D1 | ¿Renombrar `Domine` y `Aplication`? | Sí: `Domain` y `Application`, en un commit mecánico al inicio de la fase 1 | Sección 2.2, fase 1 |
| D2 | ¿Admin en Blazor o en MVC? | Blazor, pantalla a pantalla, hasta retirar las vistas MVC del admin | Sección 5.1, fase 7, ADR-006 |
| D3 | ¿Editor de bloques propio o Editor.js? | Modularizar el actual en TypeScript; Editor.js descartado | Sección 5.1, fase 7, ADR-006 |
| D4 | ¿Colas del worker con Hangfire.Mongo o propias? | Hangfire.Mongo | Sección 6, fase 5, ADR-004 |
| D5 | ¿Publicidad antes que el worker? | Sí, por su impacto en ingresos | Fases 4 y 5 |
| D6 | ¿Base de datos de desarrollo separada? | Sí, en la fase 0 | Sección 9, fase 0, ADR-009 |
