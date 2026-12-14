# Auditoría de contenido SEO: decisiones y acciones

- **Estado:** provisional. Son propuestas: no se ha cambiado ningún artículo ni ninguna redirección.
- **Fecha:** 12 de diciembre de 2026.
- **Base:** [content-review.md](content-review.md).
- **Regla del proyecto que manda:** el contenido generado o editado con IA no se publica sin revisión humana.
  Las ediciones por MCP dejan el artículo «En revisión», y una persona lo publica en el admin.

## 1. Acciones priorizadas

La prioridad combina el riesgo para el lector y el coste del arreglo. No hay datos de tráfico que la ponderen.

| ID | Acción | Por qué | Esfuerzo | Responsable | Depende de |
|---|---|---|---|---|---|
| C1 | Corregir ya el artículo del IRPF (brief §3.1) y revisar las frases sobre el IRPF en subvenciones, Madrid y las guías autonómicas | Datos fiscales incorrectos y un plazo caducado; el plazo actual vence el 31/12/2026 | 2–3 h + revisión fiscal | Editor + revisor con criterio fiscal | — |
| C2 | Dar de alta las 20 redirecciones 301 de §2 en `/admin/redirecciones` | Arregla de una vez los enlaces rotos de 52 artículos sin tocar su texto | 30 min | Editor o administrador | — |
| C3 | Decidir qué hacer con «Los mejores precios de kit solares»: reescribirlo para España o retirarlo con una redirección (brief §3.2) | Contenido fuera de mercado (USD, Zelle, 110 V, ITC de EE. UU.) | 3 h si se reescribe; 10 min si se retira | Dirección editorial | Decisión D2 |
| C4 | Poner fuente y fecha por fila en las comparativas con empresas o marcas con nombre, o quitar las cifras (brief §3.3) | Afirmaciones comparativas sin comprobar sobre empresas reales | 1–2 h por artículo | Editor | — |
| C5 | Reescribir «Subvenciones por comunidad autónoma» como un índice de convocatorias vigentes con enlace oficial y «comprobado el…» (brief §3.4) | Hoy no responde a la pregunta del lector | 1 día | Editora de ayudas | — |
| C6 | Corregir la errata del título y el slug «cuanto-tie-tardan…» (§4) | Errata visible en el título, el H1 y la URL | 10 min (la redirección es automática) | Editor | — |
| C7 | Fusionar los solapes de §5.1 (amortización, batería, seguro) | Canibalización; respuestas que se contradicen | 1 día por grupo | Dirección editorial | C2 |
| C8 | Escribir el texto alternativo de las 70 portadas | Accesibilidad; ninguna lo tiene | 2 h | Editor | — |
| C9 | Reescribir los títulos y resúmenes marcados, empezando por los de §4 | Claridad en el resultado de búsqueda | 15 min por artículo | Editor | C1, C3–C5 primero |
| C10 | Quitar las repeticiones mecánicas de la palabra clave al editar cada artículo | Legibilidad; parece texto escrito para buscadores | Dentro de cada edición | Editor | — |
| C11 | Enlazar la calculadora desde el texto de los artículos de amortización, ahorro, batería y producción | Es la evidencia propia del sitio y resuelve el caso del lector | 10 min por artículo | Editor | C7 |
| C12 | Cambio de OpenSpec: que el worker solo enlace slugs publicados y avise de cifras sin fuente. Propuesto en [`enlaces-fiables-en-articulos`](../../openspec/changes/enlaces-fiables-en-articulos/proposal.md) (enlaces) y `redaccion-con-experiencia` (cifras sin fuente) | Evita que el problema de C2 vuelva a aparecer | Cambio de código con pruebas | `backend-implementer` vía `spec-writer` | Decisión D4 |
| C13 | Confirmar el origen de los tres «ejemplos reales» del artículo de rentabilidad; si no hay origen, reetiquetarlos como hipotéticos y cambiar el título | Posibles casos inventados presentados como reales (review §3.11) | 30 min | Dirección editorial | — |
| C14 | Quitar las 7 fugas del prompt («con un tono cercano», «una guía cercana»…) y los resúmenes que empiezan por «Descubre…» | El texto anuncia el tono en vez de tenerlo | 5 min por artículo | Editor | — |
| C15 | Poner el tono «amigable» en `/admin` → Automatización si no lo está ya | Es el tono pedido y existe en el sistema | 1 min | Administrador | — |
| C16 | Añadir experiencia propia real a los artículos prioritarios con la plantilla de §10.2 | Es lo que más diferencia al sitio; hoy no la tiene ninguno | 1–2 h por artículo con material | Editor + quien aporte el caso | Material real (D7) |
| C17 | Cambio de OpenSpec [`redaccion-con-experiencia`](../../openspec/changes/redaccion-con-experiencia/proposal.md) (§10.3), redactado y sin implementar | Que los próximos artículos nazcan con la experiencia, el tono, el título y el resumen correctos | Cambio de código con pruebas | `spec-writer` → `backend-implementer` + `razor-blazor-implementer` | D4, D7 |

