# Auditoría de contenido SEO: revisión editorial

- **Estado:** provisional (auditoría editorial acotada; sin datos de Search Console ni analítica).
- **Fecha de la evidencia:** 12 de diciembre de 2026.
- **Ámbito:** los 70 artículos publicados de unautonomo.com (inventario completo por el CMS), con lectura
  detallada de 8 artículos de muestra, la portada, una categoría, Quiénes somos, las dos fichas de autor y la
  calculadora solar.
- **Locale:** español de España (`lang="es"`, `inLanguage: es-ES`).
- **Responsable de la revisión siguiente:** dirección editorial de unautonomo (persona por designar).
- **Decisiones y prioridades:** [content-decisions.md](content-decisions.md).

## 1. Fuentes de la evidencia

| Fuente | Qué aporta | Límite |
|---|---|---|
| MCP del CMS: `content_health` (take=200) | Problemas de los 70 publicados: enlaces internos rotos, títulos, resúmenes, alt de portada, huérfanos | Usa umbrales fijos de caracteres (65/160); aquí se tratan como señal, no como regla |
| MCP del CMS: `articles_search`, `categories_list` | Inventario, fechas, autoría, categorías | Las fechas son las del CMS |
| Capturas HTML de producción con `curl` (12/12/2026) | Título, metadescripción, canonical, H1/H2, JSON-LD, enlaces externos, texto visible | HTML del servidor; no se revisó el renderizado móvil |
| Comprobación de 3 URL rotas en producción | Las tres devuelven 404 | Muestra, no las 20 |
| Descarga de los 70 artículos publicados (12/12/2026) y pasada automática | Longitud de títulos y resúmenes, tuteo, marcas de experiencia, fugas del prompt, enlaces externos, menciones en USD | Heurística por palabras clave: señala, no juzga el texto |
| Prompts y reglas del repositorio (`Infrastructure/Ai/*`, `GeneratedArticleValidator`, `SeoRules`, skill `dominio`) | Qué se le pide a la IA y qué se valida | No incluye los valores guardados en el admin de producción |
| Búsqueda web sobre la deducción del IRPF | Vigencia y tramos actuales | Ver fuentes en §6; requiere revisión de una persona con criterio fiscal |

La herramienta `seo_audit_url` del MCP falló (`Site:BaseUrl` sin configurar en ese entorno), por eso se
descargaron las páginas directamente.

Huellas SHA-256 (primeros 16 caracteres) de las capturas usadas, guardadas fuera del repositorio:

| Captura | Huella |
|---|---|
| `/articulos/deduccion-en-el-irpf-por-placas-solares-requisitos-y-como-aplicarla` | `3115f207bb45fe11` |
| `/articulos/los-mejores-precios-de-kit-solares` | `75ba324676621c0d` |
| `/articulos/mejores-comercializadoras-para-vender-excedentes-solares` | `feb61304d04bf0f7` |
| `/articulos/subvenciones-para-placas-solares-por-comunidad-autonoma-todo-lo-que-necesitas-saber` | `441027110efcb7ab` |
| `/articulos/placas-solares-en-madrid-ayudas-bonificaciones-y-tramites` | `80d7c7a53abb11b3` |
| `/articulos/huawei-vs-fronius-vs-growatt-vs-solax-cual-es-mejor-para-autoconsumo` | `e94ee90989a399de` |
| `/articulos/cuanta-energia-produce-una-placa-de-450-w-al-dia` | `5bfc66234906d50f` |
| `/articulos/cuanto-tie-tardan-en-amortizarse-las-placas-solares-en-una-vivienda` | `ad230f5746415d3f` |
| `/` · `/categoria/placas-solares` · `/quienes-somos` · `/calculadora-solar` | `f98c00ef8b97424e` · `63fe179ae464e721` · `2de9353e974cb64c` · `02f65d6dd6c2c7ac` |

## 2. Lo que funciona

