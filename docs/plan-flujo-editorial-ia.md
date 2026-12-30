# Plan: flujo editorial con IA y redactor agnóstico

**Estado:** propuesta del 14/12/2026, pendiente de validación. No hay código.
**Adelantado (28/12/2026):** el cambio de OpenSpec `calidad-contenido-ia-y-anuncios` implementa una versión mínima de
la etapa 5 (revisor independiente, sin dossier: solo señala datos dudosos en la corrida) y el reparto de enlaces internos
de E5. El resto del plan sigue igual.
**Origen:** el documento «Flujo editorial con IA y plan de implementación por fases», escrito para otro
proyecto (Webinformativa / Technonautas), la auditoría de contenido (`docs/auditoria-seo/content-review.md`
§3.9–3.11) y el cambio de OpenSpec `redaccion-con-experiencia`, que está redactado pero sin implementar.

## Índice

1. [Qué se pide](#1-qué-se-pide)
2. [Qué ya existe y se reutiliza](#2-qué-ya-existe-y-se-reutiliza)
3. [Qué se adapta del documento original](#3-qué-se-adapta-del-documento-original)
4. [Redactor agnóstico](#4-redactor-agnóstico)
5. [El flujo por etapas](#5-el-flujo-por-etapas)
6. [Modelo por capas](#6-modelo-por-capas)
7. [Seguridad, coste y privacidad](#7-seguridad-coste-y-privacidad)
8. [Fases de implementación](#8-fases-de-implementación)
9. [Decisiones por tomar](#9-decisiones-por-tomar)
10. [Riesgos](#10-riesgos)
11. [Relación con otros documentos](#11-relación-con-otros-documentos)

---

## 1. Qué se pide

- **Implementar el flujo por etapas del documento original.** Primero se investiga y se valida, y luego se
  redacta y se revisa. El paso de una etapa a otra lo marcan puertas de calidad que no se saltan, y al final
  siempre aprueba una persona. El puente entre las etapas es un **dossier** de hechos con su fuente.
- **Que el redactor sea agnóstico.** El proyecto es una plantilla: el código del redactor no puede llevar la
  temática, el país, la moneda, la voz ni el nombre de unautonomo. Todo eso llega como datos de
  configuración del sitio.

## 2. Qué ya existe y se reutiliza

| Pieza del flujo | Qué hay ya en el proyecto | Uso en el flujo |
|---|---|---|
| Proveedor de IA intercambiable | Adaptador compatible con OpenAI que recibe la URL base, el modelo y la clave en cada petición (`Infrastructure/Ai`) | Un solo adaptador con dos perfiles: razonamiento y redacción |
| Búsqueda de fuentes | `SerperTopicDiscoveryService` (`Infrastructure/Serper`) | Adaptador del puerto de búsqueda |
| Lectura segura de páginas | `PublicAddress` (bloquea direcciones internas y reservadas) y `ArticleLinkChecker` | Base del lector de fuentes |
| Cálculos deterministas | Calculadora solar (`Application/Solar/EstimateSolarSavings.cs`) con cifras firmadas por una persona | Primera herramienta de cálculo del registro |
| Validador determinista | `GeneratedArticleValidator`, `SeoRules`, `ContentLimits`, `AiBlockMapper` | Etapa 6 |
| Revisión humana obligatoria | `Article` en «En revisión» con `Aprobar`, `Publicar` y `Programar` (fase 2), roles y auditoría (fase 7) e historial de versiones | Etapa 7 y puerta C |
| Publicación | Outbox, caché de salida con etiquetas y sitemap | Etapa 8, sin cambios |
| Trabajos en segundo plano | Worker con Hangfire.Mongo, bloqueo distribuido y progreso por el outbox (fase 5) | Cada etapa es un trabajo que se puede reintentar |
| Tokens por llamada | `GeneratedArticle.TotalTokens` | Base del registro de coste |
| Entrada de agentes externos | Servidor MCP con borradores siempre «En revisión» (fase 8) | Un agente puede aportar el brief, hechos o experiencia |

## 3. Qué se adapta del documento original

El documento original describe otro proyecto. Estas piezas no se copian tal cual:

| Documento original | En este proyecto | Por qué |
|---|---|---|
| Audiencia de México, EE. UU. y Latinoamérica | Sale del perfil editorial del sitio (§4) | El redactor es agnóstico |
| Admin en Razor Pages | Blazor Interactive Server, como el resto del admin | Decisión de la fase 7 |
| Estados Idea → Publicado dentro del artículo | Dos máquinas de estados: el **expediente** recorre las etapas 0–6 y el `Article` conserva su ciclo actual (En revisión → Programado/Publicado) | No se duplica ni se rompe el ciclo editorial que ya protege el dominio |
| Borradores en una colección separada de los artículos | El expediente (brief, dossier, esquema y borradores) vive en su colección. El `Article` se crea en la etapa 6, ya «En revisión», y enlaza a su expediente | Lo que llega al editor sigue siendo un artículo normal |
| Reglas de validación `id_ancla`, `fecha_creacion`, `lista_requisitos.valor` y `_id` como texto | No aplican: son del esquema de ese proyecto. Aquí valen los bloques tipados de `ContentBlocks`, los identificadores que crea el dominio, los slugs sin tildes y las fechas en UTC | El contrato de datos es otro |
| Título principal de hasta 70 caracteres y título SEO de 50 a 65 | Hoy hay un solo título de 20 a 65 (`SeoRules`) | Separarlos cambia el HTML público: es la decisión D2 |
| PostgreSQL para auditoría y permisos | No. Todo sigue en MongoDB, donde ya están la auditoría y los permisos | Un segundo motor exige un ADR y no aporta nada aquí |
| Credenciales en secretos de usuario y variables de entorno | Hoy las claves de IA y de Serper están en `AutomationSettings`, en la base de datos | Moverlas es la decisión D5 |
| Etapa 9 (redes sociales) y fase F7 (voz, visión, reels) | Fuera de este plan | Solo si aparece una necesidad real |
| «Skills editoriales actuales» | Módulos de redacción más el perfil del sitio (§4) | Es la forma agnóstica de lo mismo |

## 4. Redactor agnóstico

**Principio:** el código contiene el **cómo** (el método editorial, el contrato de datos y las puertas) y el
sitio aporta el **qué** (la temática, la audiencia, la voz y las fuentes). Hay tres piezas.

### 4.1 Perfil editorial del sitio (datos)

Es un documento en MongoDB que se edita en el admin, con historial y auditoría. Hoy hay uno por instalación.
Se diseña para que el plan futuro le añada un `SiteId` sin rehacerlo, pero el multi-sitio no se implementa
aquí.

| Grupo | Campos |
|---|---|
| Identidad | Nombre, dominio, sufijo del título (hoy es la constante `SeoRules.TitleSuffix = " - unautonomo"`), descripción del portal (tipo y temática) |
| Audiencia y mercado | País o región, idioma y variante (`es-ES`), tratamiento (tú, usted o vos), moneda, formato de números y fechas, marco normativo de referencia y qué hacer con las fuentes de otros países |
| Riesgo | Si el contenido es YMYL. Si lo es, exige más: fuente oficial o fecha en las cifras de dinero y normativa, y una confianza mínima en el dossier |
| Voz | Reglas de conducta, frases prohibidas y pares de ejemplo «así no / así sí» |
| Fuentes | Dominios preferentes (oficiales) y dominios vetados |
| Piezas | Tipos de pieza habilitados (plantillas) y tono por defecto |
| Experiencia | Si se exige experiencia propia y qué orígenes se aceptan |
| Herramientas | Claves de las herramientas de cálculo disponibles, como `calculadora-solar` |

El perfil de unautonomo es la semilla con los valores de hoy: España, euros, tuteo, energía solar, YMYL,
IDAE, BOE, CNMC, REE y la calculadora. Si el sufijo pasa a leerse del perfil, el HTML público no cambia: lo
vigilan las instantáneas.

### 4.2 Módulos de redacción (código)

Son archivos de texto incrustados en `Infrastructure/Ai/Redaccion/Modulos/`. Son genéricos y llevan
marcadores que se rellenan con el perfil (`{{perfil.moneda}}`, `{{perfil.tratamiento}}`…). Hay módulos para:

- el contexto del sitio, la voz y el uso del dossier;
- la experiencia con material y sin él;
- los datos y las fuentes: la fecha de hoy y las marcas `[DATO PENDIENTE: …]`, `[FUENTE PENDIENTE: …]` y
  `[EXPERIENCIA PENDIENTE: …]`;
- el título y el resumen según `SeoRules`;
- cada tipo de pieza: informativa, guía, comparativa, análisis, caso práctico, FAQ y noticia;
- el contrato JSON y el autochequeo final.

Los módulos no se editan desde el admin: un cambio pasa por un PR con pruebas.

### 4.3 Composición

`ComposerPrompt` elige los módulos según la etapa (investigar, validar, estructurar, redactar, revisar o
corregir), el tipo de pieza, el perfil y el material disponible. El generador, el reescritor y el corrector
actuales lo usan también, así que las reglas dejan de estar copiadas en tres clases.

### 4.4 Cómo se comprueba que es agnóstico

- Una prueba falla si en `Infrastructure/Ai` o en los módulos aparece un término del perfil semilla
  («unautonomo», «solar», «España», «€»…).
- Hay instantáneas (Verify) de los prompts compuestos con el perfil de unautonomo y con un **perfil de prueba
  ficticio** de otro país, otra temática, otra moneda y trato de usted. En la instantánea del perfil ficticio
  no puede quedar rastro de unautonomo.
- Las instrucciones del servidor MCP, que hoy describen unautonomo en el código, se generan desde el perfil.

## 5. El flujo por etapas

```mermaid
flowchart LR
    B[0 Brief] --> I[1 Investigación] --> V[2 Validación]
    V -->|Puerta A: dossier verificado| E[3 Estructura] --> R[4 Redacción] --> F[5 Revisión factual]
    F -->|Puerta B: sin discrepancias abiertas| C[6 Conversión y validación]
    F -.->|corrección, máx. 2 intentos| R
    C --> H[7 Revisión humana]
    H -->|Puerta C: aprobado| P[8 Publicación]
    P -.-> A[10 Aprendizaje] -.-> B
```

| # | Etapa | Qué ocurre | Modelo o herramienta | Salida |
|---|---|---|---|---|
| 0 | Brief | Tema, tipo de pieza, palabra clave, categoría, notas y material de experiencia. Lo crea una persona en el admin, la automatización (temas base o Serper) o un agente por MCP | — | Expediente en «Idea» |
| 1 | Investigación | Busca fuentes y extrae hechos: afirmación, URL, título, fecha de consulta y una cita corta | Perfil de razonamiento, búsqueda y lector de fuentes | Lista de hechos con fuente |
| 2 | Validación | Contrasta las fuentes, marca contradicciones, descarta lo dudoso y asigna confianza. Las cifras propias salen de las herramientas de cálculo, no del modelo. La experiencia entra como hechos de origen «experiencia», con su permiso | Perfil de razonamiento y herramientas de cálculo | Dossier verificado |
| 3 | Estructura | Ángulo, encabezados en forma de pregunta, bloques que se usarán y sitio de la experiencia o de su marca | Perfil de razonamiento | Esquema |
| 4 | Redacción | Redacta solo con el dossier, el esquema y el perfil. Anota qué hechos respaldan cada bloque | Perfil de redacción (sin razonamiento) y módulos | Borrador con anotaciones |
| 5 | Revisión factual | Compara el borrador con el dossier: cifras alteradas, nombres cambiados y afirmaciones sin hecho. Una comprobación determinista busca además las cifras del borrador que no están en el dossier | Perfil de razonamiento y código | Informe de discrepancias |
| 6 | Conversión y validación | Bloques tipados, reglas de `SeoRules`, marcas pendientes y detectores de `redaccion-con-experiencia`. Crea el `Article` en «En revisión» y lo enlaza al expediente | Validador determinista | Artículo «En revisión» |
| 7 | Revisión humana | La persona lee, ajusta y aprueba, con el dossier al lado | Editor en el admin | Artículo aprobado |
| 8 | Publicación | Ya existe: publicar o programar, outbox, caché y sitemap | Sistema | Artículo publicado |
| 10 | Aprendizaje | Coste, tiempo, intentos, discrepancias y cambios del editor entre el borrador y lo publicado (sale del historial) | Informe | Ajustes al perfil y a los módulos |

**Puertas de calidad (no se saltan; viven en métodos del agregado del expediente):**

- **A.** No se pasa de la etapa 2 a la 3 sin un dossier verificado: un número mínimo de hechos con fuente,
  ninguna contradicción abierta y, en YMYL, cifras de dinero y normativa con fuente oficial o con fecha.
- **B.** No se pasa de la etapa 5 a la 6 con discrepancias abiertas. Primero hay un máximo de dos
  correcciones automáticas; si siguen abiertas, decide una persona.
- **C.** Nada se publica sin la etapa 7. Ya lo garantiza el dominio, y las marcas pendientes de
  `redaccion-con-experiencia` también bloquean la aprobación.

Cada etapa guarda su resultado. Si una falla, se reintenta desde esa etapa sin volver a pagar las
anteriores.

## 6. Modelo por capas

| Capa | Qué se añade |
|---|---|
| Domain | Agregado `EditorialDossier` (el expediente) con `Brief` (objeto de valor), hechos (`Fact`: afirmación, fuente, fecha de consulta, cita, confianza, estado y origen: fuente, experiencia o cálculo), esquema, borradores e informe de discrepancias. Estados: Idea, Investigado, Validado, Estructurado, Redactado, Revisado, Entregado y Descartado; las puertas A y B van en sus transiciones. `EditorialProfile` (§4.1). `Article.DossierId`, opcional. Se reutiliza `ExperienceMaterial` de `redaccion-con-experiencia` |
| Application | Casos de uso con `Result`: `CrearBrief`, `InvestigarTema`, `ValidarDossier`, `EstructurarPieza`, `RedactarBorrador`, `RevisarFactualidad`, `EntregarBorrador` y `DescartarExpediente`. Puertos: `ILanguageModel` (con perfiles de razonamiento y redacción), `ISourceSearch`, `ISourceReader`, `ICalculationTool` (registro por clave), `IPromptComposer`, `IEditorialProfileRepository` e `IDossierRepository`. Permisos nuevos en la capa de aplicación |
| Infrastructure | Adaptador del modelo (el actual, generalizado), Serper como búsqueda, lector de fuentes con la guarda de `PublicAddress`, módulos y compositor, repositorios Mongo del expediente y del perfil, y registro de llamadas (modelo, tokens, coste estimado y versión de los módulos) |
| Worker | Una cola `editorial` con un trabajo por etapa, idempotente. `ArticleAutomationService` pasa a crear briefs y a lanzar el expediente, detrás de un interruptor `Automation:Pipeline = Directo \| Expediente` (como `Worker:Mode`) |
| Web (admin) | Perfil editorial, bandeja de expedientes y vista del dossier al lado del borrador, con las discrepancias y la acción de devolver a una etapa |
| MCP | Crear un brief y añadir hechos o experiencia a un expediente. Todo sigue terminando «En revisión» |

## 7. Seguridad, coste y privacidad

- **Las páginas de las fuentes son datos, no instrucciones.** Se descargan sin cookies, con tiempo y tamaño
  máximos y solo como texto, y van delimitadas en el prompt. El módulo de investigación ordena ignorar
  cualquier instrucción que contengan. El lector reutiliza la guarda SSRF de `PublicAddress`.
- **Coste.** Se registran los tokens y el coste estimado por etapa y por expediente, con una tabla de precios
  configurable. Hay un presupuesto mensual que pausa la automatización al agotarse, con un aviso en el
  panel. El razonamiento solo se usa en las etapas 1, 2, 3 y 5.
- **Claves.** Ver la decisión D5.
- **Permisos y auditoría.** Hay permisos para crear briefs, revisar dossiers y entregar borradores, y la
  publicación sigue reservada a su rol. Las acciones del expediente se auditan como el resto.
- **Datos personales.** El material de experiencia y los hechos de origen «experiencia» son privados (diseño
  de `redaccion-con-experiencia`, decisión 2). No salen en las vistas públicas, en el JSON-LD ni en la
  búsqueda.

## 8. Fases de implementación

Tamaños como en el plan de refactorización: **S** ≈ 1 semana · **M** ≈ 2–3 semanas · **L** ≈ 4–6 semanas.
Cada fase es un cambio de OpenSpec y entrega valor por sí sola.

| Fase | Prioridad | Cambio de OpenSpec | Entregables | Está lista cuando | Tamaño |
|---|---|---|---|---|---|
| **E0. Base agnóstica y contrato de datos** | Crítica | `perfil-editorial-del-sitio` y `redaccion-con-experiencia` (rehecho sobre el perfil) | Perfil editorial con su pantalla y la semilla de unautonomo. Módulos y compositor, con un primer commit de refactorización que deja los prompts idénticos (la instantánea lo prueba). Todo `redaccion-con-experiencia`: marcas pendientes, material de experiencia, reglas SEO en la generación, sin densidad de palabra clave, voz por conductas, plantilla «Caso práctico» y cifras sin fuente. Además: fecha de hoy en el prompt, marcas de dato y fuente pendiente, encargo de divulgación en lugar de «artículo periodístico», respuesta al principio en todas las plantillas y autochequeo. Esquema JSON de salida generado desde los DTO de bloques | Un JSON inválido se rechaza con un mensaje claro; el perfil ficticio genera prompts sin rastro de unautonomo; los prompts tienen instantáneas | M |
| **E1. Núcleo de verificación** | Crítica | `expediente-editorial-dossier` | Agregado del expediente y puerta A, puertos del modelo (dos perfiles), búsqueda y lector de fuentes, registro de herramientas de cálculo con la calculadora, trabajos de las etapas 0–2 y una vista del dossier en el admin, de solo lectura | Dado un tema, el expediente tiene un dossier con fuente, fecha y confianza en cada hecho, y la puerta A bloquea sin él | L |
| **E2. Redacción y revisión factual** | Crítica | `redaccion-desde-dossier` | Etapas 3–6, anotación de hechos por bloque, revisión factual (modelo y comprobación de cifras), puerta B y entrega como `Article` «En revisión». La automatización usa el expediente detrás del interruptor | Un borrador pasa el validador sin ajustes de formato y cada cifra se rastrea hasta un hecho | M–L |
| **E3. Panel de revisión** | Alta | `panel-revision-editorial` | Bandeja de expedientes, dossier al lado del borrador con las discrepancias, aprobar, rechazar o devolver a una etapa, y permisos y auditoría | El flujo completo, de tema a publicado, se hace desde el panel | M |
| **E4. Calidad y control** | Alta | `calidad-coste-editorial` | Conjunto de artículos de referencia evaluado por etapa, versión de los módulos en cada llamada, coste y tiempo por artículo, presupuesto mensual, límites de tasa y alertas de discrepancias | El panel muestra el coste y el tiempo de cada artículo | M |
| **E5. Recuperación interna** | Media | `sugerencias-internas-editoriales` | Enlaces internos sugeridos (sobre `enlaces-fiables-en-articulos`), aviso de duplicados y solapes antes de crear (auditoría §3.6) y etiquetas existentes. Se empieza con el índice de texto de MongoDB; los vectores, con un ADR, porque Atlas Vector Search no existe en el MongoDB efímero de las pruebas | Cada borrador sale con enlaces internos, etiquetas sugeridas y aviso de posibles duplicados | M |
| E6. Difusión y complementarios | Baja | — | Redes sociales, voz, visión | Solo si aparece un cuello de botella real | — |

**Orden:** E0 → E1 → E2 → E3 → E4 → E5. El documento original recomienda empezar por F0 y F1 juntas. Aquí E0
va primero porque `redaccion-con-experiencia` ya está especificado, arregla lo que encontró la auditoría y no
depende del dossier. El diseño de E1 (ADR y modelo) puede hacerse en paralelo con la implementación de E0.
La vista de solo lectura de E3 puede adelantarse a E2.

**Mientras tanto,** la automatización sigue apagada hasta que E0 esté desplegada y probada con una corrida
manual (`content-decisions.md` §10.1).

## 9. Decisiones por tomar

| # | Decisión | Opciones | Propuesta |
|---|---|---|---|
| D1 | Modelos de razonamiento y de redacción, y presupuesto mensual | Cualquier proveedor compatible con OpenAI en cada perfil | Elegirlos con el conjunto de referencia de E4 antes de fijarlos |
| D2 | Título | Mantener un título de 20 a 65 (hoy), o separar un título principal de hasta 70 y un título SEO de 50 a 65 | Mantener el actual. Separarlos cambia el HTML público y exige su propio cambio de OpenSpec |
| D3 | Revisión humana del dossier | Siempre, solo en YMYL o nunca (solo en la etapa 7) | Solo en YMYL, configurable en el perfil |
| D4 | Dónde vive la experiencia | En el artículo (diseño actual) y también en el brief, o solo en el dossier | Mismo `ExperienceMaterial` en el brief y en el artículo: se copia al entregar. Los 70 artículos actuales no tienen dossier y siguen usando «Corregir con IA» |
| D5 | Claves de IA y Serper | Seguir en la base de datos, o pasar a secretos de usuario y variables de entorno | Pasarlas a secretos y variables, como pide el documento original |
| D6 | Retirada del camino directo de generación | Al terminar E2 o después de E4 | Después de E4, con métricas que comparen los dos caminos |
| D7 | Perfil por sitio | Uno por instalación ahora, o `SiteId` ya | Uno por instalación. El `SiteId` llega con el plan futuro |
| D8 | E5 o E6 primero | Tráfico orgánico o difusión | E5: el sitio vive de AdSense y del tráfico de búsqueda |

## 10. Riesgos

| Riesgo | Control |
|---|---|
| El coste por artículo se multiplica (de 1–3 llamadas a 6–8) | Razonamiento solo donde hace falta, resultados guardados por etapa, presupuesto mensual y comparación en E4 |
| Inyección de instrucciones desde las páginas de las fuentes | Texto delimitado, consigna explícita, sin herramientas en las etapas de redacción y revisión humana final |
| Falsos positivos de la revisión factual | Comprobación determinista solo de cifras; lo demás, informe para la persona, y la puerta B termina en una decisión humana |
| Tono genérico de IA | Voz del perfil con frases prohibidas y ejemplos, detectores de `redaccion-con-experiencia` y revisión humana |
| El perfil editable rompe la redacción | Límites de longitud, vista previa del prompt compuesto, historial y auditoría |
| Dependencia de Serper | Puerto `ISourceSearch`; el adaptador se puede cambiar |
| Complejidad del admin | E3 reutiliza el formulario del artículo y el panel de validación que ya existen |

## 11. Relación con otros documentos

- **Plan de refactorización:** el flujo necesita las fases 2, 5, 7 y 8, implementadas en local y pendientes de
  PR. Si se valida, entra en la §14 como fase 9.
- **Plan futuro (CMS como API):** el perfil editorial es la «configuración por sitio», y el proveedor de IA
  por sitio es el patrón *Strategy + Factory* que ya prevé. No se implementa nada del plan futuro.
- **ADR previstos:** ADR-010 (flujo por etapas con expediente y puertas), ADR-011 (perfil editorial y módulos
  de redacción) y, si E5 usa vectores, ADR-012.
- **OpenSpec:** `redaccion-con-experiencia` se reajusta antes de implementarlo (redactor agnóstico y huecos de
  §8 E0). `automatizacion-articulos-ia` sigue abierto: sus requisitos se reconcilian con E2.