## 2. Correspondencia de los 20 enlaces rotos

> **14/12/2026:** aplicada en el texto de los artículos (104 enlaces en 52 artículos, ver C2 en [correcciones-admin.md](correcciones-admin.md)). Las redirecciones de abajo ya no hacen falta para los enlaces internos.

Todas las URL rotas son variantes de artículos publicados. Con estas redirecciones manuales
(`/admin/redirecciones`, ver `docs/operacion/redirecciones.md`) los enlaces vuelven a funcionar sin editar los
52 artículos. Después conviene corregir el enlace en el texto cuando se edite cada artículo, para que no
dependa de la redirección.

| Dirección antigua (`/articulos/…`) | Destino (`/articulos/…`) |
|---|---|
| `la-mejor-tarifa-solar-con-bateria-virtual-comparativa-de-4-opciones` | `aprende-a-elegir-la-mejor-tarifa-solar-con-bateria-virtual` |
| `inversor-hibrido-o-de-red-diferencias-y-cuando-conviene-cada-uno` | `cuando-conviene-un-inversor-hibrido-o-de-red` |
| `orientacion-e-inclinacion-ideal-de-las-placas-en-tejado-inclinado-plano-o-de-teja` | `cual-es-la-mejor-orientacion-e-inclinacion-para-las-placas-solares` |
| `placas-bifaciales-merecen-la-pena-en-una-vivienda` | `son-una-buena-opcion-las-placas-bifaciales-para-una-vivienda` |
| `conexion-en-paralelo-de-paneles-solares-guia-comparativa-de-configuraciones` | `conexion-en-paralelo-de-paneles-solares` |
| `los-mejores-precios-de-kit-solares-analisis-de-una-oferta-de-3-kw-por-2300-usd` | `los-mejores-precios-de-kit-solares` (revisar si se retira, ver C3) |
| `merece-la-pena-instalar-baterias-solares-en-casa-en-2026` | `merece-la-pena-instalar-baterias-solares-en-casa` |
| `se-suman-los-aportes-energeticos-reales-de-cada-fuente-la-clave-para-dimensionar-baterias-en-instalaciones-renovables` | `cual-es-la-forma-correcta-para-dimensionar-baterias-en-instalaciones-renovables` |
| `mejores-inversores-solares-para-autoconsumo-huawei-vs-fronius-vs-growatt-vs-solax` | `huawei-vs-fronius-vs-growatt-vs-solax-cual-es-mejor-para-autoconsumo` |
| `voltinela-inversores-como-dos-felicity-solar-de-8-kw-y-baterias-de-litio-de-280-ah-garantizan-16-kw-en-el-hogar` | `como-dos-felicity-solar-de-8-kw-y-baterias-de-litio-de-280-ah-garantizan-16-kw-en-el-hogar` |
| `tramites-para-legalizar-una-instalacion-de-autoconsumo-guia-completa` | `tramites-para-legalizar-una-instalacion-de-autoconsumo` |
| `placas-solares-en-pisos-y-aticos-es-posible-instalarlas` | `es-posible-instalar-placas-solares-en-pisos-y-aticos` |
| `huawei-luna2000-vs-byd-vs-pylontech-comparativa-real` | `comparando-huawei-luna2000-vs-byd-vs-pylontech-cual-es-mejor` |
| `mejores-comercializadoras-para-vender-excedentes-solares-comparativa-y-guia-para-acertar` | `mejores-comercializadoras-para-vender-excedentes-solares` |
| `como-comparar-presupuestos-de-placas-solares-sin-que-te-engañen` | `como-comparar-presupuestos-de-placas-solares-sin-que-te-enganen` |
| `en-cuanto-tiempo-se-amortizan-las-placas-solares-factores-plazos-y-calculo` | `cuanto-tardan-en-amortizarse-las-placas-solares-en-una-vivienda` (slug corregido en C6; si C6 no se hace, `cuanto-tie-tardan-…`) |
| `tarifa-de-luz-con-placas-solares-pvpc-vs-mercado-libre` | `pvpc-o-una-tarifa-de-comercializadora-electrica-cual-te-conviene` |
| `cuanto-pagan-por-kwh-de-excedentes-solares-segun-la-comercializadora` | `cuanto-pagan-por-kwh-de-excedentes-segun-la-comercializadora` |
| `subvenciones-para-placas-solares-por-comunidad-autonoma-todo-que-necesitas-saber` | `subvenciones-para-placas-solares-por-comunidad-autonoma-todo-lo-que-necesitas-saber` |
| `cuanta-energia-produce-una-placa-de-450-w-al-dia-segun-tu-provincia` | `cuanta-energia-produce-una-placa-de-450-w-al-dia` |