- **Plantilla técnica sana.** Todas las páginas revisadas tienen título, metadescripción (el resumen del
  artículo), canonical propia, `lang="es"`, un solo H1, migas y JSON-LD `NewsArticle` con autor, fechas,
  editor e imagen. `robots.txt` solo bloquea `/admin` y el índice de sitemaps lista los 70 artículos.
- **La calculadora solar es el activo más original del sitio.** Explica el método (días tipo horarios, PVGIS,
  25 años de cuentas), da rangos en vez de una cifra, muestra un ejemplo calculado y avisa de que no es un
  presupuesto. Es exactamente la evidencia propia que les falta a los artículos.
- **Hay artículos con método transparente.** «¿Cuánta energía produce una placa de 450 W al día?» enseña la
  fórmula (HSP × 0,45 kW × 0,8), una tabla por provincia coherente con ella y enlaza PVGIS y CIEMAT.
- **Quiénes somos** declara el propósito, el equipo y cómo se trabaja (BOE, IDAE, convocatorias, ordenanzas;
  cifras orientativas).
- La estructura de los artículos es navegable: índice «En este artículo», H2 descriptivos, tablas y una
  sección de preguntas frecuentes.

## 3. Problemas encontrados

### 3.1 Afirmaciones fiscales incorrectas o caducadas en un tema YMYL (crítico)

El artículo de la **deducción en el IRPF** contradice la norma vigente según las fuentes de §6:

| Lo que dice el artículo | Lo que indican las fuentes | Estado |
|---|---|---|
| La instalación debe acabar «antes del 31 de diciembre de 2025» | Prorrogada para viviendas hasta el 31/12/2026 y para edificios hasta el 31/12/2027 (RDL 7/2026, según la AEAT) | Caducado |
| El 40 % «se reserva para la instalación de paneles solares y baterías» | El 40 % exige reducir al menos un 30 % el consumo de energía primaria no renovable o subir a letra A o B, acreditado con certificados energéticos de antes y después | Incorrecto |
| El 60 % tiene un límite de «15.000 € anuales» | 5.000 € de base al año con un máximo acumulado de 15.000 € | Incorrecto |
| Límite del «15 % de la base liquidable» o «40 % si se trata de obras de mejora» | No aparece en las fuentes consultadas | Sin fuente; probable invención |
| Se aplica a segundas residencias del propietario | Las deducciones del 20 % y 40 % se refieren a vivienda habitual o alquilada (o en expectativa de alquiler) | Probablemente incorrecto |
| El exceso del 40 % se aplica en los tres ejercicios siguientes | El arrastre de cantidades corresponde al tramo del 60 % | Probablemente incorrecto |
| No menciona los certificados de eficiencia energética | Son obligatorios antes y después de la obra | Omisión material |

Además, el ejemplo práctico (9.000 € → 3.000 € de deducción) da por hecho que cualquier instalación solar
alcanza el 40 %. Un lector puede tomar una decisión económica basándose en esto.

**Riesgo de contagio:** «Placas solares en Madrid» repite la idea de «una deducción por obras de mejora…
del 20 % o más», y la ficha de «Subvenciones por comunidad autónoma» enlaza a este artículo como referencia.
Hay que revisar todas las páginas que hablan del IRPF (al menos: IRPF, subvenciones, Madrid y las 9 guías
autonómicas).

### 3.2 Página fuera de mercado: «Los mejores precios de kit solares» (crítico)

El artículo analiza una oferta en **dólares, pagada por Zelle, con un inversor de 110–220 V** y cita el
crédito fiscal federal de Estados Unidos (ITC). Nada de eso sirve a un lector de España: no hay precios en
euros, ni IVA, ni ayudas españolas, ni la normativa de instalación española. Otros problemas:

- La tabla «basada en datos de mercado de 2025» no cita ninguna fuente; los kits «básico» y «premium» son
  genéricos.
