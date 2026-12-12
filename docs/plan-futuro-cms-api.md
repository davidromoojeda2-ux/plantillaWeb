# Plan futuro: CMS en .NET como API externa multi-sitio

> Estado: **Aplazado** (guardado para revisarlo más adelante). Revisión 3.
> Fecha: 9 de diciembre de 2026
>
> Este plan se retomará después del plan de refactorización del proyecto actual
> (`docs/plan-refactorizacion-proyecto-actual.md`), que ya prepara el terreno para él.
>
> **Decisiones del usuario que fija esta revisión**
> 1. El CMS se mantiene en **.NET**, evolucionando el actual (se descarta Payload / TypeScript).
> 2. El CMS **no va embebido** en la web: es un **proyecto aparte, expuesto como API**, que controla
>    **varias webs** y evoluciona **con versiones**.
> 3. Las webs siguen en **ASP.NET Core MVC con Razor**.
> 4. Se mantienen: gestor de publicidad y scripts autorizados, MCP, y adaptación del kit sobre una copia.
>
> Cada fase de la hoja de ruta (sección 12) está pensada para convertirse en un cambio de OpenSpec
> (`openspec/changes/<id>`) y en uno o varios ADR.

---

## Índice

1. [Veredicto de viabilidad](#1-veredicto-de-viabilidad)
2. [Diagnóstico del estado actual](#2-diagnóstico-del-estado-actual)
3. [Arquitectura objetivo](#3-arquitectura-objetivo)
4. [Diseño de la API y versionado](#4-diseño-de-la-api-y-versionado)
5. [Las webs Razor como clientes del CMS](#5-las-webs-razor-como-clientes-del-cms)
6. [Patrones de diseño](#6-patrones-de-diseño)
7. [Capa visual, UI y UX](#7-capa-visual-ui-y-ux)
8. [Workers y automatización](#8-workers-y-automatización)
9. [Gestor de publicidad y scripts autorizados](#9-gestor-de-publicidad-y-scripts-autorizados)
10. [Servidor MCP](#10-servidor-mcp)
11. [Adaptación del kit (sobre una copia)](#11-adaptación-del-kit-sobre-una-copia)
12. [Hoja de ruta por fases](#12-hoja-de-ruta-por-fases)
13. [Decisiones pendientes (ADR) y riesgos](#13-decisiones-pendientes-adr-y-riesgos)

---

## 1. Veredicto de viabilidad

**Es viable, y el código actual lo facilita.** El CMS existe ya dentro del proyecto: `Domine`,
`Aplication`, `Infrastructure`, el área `Admin`, los componentes Blazor y el worker son el CMS. Lo que hay
que hacer es **separarlo** de la web pública y ponerle una API delante, no construirlo de cero.

### 1.1 Evidencia medida en el código

**Lo que la web pública necesita del CMS es poco y casi todo lectura.** Los 5 controladores públicos y
el `NavbarViewComponent` hacen unas 30 llamadas a 9 servicios:

| Tipo | Operaciones |
|---|---|
| Lectura (≈ 26) | Artículos publicados, por categoría, destacados, más leídos, recomendados, anterior y siguiente, búsqueda, por slug; categorías y secciones del pie; páginas y páginas del pie; menú; ajustes del sitio; comentarios aprobados; documentos; variantes de imagen (7 llamadas a `ImageService.GetVariantsDictAsync`). |
| Escritura (4) | Enviar comentario, contar una visita, contar una descarga, abrir la descarga de un documento. |

**Lo que pasaría al CMS es la mayor parte del código:**

| Parte | Tamaño | Destino |
|---|---|---|
| `Domine`, `Aplication`, `Infrastructure` | ≈ 13.200 líneas C# | CMS (núcleo) |
| Área `Admin` (controladores, modelos, vistas) | ≈ 10.260 líneas | CMS (panel) |
| Componentes Blazor del admin | ≈ 1.810 líneas | CMS (panel) |
| JavaScript del admin (editor de bloques, medios, diálogos) | ≈ 4.300 líneas | CMS (panel) |
| `Realtime/` y `Workers/` | ≈ 280 líneas | CMS (worker y tiempo real) |
| Vistas públicas | ≈ 3.100 líneas | **Se quedan** en la web Razor |
| Controladores públicos, SEO y `ViewComponents` | ≈ 720 líneas | **Se quedan**, apuntando a la API |
| JavaScript público | ≈ 1.080 líneas | **Se queda** |

**Los controladores públicos ya dependen de interfaces** (`IArticleService`, `IPageService`…), así que
se puede cambiar la implementación (de llamada en proceso a llamada HTTP) sin reescribir las vistas.

### 1.2 Condiciones para que funcione bien

| Riesgo | Condición / mitigación |
|---|---|
| **Disponibilidad en cadena**: si la API cae, ¿cae la web? | La web cachea con *fail-safe* (sirve la última versión buena si la API no responde). Con FusionCache, memoria (L1) y opcionalmente Redis (L2). La web **no debe caerse** porque el CMS esté desplegándose. |
| **Latencia** de cada página | CMS y webs en la misma red Docker de Dokploy (llamadas internas); la API devuelve **respuestas compuestas** (artículo con imágenes, autor, documentos y navegación en una sola llamada); caché de salida en la web. |
| **Contenido desactualizado** | **Webhooks firmados** del CMS a cada web (`article.published`, `page.updated`, `settings.changed`) que invalidan la caché al momento. |
| **Vista previa** de borradores | Modo vista previa en la web con un token temporal emitido por el CMS. |
| **Dos despliegues** en vez de uno | Versionado y pruebas de contrato (sección 4.3); despliegue sin corte en ambos. |

### 1.3 ¿Y un CMS .NET ya existente?

| Opción | Encaje | Por qué no como primera opción |
|---|---|---|
| **Squidex** (ASP.NET Core, MongoDB, MIT, multi-app, API REST/GraphQL) | El más cercano: headless, .NET y MongoDB | Panel en Angular y modelo de event sourcing propio; la automatización, el SEO y el gestor de publicidad seguirían siendo desarrollos aparte. Comprobar su mantenimiento actual. |
| **Umbraco** (Content Delivery API) | Maduro y con API de entrega | SQL Server o SQLite; habría que migrar todo el contenido y el modelo. |
| **Orchard Core** (headless y multi-tenant) | Multi-sitio nativo | SQL; curva de aprendizaje alta; reescritura del modelo. |

**Recomendación: evolucionar el CMS propio a API externa.** Ya contiene lo que diferencia al proyecto
(automatización con IA, bloques, SEO técnico) y la superficie que necesitan las webs es pequeña.
Squidex queda como plan B documentado.

---

## 2. Diagnóstico del estado actual

### 2.1 Lo que ya está bien

- Dirección de dependencias correcta entre proyectos y dominio sin MongoDB.
- Puertos en `Aplication/Interfaces`; adaptadores intercambiables (S3 / R2 / local, IA compatible con OpenAI).
- Contenido en 11 tipos de bloque con JSON polimórfico, saneado y `SchemaVersion` en los artículos.
- 287 pruebas en 4 proyectos.

### 2.2 Problemas que se corrigen durante la separación

| # | Problema | Evidencia | Se corrige en |
|---|---|---|---|
| P1 | Controladores gordos | `ArticulosController.cs` 1.030 líneas; `ImagenesController` 343; `CategoriasController` 340 | Fase 3 (casos de uso) |
| P2 | Infraestructura usada desde la web | `ImageService` (15 usos) e `ImageMapper` (20) importados de `Infrastructure.Storage` | Fase 1 (la API devuelve imágenes resueltas) |
| P3 | Raíz de composición monolítica | `Program.cs` 249 líneas, 38 registros | Fase 2 (`AddCmsCore`, `AddCmsInfrastructure`…) |
| P4 | Servicios «dios» | `ArticleAutomationService` 779 líneas, 11 dependencias | Fase 6 (pipeline) |
| P5 | Dominio anémico | `Article` con `set` públicos; autor copiado en cada artículo | Fase 3 |
| P6 | Worker en el proceso web | `BackgroundService` + coordinador y bus en memoria | Fase 6 |
| P7 | Un solo sitio, configuración en código | Sin `SiteId`; `SiteBrand` constante; GTM y AdSense en `_Layout.cshtml` | Fases 5 y 7 |
| P8 | Tres modelos de interfaz en el admin | MVC + Blazor + 4.300 líneas de JS con jQuery | Fase 8 |
| P9 | Aplicación atada a ASP.NET | `FrameworkReference Microsoft.AspNetCore.App` en `Aplication` | Fase 2 |

---

## 3. Arquitectura objetivo

### 3.1 Vista general

```mermaid
flowchart TB
    subgraph CMS["Plataforma CMS (.NET, repositorio propio, versionado)"]
        HOST[Cms.Host<br/>Panel Blazor + API Delivery + API Management + /mcp]
        WRK[Cms.Worker<br/>automatización, medios, publicación, webhooks]
        CORE[Cms.Core<br/>dominio + casos de uso]
        INF[Cms.Infrastructure<br/>MongoDB, R2, IA, Serper]
        HOST --> CORE
        WRK --> CORE
        CORE -- puertos --> INF
    end
    DB[(MongoDB Atlas<br/>SiteId en cada colección)]
    INF --> DB
    INF --> R2[(R2 / S3 + CDN)]

    subgraph Webs["Webs públicas (ASP.NET Core MVC + Razor)"]
        W1[Web unautonomo.com]
        W2[Web segundo-nicho.com]
    end
    W1 & W2 -- "Cms.Client (HTTP + caché fail-safe)" --> HOST
    HOST -- webhooks firmados --> W1 & W2
    ED[Editores] --> HOST
    AG[Agentes / Claude] -- MCP --> HOST
    U[Visitantes] --> W1 & W2
    W1 & W2 -. imágenes .-> R2
```

### 3.2 Repositorios y soluciones

**Repositorio `cms-platform`** (extraído del actual conservando el historial con `git filter-repo`):

```text
src/
  Cms.Domain/              # antes Domine: agregados, value objects, eventos (sin dependencias)
  Cms.Application/         # antes Aplication: casos de uso, puertos, DTOs internos
  Cms.Infrastructure/      # antes Infrastructure: MongoDB, R2/S3, IA, Serper, Magick.NET
  Cms.Host/                # ASP.NET Core: panel Blazor, API Delivery, API Management, /mcp
  Cms.Worker/              # Worker Service: Hangfire (jobs) + despachador de outbox y webhooks
  Cms.Contracts/           # NuGet: DTOs públicos de la API (versionados)
  Cms.Client/              # NuGet: cliente HTTP tipado + caché fail-safe + receptor de webhooks
  Cms.Rendering/           # NuGet: Razor Class Library (bloques, SEO, anuncios, consentimiento)
tests/
  Cms.Architecture.Tests/  # reglas de dependencia
  Cms.Api.ContractTests/   # contrato OpenAPI y compatibilidad entre versiones
  ... (pruebas actuales, movidas)
```

**Repositorio de webs `sites`** (o uno por web):

```text
src/
  Sites.Web/               # web Razor multi-dominio con temas (opción por defecto)
  Sites.Unautonomo/        # solo si una web necesita diseño o funciones propias
```

Las webs solo referencian los paquetes `Cms.Client`, `Cms.Contracts` y `Cms.Rendering`. **Nunca**
referencian `Cms.Core`, `Cms.Infrastructure` ni MongoDB.

### 3.3 ¿Una web multi-dominio o un proyecto por web?

| Opción | Ventaja | Coste |
|---|---|---|
| **A. `Sites.Web` multi-dominio con temas** (recomendada por defecto) | Un despliegue para todas; crear una web es dar de alta un sitio en el CMS y apuntar el DNS | Las webs comparten estructura; se diferencian por tema, logotipo, menús y bloques |
| **B. Un proyecto Razor por web** | Libertad total de diseño y funciones | Un despliegue y un mantenimiento por web |

Ambas usan los mismos paquetes, así que se puede empezar con A y sacar a B solo la web que lo necesite.

### 3.4 Reglas de dependencia (funciones de aptitud)

1. `Cms.Domain` no depende de nada de terceros salvo la BCL.
2. `Cms.Application` depende solo del dominio y de paquetes de abstracciones
   (`Microsoft.Extensions.*.Abstractions`), no de ASP.NET.
3. `Cms.Host` y `Cms.Worker` solo llaman a casos de uso; no usan repositorios ni adaptadores directamente.
4. `Cms.Contracts` no depende de nada del CMS (es lo único que ven las webs).
5. Se comprueban con NetArchTest o ArchUnitNET en CI.

---

## 4. Diseño de la API y versionado

### 4.1 Dos APIs con propósitos distintos

| API | Consumidores | Autenticación | Características |
|---|---|---|---|
| **Delivery** `/api/delivery/v1` | Webs Razor | Clave de API **por sitio**, solo lectura (más 4 escrituras públicas) | Respuestas compuestas, `ETag` y `Cache-Control`, límite de peticiones, solo contenido publicado |
| **Management** `/api/manage/v1` | Panel, MCP, integraciones, automatización externa | Usuarios del CMS (cookie u OIDC) y claves con ámbitos (`content:read`, `content:write`, `automation:run`, `settings:write`) | CRUD completo, borradores, programación, medios, ajustes, auditoría |

### 4.2 Endpoints de la API Delivery (v1)

Derivados de lo que hoy usa la web pública:

| Endpoint | Sustituye a |
|---|---|
| `GET /site` | `ISiteSettingsService`, `IMenuService`, secciones y páginas del pie, redes, **configuración de publicidad y scripts**, tema |
| `GET /articles?page=&size=&category=&featured=&sort=recent\|mostRead` | `GetPublishedAsync`, `GetByCategoryAsync`, `GetFeaturedAsync`, `GetMostReadAsync` |
| `GET /articles/{slug}` | `GetBySlugAsync` + imágenes, autor, documentos, anterior/siguiente y recomendados en **una** respuesta |
| `GET /articles/search?q=` | `SearchAsync` |
| `GET /categories`, `GET /categories/{slug}` | `ICategoryService` (con indicador de artículos publicados) |
| `GET /pages`, `GET /pages/{slug}` | `IPageService` |
| `GET /articles/{id}/comments`, `POST /articles/{id}/comments` | `ICommentService` (la web reenvía la IP del visitante; antispam en el CMS) |
| `POST /articles/{id}/views` | `IncrementViewCountAsync` (por lotes, sin bloquear la página) |
| `GET /documents/{id}/download` | Descarga: redirección a una URL firmada de R2 y recuento |
| `GET /sitemap` | Datos ligeros (URL, `lastmod`, imágenes) para que la web genere sus sitemaps |
| `GET /preview/{token}` | Borrador para la vista previa |

Las imágenes se devuelven **ya resueltas** (variantes, `srcset`, `alt`), así desaparecen las llamadas a
`ImageService` desde la web (P2).

### 4.3 Estrategia de versiones («que vaya mejorando con versiones»)

1. **SemVer** para la plataforma (`v1.4.0`), con etiquetas, `CHANGELOG.md` y *GitHub Releases*.
2. **Versionado de la API por URL** (`/v1`, `/v2`) con `Asp.Versioning`. Un cambio incompatible crea una
   versión nueva que **convive** con la anterior un periodo mínimo (por ejemplo, 6 meses) y la antigua
   se anuncia con las cabeceras `Deprecation` y `Sunset`.
3. **Paquetes NuGet** (`Cms.Contracts`, `Cms.Client`, `Cms.Rendering`) publicados en GitHub Packages, con
   la misma versión mayor que la API. Una web actualiza cuando quiere.
4. **OpenAPI por versión** (generador incluido en .NET) y documentación navegable (Scalar).
5. **Detección de rupturas en CI**: comparación del OpenAPI nuevo con el publicado (por ejemplo, `oasdiff`)
   y pruebas de contrato del cliente contra la API.
6. **Migraciones de datos versionadas e idempotentes** (ya existe `SchemaVersion` en los artículos y una
   migración de este tipo en `MongoDbIndexer`).
7. **Funcionalidades por sitio** con `Microsoft.FeatureManagement` para activar novedades de forma gradual.

### 4.4 Webhooks

- Eventos: `article.published`, `article.updated`, `article.unpublished`, `page.updated`,
  `category.updated`, `settings.changed`, `media.updated`.
- Entrega desde `Cms.Worker` a partir de un **outbox** (garantiza que no se pierdan), con reintentos y
  registro visible en el panel.
- Firma HMAC por sitio; `Cms.Client` incluye el receptor que valida la firma e invalida la caché.

---

## 5. Las webs Razor como clientes del CMS

### 5.1 Qué cambia en la web actual

- Los controladores públicos dejan de inyectar los servicios del CMS e inyectan un cliente de entrega
  (`ICmsDeliveryClient`, de `Cms.Client`). El cambio es pequeño porque ya trabajan con interfaces y DTOs.
- **Transición sin salto** (sección 12, fases 1 y 4): primero se introduce `ICmsDeliveryClient` con una
  implementación **en proceso** (llama a los servicios actuales); luego se añade la implementación
  **HTTP**; un ajuste de configuración elige una u otra, y se puede volver atrás al instante.
- Al final, la web deja de referenciar `Infrastructure` y `Aplication`.

### 5.2 `Cms.Client`

- Cliente tipado generado o escrito sobre `HttpClient` con resiliencia (`Microsoft.Extensions.Http.Resilience`).
- **Caché con fail-safe** (FusionCache): sirve contenido aunque la API no responda, con tiempos de
  refresco por tipo (ajustes del sitio largos, portada cortos).
- Receptor de webhooks para invalidar caché y caché de salida.
- Contexto del sitio: la web resuelve su `SiteKey` por dominio y la envía en cada llamada.

### 5.3 `Cms.Rendering` (Razor Class Library compartida)

Todo lo que cualquier web necesita para pintar contenido del CMS, versionado junto a la API:

- Renderizadores de los 11 bloques (hoy en `Views/Shared/Partials/ContentBlocks`).
- *Tag Helpers*: `<cms-image>` (variantes y `srcset`), `<cms-seo-head>` (title, description, canonical,
  Open Graph, JSON-LD), `<cms-ad-slot>`, `<cms-scripts>` (scripts autorizados según consentimiento).
- *View Components*: aviso de cookies y preferencias, migas de pan, autor, comentarios.
- Generadores de `ads.txt`, `robots.txt` y sitemaps a partir de los datos de la API.

---

## 6. Patrones de diseño

| Patrón | Dónde | Por qué |
|---|---|---|
| **Caso de uso / Command–Query (CQRS ligero)** | `CrearBorrador`, `PublicarArticulo`, `ObtenerArticuloPublicado`… | Una sola lógica para el panel, las dos APIs, el MCP y los workers. Dispatcher propio (MediatR pasó a licencia comercial en 2025). |
| **Ports & Adapters** | Repositorios, almacenamiento, IA, búsqueda, webhooks | El núcleo no conoce MongoDB, R2 ni proveedores. |
| **Decorator** (Scrutor) | Validación, autorización, auditoría, caché y logging alrededor de handlers | Aspectos transversales sin tocar los casos de uso. |
| **Result** | Retorno de casos de uso → `ProblemDetails` en la API | Errores de negocio con código estable. |
| **Agregado y Value Object (DDD)** | `Article` con métodos (`Publicar`, `Programar`, `EnviarARevision`) y `set` privados; `Slug`, `MetaSeo`, `Dominio`, `PublisherId` | Corrige el dominio anémico. |
| **State** | Borrador → En revisión → Programado → Publicado → Archivado | Revisión humana obligatoria para artículos de IA. |
| **Domain Events + Outbox** | Eventos guardados en la misma transacción y despachados por el worker | Webhooks, sitemaps, IndexNow y tiempo real sin perder eventos. |
| **Pipeline** | Automatización: descubrir → filtrar → generar → corregir → comprobar enlaces → validar → borrador | Divide `ArticleAutomationService`. |
| **Strategy + Factory** | Proveedor de IA, de temas y de almacenamiento por sitio | Configuración independiente por web. |
| **Multi-tenancy por contexto** | `ISiteContext` resuelto por clave de API o selector del panel; filtro `SiteId` en repositorios | Aislamiento de datos entre webs. |
| **Backend for Frontend** | API Delivery con respuestas compuestas para las webs | Una llamada por página, menos latencia. |
| **Cache-Aside con fail-safe** | `Cms.Client` | Disponibilidad de las webs aunque el CMS no responda. |
| **Anti-Corruption Layer** | IA, Serper, AdSense / Search Console | Cambios externos aislados. |

---

## 7. Capa visual, UI y UX

### 7.1 Webs públicas (MVC + Razor)

- **Controladores finos** con *view models* propios; carpetas por funcionalidad (`Features/Articles`,
  `Features/Categories`, `Features/Pages`, `Features/Search`).
- **Componentes**: *View Components* para piezas con datos, *Tag Helpers* para marcado con lógica y
  *partials* solo para marcado. Lo común vive en `Cms.Rendering`.
- **Temas por sitio**: tokens de diseño en el `@theme` de Tailwind v4 cargados según el sitio (colores,
  tipografías, radios); hoy los colores van en línea (`bg-[#00296B]`).
- **Catálogo de componentes** en `/dev/componentes` (solo desarrollo) y pruebas visuales con Playwright.

### 7.2 Panel del CMS

- **Unificado en Blazor Web App** (Interactive Server): ya hay 10 componentes, autenticación revalidada y
  tiempo real. Se migra pantalla a pantalla el área MVC del admin y se retira jQuery.
- **Selector de sitio** global y dashboard por sitio (tráfico, ingresos, cola de automatización).
- **Editor de bloques**: modularizar `content-blocks-editor.js` (3.108 líneas) en módulos ES con
  TypeScript y pruebas, o evaluar **Editor.js** (Apache-2.0), cuyo modelo de bloques encaja con el actual.
- Flujo editorial con revisión obligatoria para IA, vista previa en la web real, autosave, historial de
  versiones con restauración, panel SEO, acciones masivas y biblioteca de medios con búsqueda.

### 7.3 Mejoras de UX en las webs

- **Core Web Vitals**: menos familias y pesos de Google Fonts (hoy Inter 400–900 y Merriweather con
  cursivas), `preload` de la imagen principal, espacio reservado para anuncios (sin CLS).
- **Lectura**: índice de contenidos, barra de progreso, «última actualización», resumen y FAQ con
  datos estructurados.
- **Confianza (E-E-A-T)**: páginas de autor, fuentes citadas, política editorial.
- **Valor propio**: calculadoras de ahorro, amortización y baterías como bloques del CMS.
- **Accesibilidad WCAG 2.1 AA** y **consentimiento** coordinado con el mensaje RGPD de Google.

---

## 8. Workers y automatización

- `Cms.Worker` es un **Worker Service** independiente con **Hangfire** sobre MongoDB (`Hangfire.Mongo`):
  reintentos, trabajos recurrentes, panel de trabajos y bloqueo distribuido.
- Colas: `automation` (temas e IA), `media` (variantes con Magick.NET), `publishing` (programados,
  sitemaps, IndexNow), `webhooks` (entrega del outbox), `insights` (AdSense, GA4, Search Console).
- El `AutomationCoordinator` en memoria se sustituye por un **bloqueo distribuido por sitio**; el
  `CmsChangeBus` en memoria, por el outbox más SignalR en el `Cms.Host` (o *change streams* de Atlas).
- La automatización se configura **por sitio** (temas, categorías, autor, proveedor y límites de gasto).
- El `Cms.Host` y las webs dejan de hacer trabajo pesado: procesar imágenes o llamar a la IA nunca
  compite con las visitas.

---

## 9. Gestor de publicidad y scripts autorizados

**Requisito**: cada web debe poder recibir su código de publicidad y los scripts de Google autorizados
desde el CMS, sin tocar código y sin permitir scripts arbitrarios.

### 9.1 Qué se configura en el CMS (por sitio)

| Elemento | Campos | Qué genera la web (vía `Cms.Rendering`) |
|---|---|---|
| **AdSense** | ID de editor (`pub-…`, validado), anuncios automáticos sí/no | Script en `<head>` y línea de `ads.txt` |
| **Unidades de anuncio** | Nombre, slot, formato, ubicación (cabecera, tras el párrafo N, lateral, entre tarjetas, pie), dispositivos, activo | `<cms-ad-slot>` con espacio reservado; también como bloque «Anuncio» en el editor |
| **Google Tag Manager / GA4** | ID de contenedor, ID de medición | Fragmento estándar con Consent Mode v2 |
| **Consentimiento** | Mensaje RGPD de Google activo, regiones | Valores por defecto de Consent Mode y botón para reabrir el mensaje |
| **Verificaciones** | Search Console y otros `meta` | Etiquetas en `<head>` |
| **`ads.txt` / `app-ads.txt`** | Líneas adicionales validadas | Archivo por dominio |
| **Scripts personalizados** | URL, ubicación, estrategia de carga, categoría de consentimiento | Ver 9.2 |

La configuración viaja a la web en `GET /api/delivery/v1/site` y se invalida con el webhook
`settings.changed`.

### 9.2 Reglas de seguridad

1. **Lista de dominios permitidos**, editable solo por el superadmin. Valores iniciales:
   `pagead2.googlesyndication.com`, `googleads.g.doubleclick.net`, `tpc.googlesyndication.com`,
   `www.googletagmanager.com`, `www.google-analytics.com`, `fundingchoicesmessages.google.com`,
   `adservice.google.com`.
2. Scripts personalizados solo como **URL `https` de dominios permitidos**; sin HTML libre.
3. **Código en línea** solo para superadmin, con revisión, auditoría y hash calculado para la CSP.
4. **Content-Security-Policy por sitio** generada por la web a partir de la configuración (con *nonce*).
5. Cada script con su **categoría de consentimiento**; solo se carga cuando corresponde.
6. **Historial de versiones**, vista previa e **interruptor de emergencia** que apaga toda la publicidad
   de un sitio.

---

## 10. Servidor MCP

Con el CMS como API, el MCP encaja de forma natural **dentro de `Cms.Host`**:

- Endpoint `/mcp` (Streamable HTTP) con el SDK oficial de C# (`ModelContextProtocol.AspNetCore`,
  `MapMcp()`), que llama a los **mismos casos de uso** que la API Management.
- Autenticación con **claves de API con ámbitos y sitio**: por ejemplo, una clave «editor IA» que solo crea
  borradores en `unautonomo`. Límite de peticiones y auditoría de cada llamada.
- Registro en Claude Code (la clave fuera del repositorio):

  ```powershell
  claude mcp add --transport http cms https://cms.<dominio>/mcp --header "Authorization: Bearer <clave>"
  ```

- **Mientras el CMS no esté separado** (fases 1–3), un MCP local por stdio sobre los servicios actuales
  es opcional; las ediciones puntuales pueden hacerse desde el panel con el navegador integrado.

| Herramienta | Tipo |
|---|---|
| `sites_list` | Lectura |
| `articles_search`, `articles_get`, `pages_get`, `categories_list`, `comments_list` | Lectura |
| `articles_create_draft`, `articles_update`, `pages_update` | Escritura (borradores) |
| `articles_publish`, `articles_schedule` | Escritura con ámbito específico |
| `comments_moderate`, `media_import_from_url` | Escritura |
| `automation_status`, `automation_run`, `automation_resolve_decision` | Lectura / escritura |
| `ads_settings_get`, `seo_audit_url` | Lectura |

---

## 11. Adaptación del kit (sobre una copia)

### 11.1 Copia, no modificación

El original `D:\claude-kit` **no se toca**. Se clona conservando el historial para poder traer mejoras:

```powershell
git clone D:\claude-kit D:\claude-kit-unautonomo
```

La adaptación se hace en la copia (rama `unautonomo`) y desde ahí se instala en `.claude/` de cada
repositorio (`cms-platform` y `sites`). Para traer mejoras del original: `git pull origin main` en la copia.

### 11.2 Qué hacer con cada pieza (stack .NET)

| Pieza | Acción | Detalle |
|---|---|---|
| `analista-requisitos`, `arquitecto`, `disenador-sistema`, `spec-writer`, `reviewer`, `security-reviewer`, `qa-engineer`, `ux-designer` | Usar | Leen el `CLAUDE.md` y la skill `dominio`. |
| `adr`, `disenar-arquitectura`, `revisar-consistencia`, `levantar-requisitos`, `historia`, `frontend-design`, `webapp-testing` | Usar | `historia` y `spec-writer` escriben en `openspec/changes/<id>`. |
| `contract-designer`, `endpoint` | **Adaptar (clave)** | Contrato OpenAPI primero para las APIs Delivery y Management; ASP.NET Core con `Asp.Versioning`. |
| `backend-implementer` | Adaptar | .NET 10, ASP.NET Core, MongoDB.Driver, Hangfire, xUnit, NetArchTest; `dotnet test`. |
| `nuevo-modulo`, `nuevo-caso-uso` | Reescribir | Estructura `Cms.*` de la sección 3.2; handler + decoradores + `Result`. |
| `angular-implementer`, `pantalla-crud` | Reescribir | `razor-implementer` (webs) y `blazor-implementer` (panel); pantalla CRUD en Blazor. |
| `modelar-sistema` | Adaptar | MongoDB, `SiteId`, índices compuestos, outbox. |
| `devops-agent` | Adaptar | Docker, Dokploy, GitHub Actions, GitHub Packages (NuGet), Atlas, R2. |
| `android-implementer`, `feature-android` | Eliminar | No hay app. |
| `dominio` | Completar | Webs de divulgación (solar y futuros nichos), es-ES, `Europe/Madrid`, EUR, estados editoriales, YMYL, AdSense, multi-sitio, scripts permitidos. |
| `tools/git/revisar_paralelo.py` | Usar | Encaja con el trabajo en worktrees. |

### 11.3 Conflictos a resolver en el `CLAUDE.md`

1. **OpenSpec** en lugar de Spec Kit (los pasos de Spec Kit se saltan solos).
2. Carpetas reales de cada repositorio (`src/Cms.*`, `src/Sites.*`, `openspec/`, `docs/adr/`).
3. Crear `CLAUDE.md` desde `plantilla-CLAUDE.md` (hoy no existe).
4. Las skills de `.agents/` y `.opencode/` conviven; no se duplican.
5. Regla de ramas: hoy se trabaja en `proyecto-en-desarrollo` y se despliega desde `main`.

---

## 12. Hoja de ruta por fases

Tamaños orientativos: **S** ≈ 1 semana · **M** ≈ 2–3 semanas · **L** ≈ 4–6 semanas (una persona con
apoyo de agentes). **Cada fase deja la web en producción funcionando.** Las fases 1–4 se hacen todavía en
el repositorio actual; la extracción a repositorios propios llega cuando la separación ya funciona.

| Fase | Contenido | Tamaño | Depende de |
|---|---|---|---|
| **0. Base de trabajo** | Copia y adaptación del kit; `CLAUDE.md`; ADR-001 a 004; pruebas de arquitectura en modo informe; monitor de uptime; despliegue sin corte. | S | — |
| **1. Contrato de entrega** | `Cms.Contracts` con los DTOs de la sección 4.2; `ICmsDeliveryClient` con implementación **en proceso**; los controladores públicos y el layout pasan a usarlo. | M | 0 |
| **2. Núcleo limpio** | Renombrar a `Cms.Domain` / `Cms.Application` / `Cms.Infrastructure`; quitar la `FrameworkReference`; extensiones de registro; interfaz para `ImageService` y `DocumentService`. | M | 0 |
| **3. Casos de uso y dominio rico** | Dividir `ArticulosController`; handlers + decoradores + `Result`; `Article` con estados y revisión; `Author` como entidad; eventos + outbox. | L | 2 |
| **4. API Delivery y cliente HTTP** | `Cms.Host` con `/api/delivery/v1`, `Asp.Versioning`, OpenAPI y Scalar; `Cms.Client` HTTP con FusionCache y webhooks; interruptor en proceso ↔ HTTP en la web. | M | 1, 3 |
| **5. Multi-sitio** | Entidad `Site`, `SiteId` y migración; claves por sitio; selector en el panel; configuración de marca, tema y legal por sitio. | L | 4 |
| **6. Worker separado** | `Cms.Worker` con Hangfire + MongoDB; pipeline de automatización; bloqueo distribuido; medios y webhooks fuera de la web. | M | 3 |
| **7. Publicidad y scripts** | Configuración por sitio, unidades de anuncio, bloque «Anuncio», `ads.txt` y CSP desde `Cms.Rendering`. | M | 5 |
| **8. Panel y UX** | Admin unificado en Blazor; editor de bloques modularizado o Editor.js; `Cms.Rendering` con componentes y temas; mejoras de UX de la sección 7.3. | L | 4 (en paralelo con 5–7) |
| **9. API Management y MCP** | `/api/manage/v1` con ámbitos; `/mcp` con el SDK de C#; auditoría. | M | 3, 5 |
| **10. Extracción y versiones** | Repositorios `cms-platform` y `sites` (con historial); NuGet en GitHub Packages; SemVer, `CHANGELOG`, detección de rupturas con `oasdiff`; **CMS v1.0.0**. | M | 4–9 |
| **11. Segunda web** | Alta de un nuevo nicho solo con configuración en el CMS y DNS. | S | 10 |

```mermaid
gantt
    dateFormat  YYYY-MM-DD
    title Hoja de ruta orientativa
    section Separación
    0 Base de trabajo            :f0, 2026-12-14, 7d
    1 Contrato de entrega        :f1, after f0, 14d
    2 Núcleo limpio              :f2, after f0, 14d
    3 Casos de uso y dominio     :f3, after f2, 30d
    4 API Delivery y cliente     :f4, after f3, 14d
    section Plataforma
    5 Multi-sitio                :f5, after f4, 30d
    6 Worker separado            :f6, after f3, 14d
    7 Publicidad y scripts       :f7, after f5, 14d
    8 Panel y UX                 :f8, after f4, 40d
    9 API Management y MCP       :f9, after f5, 14d
    section Versiones
    10 Extracción y v1.0.0       :f10, after f9, 14d
    11 Segunda web               :f11, after f10, 7d
```

---

## 13. Decisiones pendientes (ADR) y riesgos

### 13.1 ADR

| ADR | Decisión |
|---|---|
| ADR-001 | CMS propio en .NET como plataforma headless separada; Squidex como plan B. |
| ADR-002 | Dos APIs (Delivery y Management) con versionado por URL y SemVer. |
| ADR-003 | Webs Razor como clientes: `Cms.Client` con caché fail-safe, `Cms.Rendering` como RCL. |
| ADR-004 | Web multi-dominio con temas por defecto; proyecto propio solo por excepción. |
| ADR-005 | Tenancy con `SiteId` en base de datos compartida. |
| ADR-006 | Hangfire + MongoDB en un worker separado; outbox para eventos y webhooks. |
| ADR-007 | Gestor de publicidad con allowlist, CSP por sitio y sin HTML libre. |
| ADR-008 | MCP dentro de `Cms.Host` con claves con ámbitos. |
| ADR-009 | Panel unificado en Blazor; editor de bloques modularizado o Editor.js. |
| ADR-010 | Dispatcher propio de casos de uso (sin MediatR por su licencia comercial). |

### 13.2 Riesgos

| Riesgo | Mitigación |
|---|---|
| La web cae si el CMS cae | Caché con fail-safe, despliegues sin corte y monitor de uptime; la web sirve la última versión buena. |
| Latencia añadida por la API | Misma red Docker, respuestas compuestas, `ETag` y caché de salida. |
| Cambios de la API rompen webs | Versionado por URL, convivencia de versiones, `oasdiff` y pruebas de contrato en CI. |
| La separación afecta al SEO o a AdSense | Mismas URL y mismo HTML; interruptor en proceso ↔ HTTP para volver atrás; comparación de sitemaps. |
| La migración multi-sitio corrompe datos | Migración idempotente, copia de seguridad previa de Atlas y ensayo en una copia. |
| Scripts no autorizados en las webs | Allowlist, CSP con *nonce*, roles y auditoría. |
| MCP con escritura modifica producción por error | Ámbitos por clave, borradores por defecto, auditoría. |
| Contenido generado con IA penalizado | Revisión humana obligatoria, fuentes citadas y valor propio. |
| Exceso de alcance | Cada fase es un cambio de OpenSpec con criterios de terminado. |

### 13.3 Anexo: clientes en otras tecnologías (visto, pendiente de decisión)

Como el CMS es una API HTTP con JSON, las webs pueden estar en Razor o en cualquier otra tecnología
(por ejemplo, TypeScript con Next.js, Astro o Nuxt). Para no cerrar esa puerta:

1. **El contrato OpenAPI manda**, no las clases de C#; de él se generan los clientes de .NET y de TypeScript.
2. **Formatos estándar**: fechas ISO 8601 en UTC, enums como texto, `camelCase`, errores `ProblemDetails`
   (RFC 9457), paginación uniforme.
3. **Contenido como datos** (bloques JSON con `type`), nunca HTML generado por Razor.
4. **Autenticación y webhooks estándar** (clave en cabecera u OAuth2; firma HMAC documentada).

Equivalencias para una web TypeScript: `Cms.Client` → `@cms/client` (npm, generado del OpenAPI);
`Cms.Rendering` → `@cms/react` (bloques, `<AdSlot>`, `<CmsScripts>`, SEO); receptor de webhooks → ruta de
Next.js con `revalidateTag`; CSP → `middleware` de Next.js.

### 13.4 Fuentes

- Squidex (ASP.NET Core, MongoDB, MIT): <https://github.com/Squidex/squidex>