Orden recomendado: primero C6 (renombrar el slug con errata, que crea su redirección automática) y después estas
20, para que la de amortización apunte directamente al slug final y no haya cadenas.

**Verificación:** volver a ejecutar `content_health` (deben desaparecer los «Enlace interno roto») y pedir con
`curl -I` tres direcciones antiguas: deben devolver 301 al destino.
**Vuelta atrás:** borrar la redirección en la misma pantalla (el navegador la recuerda un día).

## 3. Briefs de corrección

### 3.1 Deducción en el IRPF por placas solares (C1)

- **URL:** `/articulos/deduccion-en-el-irpf-por-placas-solares-requisitos-y-como-aplicarla`
- **Lector y tarea:** propietario en España que ha instalado o va a instalar placas y quiere saber si puede
  desgravarlas en la renta, cuánto y qué papeles necesita.
- **Respuesta que debe dar en el primer párrafo:** las placas solares desgravan solo si un certificado de
  eficiencia energética de antes y otro de después acreditan la mejora exigida; hay tres tramos (20 %, 40 %,
  60 %) con límites distintos, y el plazo para viviendas acaba el 31/12/2026 salvo nueva prórroga.
- **Registro de afirmaciones:**

| Afirmación | Tipo | Fuente | Revisor |
|---|---|---|---|
| Tramo del 20 %: reducción de al menos un 7 % de la demanda de calefacción y refrigeración, base máx. 5.000 € | Hecho por verificar | DA 50.ª LIRPF (BOE); OCU/Horis | Fiscal |
| Tramo del 40 %: reducción de al menos un 30 % del consumo de energía primaria no renovable o calificación A/B, base máx. 7.500 € | Hecho por verificar | DA 50.ª LIRPF; OCU/Horis | Fiscal |
| Tramo del 60 %: edificios residenciales, 5.000 €/año, máximo acumulado 15.000 €, con arrastre | Hecho por verificar (hay fuentes que lo describen distinto) | DA 50.ª LIRPF | Fiscal |
| Vivienda habitual o alquilada (o en expectativa de alquiler) para el 20 % y el 40 % | Hecho por verificar | DA 50.ª LIRPF | Fiscal |
| Certificados energéticos de antes y después obligatorios | Hecho por verificar | AEAT; OCU/Horis | Fiscal |
| Plazo: viviendas hasta el 31/12/2026; edificios hasta el 31/12/2027 | Hecho por verificar | AEAT, nota del RDL 7/2026 | Fiscal |
| ¿Hay prórroga más allá de 2026? | Desconocido | Revisar el BOE antes de publicar | Fiscal |
| Deducciones autonómicas complementarias | Desconocido por comunidad | Normativa de cada comunidad | Editora de ayudas |