- Llama a SEIA «Asociación Solar de la Industria Fotovoltaica» (es la Solar Energy Industries Association de
  EE. UU.) y cita a la AIE sin enlace.
- Repite la frase «mejores precios de kit solares» 8 veces, con giros forzados («relevantes para los mejores
  precios de kit solares»).
- El título promete «los mejores precios» y el cuerpo solo analiza una oferta de un vendedor desconocido.
- Recomienda pagar por Zelle «verificando la reputación del vendedor»: un consejo de pago arriesgado para un
  portal de divulgación.

Es la primera entrada del sitemap del blog por fecha de actualización y aparece en «Lo último».

### 3.3 Comparativas comerciales sin fuentes ni fecha (alto)

«**Mejores comercializadoras para vender excedentes solares**» atribuye a Naturgy, Iberdrola, Endesa, Repsol
y Holaluz un precio de compensación concreto (0,10–0,12 €/kWh), nombres de tarifa y valoraciones del
servicio al cliente. La página no tiene **ningún enlace externo** a las tarifas, y la fecha de los datos es
«a fecha de redacción». También mezcla «vender» excedentes con la compensación simplificada, que no es una
venta. Es una afirmación comparativa sobre empresas con nombre: necesita fuente y fecha por fila, o hay que
retirarla.

«**Huawei vs Fronius vs Growatt vs Solax**» da eficiencias máximas por marca (98,6 %, 98,2 %…) sin enlazar
las fichas técnicas y apoya parte del análisis en «la experiencia de instaladores recogida en foros
especializados». Las cifras pueden ser correctas, pero no se pueden comprobar.

El mismo patrón probablemente se repite en las otras comparativas: baterías Huawei/BYD/Pylontech, empresas de
autoconsumo colectivo, tarifas con batería virtual, «cuánto pagan por kWh». No se han leído en esta pasada.

### 3.4 Contenido de ayudas genérico que no responde a la pregunta (alto)

«**Subvenciones para placas solares por comunidad autónoma**» no menciona ninguna convocatoria concreta,
importe, plazo ni enlace a un boletín autonómico. La tabla describe cuatro comunidades con vaguedades
(«incentivos para autoconsumo y almacenamiento»). El ejemplo de Sevilla supone un 30 % «si la convocatoria lo
subvenciona». Quien busca «subvenciones placas solares [comunidad]» quiere saber si hay una ayuda abierta hoy,
de cuánto y dónde pedirla; la página no lo dice. La frase exacta del título se repite 10 veces.

Las 9 **guías autonómicas** siguen la misma plantilla (precios, ayudas, trámites) y comparten el enlace roto a
`/articulos/en-cuanto-tiempo-se-amortizan-…`. En la de Madrid:

- «Bonificación del 50 % del IBI durante 3 años en Madrid capital… debe solicitarse cada año»: sin enlace a la
  ordenanza fiscal. Hay que verificarlo.
- «1,5–2 m² por cada 250 W»: un dato de paneles antiguos; con placas actuales de 400–450 W ocupa unos 2 m² por
  placa.
- La frase «placas solares en Madrid» aparece 11 veces.

### 3.5 Enlaces internos rotos en casi todo el blog (alto, arreglo barato)