- **Eliminar:** «15 % de la base liquidable», «40 % si se trata de obras de mejora», «se reserva para paneles
  y baterías», la aplicación a segundas residencias de uso propio, el arrastre del 40 % y el plazo de 2025.
- **Ejemplo práctico:** rehacerlo con un caso que cumpla el requisito de certificado, indicando la letra
  energética de antes y de después. Si no hay un caso verificable, presentarlo como hipotético y decir qué
  condición se supone.
- **Enlaces internos:** subvenciones por comunidad, bonificación del IBI, bonificación del ICIO, calculadora
  solar.
- **Título propuesto:** `Deducción del IRPF por placas solares en 2026: tramos, requisitos y plazo`
- **Metadescripción propuesta:** `Las placas solares desgravan en la renta solo si un certificado energético
  acredita la mejora. Tramos del 20, 40 y 60 %, límites, papeles y plazo hasta el 31/12/2026.`
  (Solo con el visto bueno del revisor fiscal y comprobado el plazo en el BOE.)
- **Aceptación:** cada cifra lleva enlace a la norma o a la AEAT; muestra «Datos comprobados el [fecha]»; un
  revisor fiscal da el visto bueno; se actualizan también las frases sobre el IRPF en subvenciones, Madrid y
  las 9 guías autonómicas.

### 3.2 «Los mejores precios de kit solares» (C3)

Hay dos opciones; decide la dirección editorial (D2):

- **A. Retirar.** Pasar el artículo a borrador y redirigir su URL (y la variante con `…-2300-usd`) a la guía
  «Cuánto cuesta instalar placas solares en una casa». Es lo más rápido y elimina el riesgo.
- **B. Reescribir para España.** Lector: hogar español que valora un kit solar (con o sin instalación) frente
  a una instalación a medida.
  - Necesita precios en euros con IVA de fuentes con fecha (catálogos de distribuidores españoles o el
    informe de una asociación del sector). Hoy no hay ninguno en el registro: **[FALTA FUENTE DE PRECIOS]**.
  - Qué incluye un kit y qué no (legalización, boletín, estructura, transporte).
  - Kits enchufables de balcón frente a instalaciones legalizadas (enlazar trámites de legalización).
  - Señales de alerta en ofertas: pagos por transferencia a particulares, ausencia de certificados IEC 61215
    o 61730, ausencia de garantía en España.
  - Quitar todo lo de USD, Zelle, 110 V, ITC y SEIA.
  - **Título propuesto:** `Kits solares en España: qué incluyen, qué cuestan y cuándo compensan`
  - **Metadescripción propuesta:** `Qué trae un kit solar, qué queda fuera del precio (legalización,
    estructura, instalación) y cómo detectar una mala oferta antes de comprar. Precios en euros con IVA y
    fuente.` (La última frase solo si se consiguen los precios con fuente.)

### 3.3 Comparativas con empresas o marcas con nombre (C4)

Se aplica primero a «Mejores comercializadoras para vender excedentes solares» y a «Huawei vs Fronius vs Growatt
vs Solax», y después al resto de comparativas.

- Cada fila con una cifra (precio €/kWh, eficiencia, garantía) lleva un enlace a la página oficial de la
  tarifa o a la ficha técnica y la fecha en que se consultó. Si no se encuentra, la cifra se quita.
- Las valoraciones del servicio al cliente se quitan o se apoyan en una fuente identificable.
- Separar con claridad «compensación simplificada» (descuento en la factura con tope mensual) de «venta» de
  excedentes. Corregir el título si hace falta: `Mejores comercializadoras para compensar excedentes solares`.
- Añadir arriba un bloque «Cómo comparamos y cuándo lo comprobamos».
- **Metadescripción propuesta (comercializadoras):** `Comparamos cuánto descuentan Naturgy, Iberdrola, Endesa,
  Repsol y Holaluz por cada kWh de excedente, cómo funciona su batería virtual y qué letra pequeña tienen.
  Datos comprobados en [mes año].` (Solo cuando las cifras tengan fuente.)

### 3.4 Subvenciones por comunidad autónoma (C5)

- **Lector y tarea:** quien quiere saber si hoy hay una ayuda abierta en su comunidad, de cuánto y dónde
  pedirla.
- **Estructura:** respuesta corta («a fecha de [día], estas comunidades tienen convocatoria abierta…»), tabla
  por comunidad (programa, estado: abierta, cerrada o sin convocatoria; importe o porcentaje; plazo; enlace al
  boletín o a la consejería; «comprobado el»), qué pasó con los fondos Next Generation del programa estatal
  de autoconsumo, compatibilidad con el IRPF, el IBI y el ICIO, y enlaces a las 9 guías autonómicas.
- **Registro:** cada fila es un hecho por verificar con su enlace oficial; las comunidades sin dato se
  marcan «sin convocatoria localizada a [fecha]», nunca con una cifra genérica.
- **Quitar:** la tabla genérica actual, el ejemplo de Sevilla con un 30 % supuesto y las 10 repeticiones de la
  frase del título.
- **Título propuesto:** `Subvenciones para placas solares por comunidad autónoma: convocatorias abiertas`
- **Metadescripción propuesta:** `Qué comunidades tienen hoy ayudas abiertas para placas solares y baterías,
  cuánto cubren, hasta cuándo y dónde pedirlas, con enlace al boletín oficial. Comprobado el [fecha].`
- **Mantenimiento:** revisión mensual con dueño asignado (D3).

## 4. Títulos y resúmenes propuestos (primer lote)

Solo para páginas cuyo contenido no depende de C1–C5. Cada propuesta usa solo hechos que ya están en la página.

| URL (`/articulos/…`) | Título propuesto | Metadescripción propuesta |
|---|---|---|
| `cuanto-tie-tardan-en-amortizarse-…` → slug nuevo `cuanto-tardan-en-amortizarse-las-placas-solares-en-una-vivienda` | `¿Cuánto tardan en amortizarse las placas solares en una vivienda?` | `De qué depende el plazo de retorno de unas placas solares (coste, producción, autoconsumo y ayudas), con un ejemplo práctico y un enlace para calcular tu caso.` |
| `modelo-de-acta-para-aprobar-una-instalacion-solar-…` | `Modelo de acta para aprobar placas solares en la comunidad` | `Qué debe recoger el acta de la junta para aprobar una instalación solar en el edificio, qué mayoría hace falta y un ejemplo de redacción.` |
| `cuanto-cuesta-una-bateria-solar-para-vivienda-por-kwh-…` | `Cuánto cuesta una batería solar para casa por kWh` | `Precio por kWh de las baterías solares domésticas, qué lo encarece (química, marca, instalación) y cómo elegir la capacidad sin pagar de más.` |
| `cuanta-energia-produce-una-placa-de-450-w-al-dia` | (mantener) | `Una placa de 450 W produce entre unos 1,3 y 2 kWh al día según la provincia. Tabla por provincia, la fórmula del cálculo y un ejemplo en Madrid y A Coruña.` |
| `huawei-vs-fronius-vs-growatt-vs-solax-…` | `Huawei, Fronius, Growatt o Solax: qué inversor elegir para autoconsumo` | (después de C4) |

Población de comprobación de unicidad: los 70 títulos y resúmenes publicados. Ninguna propuesta repite otro
título. El rango de la página de 450 W sale de su propia tabla: de 1,30 kWh (Bilbao, que debería figurar como Bizkaia)
a 1,98 kWh (Almería).

## 5. Estructura de contenidos

### 5.1 Fusiones propuestas (C7)