`content_health` señala enlaces internos rotos en **52 de los 70 artículos** (y otros 5 no tienen ningún enlace interno). Son al menos **20 URL de destino**
distintas, y todas son variantes antiguas o propuestas del slug de un artículo que **sí existe**. Por ejemplo,
`/articulos/placas-solares-en-pisos-y-aticos-es-posible-instalarlas` debería llevar a
`/articulos/es-posible-instalar-placas-solares-en-pisos-y-aticos`. Tres de ellas se comprobaron en
producción y devuelven 404. La tabla completa está en
[content-decisions.md §2](content-decisions.md#2-correspondencia-de-los-20-enlaces-rotos).

Consecuencias: el lector llega a un 404 desde el cuerpo del texto, se pierde el enlazado temático entre
artículos relacionados y **23 artículos no reciben ningún enlace interno** desde otros publicados (huérfanos
según `content_health`), entre ellos piezas clave como amortización, orientación, pisos y áticos, trámites
de legalización o excedentes por comercializadora.

### 3.6 Canibalización y solapes entre artículos (medio)

Hay grupos de artículos que responden a la misma pregunta con otras palabras, sin una página principal clara:

| Necesidad del lector | Artículos que compiten |
|---|---|
| ¿Cuándo se amortizan / cuánto ahorro? | cuánto tardan en amortizarse · rentabilidad con ejemplos reales · cuánto se ahorra en la factura · calculadora solar |
| ¿Me compensa una batería? | merece la pena instalar baterías · en cuántos años se amortiza una batería · cuánto cuesta por kWh · batería virtual vs física |
| ¿Qué batería necesito? | qué capacidad necesito según mi consumo · forma correcta de dimensionar baterías |
| ¿Dónde compenso o vendo excedentes? | mejores comercializadoras · cuánto pagan por kWh · PVPC o comercializadora · tarifa con batería virtual · compensación de excedentes |
| Seguro | seguro para placas: coberturas y precio · granizo, nieve o tormentas: qué cubre el seguro |
| Comunidad de vecinos | autoconsumo colectivo · mayorías en junta · modelo de acta · costes y reparto · zonas comunes |

Los grupos de comunidad de vecinos y excedentes pueden convivir si cada artículo tiene un trabajo distinto y se
enlazan entre sí. Los de amortización, batería y seguro se solapan de verdad.

### 3.7 Señales de confianza y autoría (medio, requiere decisión del propietario)

- **30 de 70 artículos** los firma «Grupo de Redactores de unautonomo», sin persona responsable ni revisor.
  Incluye comparativas de producto y la pieza de kits.
- **40 artículos** los firma «Kely Pantoja, periodista especializada en energía y autoconsumo». El proyecto
  genera borradores con IA y exige revisión humana. **No se puede comprobar desde fuera** si esa persona
  redacta o revisa los textos ni con qué credenciales. Si la ficha no describe con exactitud su papel, es un
  riesgo de confianza. Lo tiene que confirmar el propietario.
- Varios artículos dicen «hemos comparado», «analizamos» o «contrastamos experiencias de instalación», pero no
  muestran pruebas propias (fotos, mediciones, facturas, presupuestos reales).
- **Fechas:** las 9 guías autonómicas muestran publicación entre el 1 y el 26 de octubre de 2026, pero su id
  de MongoDB indica que el registro se creó hacia el 6 de noviembre. Además, casi todo el blog se
  «actualizó» en lote el 25 y el 30 de noviembre, con minutos de diferencia entre artículos. Si esas fechas no
  reflejan una publicación anterior real o cambios de fondo, «Actualizado el…» y `dateModified` dan una
  frescura que el texto no tiene (el IRPF sigue diciendo 2025).
- Quiénes somos promete «lo actualizamos cuando cambian las ayudas, los precios o la normativa»: el caso del
  IRPF lo incumple.

### 3.8 Calidad del texto y metadatos (medio/bajo)

- **Errata en un título y un slug:** «¿Cuánto **tie** tardan en amortizarse…» (`/articulos/cuanto-tie-tardan-…`).
- **Repetición mecánica de la palabra clave** en las páginas de muestra (8–11 veces la frase exacta del
  título en unas 1.700 palabras), con frases de relleno que repiten el título en vez de aportar.
- **Títulos largos con coletilla:** 34 títulos superan los 65 caracteres y otros 30 no caben con
  « - unautonomo». No hay que recortar por contar caracteres: lo útil es que la primera parte diga el tema y
  la promesa (por ejemplo, «Modelo de acta para aprobar placas solares en la comunidad» en vez de las 101
  letras actuales).
- **Resúmenes (metadescripciones)** de 162–275 caracteres en 43 artículos. Muchos empiezan por
  «Descubre…» o «Analizamos…» sin un dato concreto. Los buenos (450 W, kits) dicen qué se calcula o analiza.
- **Las 70 portadas no tienen texto alternativo.**
- Topónimos: «La Coruña» y «Bilbao» como «provincias» en la tabla de producción (lo correcto es A Coruña y
  Bizkaia).
- En el título del artículo «Huawei vs Fronius…», «¿Cual» va sin tilde.
- La portada tiene como H1 la marca («unautonomo») y la categoría usa «Placas solares · 12 artículos». No es
  grave, pero el H1 de la portada podría decir qué es el sitio.

### 3.9 Los artículos frente a las reglas del propio proyecto (alto)

Pasada automática por los 70 artículos publicados (HTML de producción, 12/12/2026) contra las reglas que el
proyecto ya tiene escritas. Las reglas están en el código y la documentación del repositorio: no hay un
documento de estilo editorial aparte.

| Regla del proyecto | Dónde está | Cumplen | No cumplen |
|---|---|---|---|
| Título entre 20 y 65 caracteres | `Application/Seo/SeoRules.cs`, `docs/operacion/panel-seo.md` | 36 | **34** (media: 66 caracteres; el más largo, 101) |
| Título que quepa con « - unautonomo» en unos 600 px | Mismo sitio (`SearchSnippet`) | 6 | **30** más, además de los 34 anteriores |
| Resumen (es la metadescripción pública) entre 70 y 160 caracteres | Mismo sitio | 27 | **43** (hasta 275) |
| Tuteo, frases cortas, verbos concretos (textos de la web) | `.claude/skills/dominio` | Mayoría | **16** artículos casi sin tuteo (menos de 3 marcas por cada 1.000 palabras) |
| Citar fuentes y no inventar cifras de ayudas, precios ni normativa | `.claude/skills/dominio`, instrucciones del MCP | — | **14** sin ningún enlace externo en el cuerpo; ver también §3.1–3.4 |
| Autoría visible, fecha de actualización, fuentes y política editorial (YMYL) | `.claude/skills/dominio` | Autor y fecha sí | No hay política editorial ni revisor visible; ver §3.7 |

**Por qué pasa: el generador no conoce las reglas del panel SEO.** El prompt de
`Infrastructure/Ai/OpenAiCompatibleArticleGenerator.cs`:

- **No pone ningún límite al título.** El validador de artículos generados
  (`Application/Services/GeneratedArticleValidator.cs`) solo comprueba que no esté vacío, y
  `Domain/Content/ContentLimits.cs` admite hasta 250 caracteres.
- Pide un `summary` de hasta 220 caracteres y una `metaDescription` de 140–160, y el validador acepta los
  dos hasta 320. Pero el sitio usa el **resumen** como metadescripción (`Views/Home/Articulo.cshtml`) y la
  automatización solo usa la `metaDescription` si el resumen viene vacío (`ArticleAutomationService.cs`). Es
  decir, la metadescripción bien medida se genera y se tira, y se publica un resumen que puede pasar de 160.
- Pide «densidad natural 1–2 %» de la palabra clave. Esa consigna empuja a repetir la frase exacta del título:
  se observan 8–11 repeticiones por artículo (§3.8).
- El mensaje de sistema dice «redactor editorial senior de un **portal de noticias**», no de un portal de
  divulgación para hogares de España. No fija ni la moneda ni el marco legal español, y el artículo en dólares
  (§3.2) pasó. Además, **otros 5 artículos lo enlazan como referencia** de precios (Felicity, paralelo,
  pisos y áticos, Huawei vs Fronius, baterías).

**Acceso a la información:** tengo acceso completo a los prompts y las reglas del repositorio (generador,
reescritor, corrector, validador, reglas SEO y skill de dominio). **No tengo acceso a los valores guardados en
el admin de producción** (tono, plantilla, palabras por párrafo, secciones activadas): `automation_status` no
los devuelve, y la regla del proyecto prohíbe leer la base de producción fuera de producción. El valor por
defecto del tono en el código es «informativo» (`Domain/Entities/AutomationSettings.cs`). Ese valor se puede
consultar en `/admin` → Automatización.

### 3.10 Tono: el texto anuncia «tono cercano» en vez de serlo (medio)

- El tono pedido (amigable, directo, claro) existe en el sistema como opción «amigable»: tuteo, lenguaje
  natural y frases cortas alternadas. No es el valor por defecto («informativo», tercera persona, sin
  interpelar al lector).
- El resultado es irregular. La media es de 14–18 marcas de tuteo por cada 1.000 palabras, pero varía de 1 a
  41 dentro de la misma firma. Los 16 artículos más impersonales usan fórmulas como «se analiza», «el
  usuario» o «es importante señalar». Algunos son justo los que más dinero mueven: rentabilidad, ahorro en la
  factura, amortización, licencia de obra, normativa, kits, Huawei vs Fronius.
- **El prompt se filtra al texto en 7 artículos:** «te contamos, **con un tono cercano**, todo lo que
  necesitas saber» (IRPF, Andalucía, granizo y seguro, comparar presupuestos), «una guía cercana»
  (subvenciones, comparar presupuestos), «de forma cercana» (cuánto duran) y «una guía práctica y didáctica»
  (programar electrodomésticos). Delata un texto automático y no aporta nada al lector.
- 38 de 70 resúmenes empiezan por «Descubre…», «Analizamos…», «Aprende…», «Te explicamos…» o «Guía
  práctica…». Lo directo es empezar por la respuesta: «Una placa de 450 W produce entre 1,3 y 2 kWh al
  día…».

### 3.11 Experiencia propia: ninguna, y un caso presentado como real sin serlo (crítico)

- **0 de 70 artículos aportan experiencia propia.** No hay ninguna instalación visitada, problema
  diagnosticado, medición, factura o presupuesto real comentado, conversación con un instalador o caso de un
  lector. La búsqueda de marcas de experiencia («instalamos», «medimos», «comprobamos», «nos contó», «un
  lector», «factura real»…) solo encontró una coincidencia, y era retórica: «nos encontramos con un mapa muy
  variado».
- **«Rentabilidad de las placas solares con ejemplos reales»** presenta tres casos como reales («Una vivienda
  unifamiliar en Madrid instaló 3 kWp en 2022… Según datos de la instalación…»; una comunidad en Barcelona en
  2023; una nave en Valencia) sin decir de dónde salen, quién es el propietario ni con qué permiso se publican.
  Las cuentas cuadran, pero nada indica que esas instalaciones existan. Si los casos los inventó el
  generador, el título y el texto engañan al lector en un tema de dinero. Es lo contrario de lo que se busca.
  **Lo debe confirmar el propietario:** si no hay origen documentado, hay que reetiquetarlos como «ejemplo
  hipotético» o quitarlos.
- Las comparativas dicen «hemos comparado» o «contrastamos experiencias de instalación» (§3.7) sin mostrar
  nada de eso.
- **La IA no puede aportar esa experiencia por sí sola.** Pedirle «escribe desde la experiencia» produce
  exactamente lo que se ve en el artículo de rentabilidad: casos verosímiles inventados. La experiencia tiene
  que entrar como material de una persona (lo que pasó, qué problema apareció, cómo se resolvió, con qué
  cifras y fotos). El sistema de redacción debe construir el artículo alrededor de ese material y negarse a
  rellenarlo si falta. Qué se puede hacer ya y qué exige cambiar el sistema está en
  [content-decisions.md §10](content-decisions.md#10-experiencia-propia-y-sistema-de-redacción).
- **El sitio ya tiene una fuente de evidencia propia legítima: la calculadora.** «Lo hemos calculado con
  nuestra calculadora para una casa en Madrid con 80 € de luz: de 7,5 a 16 años» es un dato propio,
  reproducible y con método publicado. Ningún artículo lo usa así.

## 4. Lo que el lector necesita y no encuentra

1. **Ayudas vigentes con nombre, importe, plazo y enlace oficial**, por comunidad y con «comprobado el …».
2. **Precios en euros con IVA y su fuente**, por tamaño de instalación, y una explicación de qué incluye un
   presupuesto.
3. **Datos de comercializadoras con fecha y enlace a la tarifa**, o una metodología para que el lector lo
   compare sin una tabla que caduca.
4. **Conexión con la calculadora:** los artículos de amortización, ahorro, batería y producción deberían
   apoyarse en ella («calcula tu caso») en el texto, no solo en un bloque de plantilla.
5. **Quién responde de cada cifra:** autor y revisor, y la fecha de la última comprobación de los datos.
6. **Experiencia de verdad:** un caso concreto con el problema que apareció, cómo se resolvió y qué costó, o
   al menos un cálculo propio con la calculadora. Hoy no lo tiene ningún artículo (§3.11).

## 5. Límites de esta auditoría

- Se leyeron a fondo 9 de 70 artículos. Los otros 61 solo pasaron por `content_health` y la pasada
  automática de §3.9–3.11 (palabras clave y recuentos), no por una lectura completa. Puede haber marcas de
  experiencia redactadas de una forma que la búsqueda no detecte.
- No hay datos de Search Console, posiciones ni tráfico: la prioridad es editorial (riesgo para el lector y
  coste de arreglarlo), no por impacto medido.
- Las afirmaciones fiscales de §3.1 se contrastaron con fuentes secundarias y una nota de la AEAT. Antes de
  publicar la corrección, una persona con criterio fiscal debe verificarlas en el BOE (DA 50.ª LIRPF y los
  RDL de prórroga).
- No se verificaron una a una las cifras de comercializadoras, eficiencias de inversores, la bonificación del
  IBI de Madrid ni las ayudas autonómicas: están marcadas como «sin fuente», no como falsas.
- No se revisó el renderizado móvil ni la accesibilidad más allá del texto alternativo de las portadas.
- No se generaron espejos `.md` públicos, `llms.txt` ni `sitemap.md`: la regla del proyecto prohíbe cambiar
  el HTML o las URL públicas sin un cambio de OpenSpec. Queda como decisión pendiente en
  [content-decisions.md §7](content-decisions.md#7-decisiones-pendientes-del-propietario).

## 6. Fuentes externas consultadas

- Agencia Tributaria, «Medidas en materia de tributación (Real Decreto-ley 7/2026)»:
  <https://sede.agenciatributaria.gob.es/Sede/todas-noticias/2026/marzo/23/medidas-materia-tributacion.html>
- Ministerio de Vivienda, prórroga de las deducciones por obras de mejora energética (23/12/2024):
  <https://www.mivau.gob.es/el-ministerio/sala-de-prensa/noticias/lun-23122024-1223>
- OCU/Horis, «Deducción IRPF por obras de eficiencia energética 2025-2027»:
  <https://horis.ocu.org/es/nacionales/noticias/Deducci%C3%B3n-IRPF-obras-eficiencia-energ%C3%A9tica/?buildingTypeSlug=vivienda-en-bloque>
- idealista/news, «Prorrogadas las deducciones fiscales por obras de mejora energética» (30/03/2026):
  <https://www.idealista.com/news/fiscalidad/2026/03/30/891068-prorrogadas-las-deducciones-fiscales-por-obras-de-mejora-energetica-de-viviendas-y-edificios>

Ninguna fuente consultada confirma una prórroga para viviendas más allá del 31/12/2026, que vence en 19 días
desde la fecha de esta auditoría.