| Grupo | Página que se queda | Se fusionan en ella (con 301) |
|---|---|---|
| Amortización y ahorro | `cuanto-tardan-en-amortizarse-…` (con la calculadora en el texto) | `rentabilidad-de-las-placas-solares-con-ejemplos-reales` aporta sus ejemplos; `cuanto-se-ahorra-en-la-factura-…` se mantiene solo si se centra en la factura (porcentaje de ahorro por perfil) y no en el plazo |
| ¿Compensa una batería? | `merece-la-pena-instalar-baterias-solares-en-casa` | `en-cuantos-anos-se-amortiza-una-bateria-solar-…` |
| Dimensionar la batería | `que-capacidad-de-bateria-necesito-segun-mi-consumo` | `cual-es-la-forma-correcta-para-dimensionar-baterias-…` |
| Seguro | `seguro-para-placas-solares-coberturas-y-precio-medio` | `placas-solares-y-granizo-nieve-o-tormentas-…` como sección |

Antes de fusionar, comparar en Search Console qué URL recibe impresiones para cada consulta (D5). Si los datos
contradicen la tabla, se queda la que ya posiciona.

### 5.2 Grupos que se mantienen, con enlaces entre sí

- **Excedentes:** compensación de excedentes (qué es) → PVPC o comercializadora (qué tarifa) → mejores
  comercializadoras (con quién) → cuánto pagan por kWh (datos) → tarifa con batería virtual. Cada uno enlaza al
  siguiente y al anterior.
- **Comunidad de vecinos:** autoconsumo colectivo (cómo funciona) → mayorías en junta → modelo de acta →
  costes y reparto → zonas comunes → empresas de autoconsumo colectivo.
- **Guías autonómicas:** cada guía enlaza a subvenciones por comunidad, IRPF, IBI e ICIO, y a la calculadora
  con su provincia.

## 6. Autoría y fechas

Propuestas que dependen del propietario (D1):

- Cada artículo con cifras de ayudas, fiscalidad o precios muestra una línea «Revisado por [persona] el
  [fecha]», con una persona real que se haga responsable.
- La ficha de autor describe con exactitud el papel de cada firma (redacción, edición o revisión) y si el
  borrador se generó con IA. «Grupo de Redactores» debería nombrar a quien edita.
- «Actualizado el…» solo cambia cuando cambia el fondo del texto o un dato, no por guardados en lote.
- Si las fechas de octubre de las guías autonómicas no reflejan una publicación real anterior, corregirlas a la
  fecha en que se publicaron.

## 7. Decisiones pendientes del propietario

| ID | Decisión | Opciones |
|---|---|---|
| D1 | Autoría y revisión | Confirmar quién redacta y quién revisa cada firma; añadir línea de revisor sí o no |
| D2 | Artículo de kits | A: retirar con 301 · B: reescribir para España (necesita fuente de precios) |
| D3 | Dueño del mantenimiento de ayudas | Persona y frecuencia (propuesta: mensual, y siempre en diciembre por los plazos fiscales) |
| D4 | Prevención en el worker (C12) | Abrir cambio de OpenSpec para validar enlaces internos y marcar cifras sin fuente antes de pasar a revisión |
| D5 | Datos de Search Console | Dar acceso o exportar consultas y URL por página para priorizar las fusiones y medir el efecto |
| D7 | De dónde sale la experiencia propia | Instalación propia, instaladores colaboradores, casos de lectores con permiso, presupuestos y facturas reales anonimizados, cálculos con la calculadora. Sin una fuente, C16 no se puede hacer |
| D6 | Espejos Markdown públicos (`llms.txt`, `sitemap.md`, `.md` por artículo) | Es un requisito propio de la skill, no de Google; cambiaría las URL públicas y exige un cambio de OpenSpec. Propuesta: no hacerlo ahora |

## 8. Verificación y medición

- **Tras cada edición:** revisión humana de hechos y marca, comprobación de enlaces (`content_health` sin
  enlaces rotos en ese artículo), lectura del artículo en móvil, comprobación de que el título y el resumen no
  repiten otro de los 70.
- **Tras C2:** `content_health` sin «Enlace interno roto» y tres comprobaciones de 301 con `curl -I`.
- **Medición:** en Search Console, comparar impresiones y CTR por URL 28 días antes y después de cada lote,
  sabiendo que diciembre y enero tienen estacionalidad fiscal. Un cambio en esos datos no prueba que lo haya
  causado la edición sin un grupo de comparación (por ejemplo, las guías autonómicas no editadas).
- Ninguna de estas acciones garantiza posiciones, citas en respuestas de IA ni tráfico; mejoran la exactitud y
  la utilidad de lo que ya hay.

## 9. Siguiente paso de la auditoría

Las siguientes lanes de la auditoría SEO: `seo-technical` (plantilla, `og:type` de los artículos, que hoy es
`website`, rendimiento), `seo-schema` (el `NewsArticle` y la autoría de organización), `seo-images` (alt y
tamaños) y `seo-aeo`/`seo-geo` (respuestas directas y entidades). Esta revisión les sirve de entrada.

## 10. Experiencia propia y sistema de redacción

### 10.1 ¿Se puede aplicar ya?

| Petición | ¿Ya? | Cómo | Límite |
|---|---|---|---|
| Tono amigable, directo y claro | **Sí, en parte** | Elegir «amigable» en `/admin` → Automatización (C15) y corregir a mano las fugas y los resúmenes «Descubre…» (C14) | La descripción del tono vive en el código: no se le puede añadir «no anuncies el tono» ni «empieza por la respuesta» sin tocar el prompt (C17) |
| Respetar título ≤ 65 caracteres y resumen 70–160 | **Sí, a mano** | El panel SEO del admin ya avisa de los dos (C9) | Lo que genere la IA seguirá saliendo largo hasta que el prompt y el validador lo exijan (C17) |
| Experiencia propia en cada artículo | **Sí, pero solo con material real** | Una persona aporta el caso y el editor (o yo por el MCP, dejándolo «En revisión») lo integra con la plantilla de §10.2 en los bloques del artículo (C16) | Sin material, no hay experiencia que añadir. Pedírsela a la IA produce casos inventados (review §3.11) |
| Que los próximos artículos nazcan con experiencia | **No** | Requiere el cambio de §10.3 | Cambio de código: OpenSpec, pruebas y PR (reglas de CLAUDE.md) |

**Mientras no exista el cambio de §10.3, conviene no generar más artículos automáticos de temas donde la
experiencia sea lo que el lector busca** (problemas, averías, presupuestos, amortización real). La
automatización está desactivada ahora mismo (`enabled: false`).

### 10.2 Plantilla de experiencia para los artículos actuales (C16)

Bloque que se inserta después de la respuesta inicial, con un `callout` o un H2 propio. Solo con datos que
alguien pueda respaldar:

1. **La situación:** dónde, qué instalación, cuándo. Por ejemplo, «Casa adosada en Getafe, 4,5 kWp, junio
   de 2026».
2. **El problema que apareció:** qué se notó y cómo se descubrió (factura, app del inversor, aviso de la
   distribuidora…).
3. **El diagnóstico:** qué se comprobó y qué se descartó.
4. **La solución:** qué se hizo, quién lo hizo, cuánto costó y cuánto tardó.
5. **El resultado medido:** cifras de antes y después, con captura o documento cuando se pueda.
6. **Qué haríamos distinto** y para quién sirve la lección.
7. **Origen y permiso:** «Caso de [nombre o iniciales], lector de unautonomo, publicado con su permiso» o
   «Nuestra instalación».

Prioridad sugerida, por lo que el lector gana con un caso real: problemas comunes del inversor, comparar
presupuestos, elegir instalador, mantenimiento y limpieza, rentabilidad (sustituyendo los casos sin origen),
leer la factura con autoconsumo, compensación de excedentes, batería virtual vs física.

Fuentes de experiencia que el sitio ya puede usar sin inventar nada:

- **Cálculos con la calculadora** («lo hemos calculado para…»), con el enlace al caso.
- **Comentarios de lectores** (se moderan en el admin) convertidos en casos con su permiso.
- **Documentos reales anonimizados:** presupuestos, facturas, capturas de la app del inversor.

### 10.3 Mejoras del sistema de redacción (C17, cambio de OpenSpec)

**Estado:** redactado en [`openspec/changes/redaccion-con-experiencia/`](../../openspec/changes/redaccion-con-experiencia/proposal.md) el 12/12/2026, con
[propuesta](../../openspec/changes/redaccion-con-experiencia/proposal.md), [diseño](../../openspec/changes/redaccion-con-experiencia/design.md), dos especificaciones
([`article-experience`](../../openspec/changes/redaccion-con-experiencia/specs/article-experience/spec.md) y
[`ai-writing-standards`](../../openspec/changes/redaccion-con-experiencia/specs/ai-writing-standards/spec.md)) y [tareas](../../openspec/changes/redaccion-con-experiencia/tasks.md). Pasa
`openspec validate --strict`. No hay código todavía. Diferencias con la lista de abajo:

- Punto 1: el material vive en el **artículo**, no en la temática. La IA crea el borrador con un hueco
  `[EXPERIENCIA PENDIENTE: …]` y una persona añade su caso en el editor; «Corregir con IA» lo integra. El
  material es privado y, si el caso es de un lector o un instalador, exige su permiso.
- Punto 2: las marcas bloquean también la **aprobación**, no solo la publicación, y la regla vive en el dominio
  (admin, MCP y automatización por igual). En el editor, la experiencia inventada es un aviso; en la
  automatización, un error con reintento.
- Punto 4: los valores por defecto nuevos solo afectan a instalaciones nuevas. En producción, el tono se cambia
  a mano en el admin (C15).
- Punto 7: las cifras sin fuente son un **aviso**, no un bloqueo.
- Punto 8: queda **fuera** de este cambio y sigue en C12 (D4).

Lista original (la propuesta de la auditoría), con su prueba en cada punto:

1. **Material de experiencia como dato de entrada.** Un campo nuevo en la temática o en el borrador: notas del
   caso (situación, problema, diagnóstico, solución, cifras, origen y permiso, adjuntos). El prompt construye
   el artículo alrededor de ese material y lo cita como tal.
2. **Prohibido inventar experiencia.** Regla en el prompt: «no escribas en primera persona del plural ni
   presentes casos como reales si no vienen en el material; si falta, deja
   `[EXPERIENCIA PENDIENTE: qué hace falta]`». El validador marca las frases de caso real sin material de
   origen, y el admin **no deja publicar** un artículo con marcas pendientes.
3. **Plantilla nueva «Caso práctico»** (problema → diagnóstico → solución → resultado → lección), además de
   las 9 actuales.
4. **Tono por defecto «amigable» para este sitio** y descripción ampliada: empieza por la respuesta, no
   anuncies el tono ni el estilo, nada de «Descubre…», tuteo y frases cortas. Mensaje de sistema propio:
   «portal de divulgación en español de España sobre energía solar para hogares y autónomos; euros; normativa
   española», en lugar de «portal de noticias».
5. **Reglas SEO del panel dentro del generador.** Título de 20 a 65 caracteres que quepa con
   « - unautonomo» (la misma medida de `SearchSnippet`), y resumen de 70 a 160 caracteres. Se valida igual que
   `SeoRules` y, si falla, el artículo vuelve al corrector. Hay que unificar el `summary` con la
   `metaDescription`: hoy la buena se descarta.
6. **Quitar la consigna de «densidad 1–2 %»** y sustituirla por «usa la palabra clave en el título, la
   introducción y donde sea natural; no repitas la frase exacta».
7. **Cifras con fuente:** el validador marca los importes, porcentajes y precios que no tengan un enlace en el
   mismo bloque. El editor ve la lista al revisar.
8. **Enlaces internos solo a slugs publicados** y corrección de los enlaces cuando cambia el slug de un
   borrador (C12).

Hasta que exista ese cambio, los puntos 1–3 se cubren a mano con §10.2 y los puntos 4–6 con C9, C14 y C15.
