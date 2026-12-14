# Propuestas de corrección de artículos

Fecha: 12/12/2026 · Estado: **aplicada en 65 de 68 artículos** el 12/12/2026; 3 sin aplicar · Índice: [index.md](index.md)

Son las propuestas para los 68 artículos publicados que no cumplen los criterios del sistema de redacción. No incluye los dos artículos de prueba (el modelo de acta y el precio de la batería por kWh), que ya se corrigieron y publicaron el 12/12/2026.

## Estado de la aplicación

El 12/12/2026 se aplicaron las propuestas de 65 artículos en el editor del admin. En cada uno se pulsó «Validar» y solo se guardó si no quedaba ningún aviso de párrafo (primera frase, fórmula de relleno, párrafo largo o párrafos seguidos). Después se abrió cada página pública: las 65 responden 200, conservan la misma URL y el mismo canonical, muestran el título nuevo y contienen todas las frases nuevas.

**Sin aplicar (3):** [10](#a10) (mayorías en la junta: la contradicción se corrigió el 14/12/2026, ver [correccion-mayorias.md](correccion-mayorias.md), pero la propuesta de la ficha se basaba en 3/5 y hay que rehacerla), [29](#a29) (deducción en el IRPF) y [33](#a33) (precios de kits en dólares). Siguen bloqueados por las razones de su ficha.

**Cambios que no estaban en la propuesta.** Se hicieron para que «Validar» no diera avisos o para que el texto se entendiera:

| Motivo | Artículos |
|---|---|
| La primera frase tras un subtítulo nuevo pasaba de 25 palabras: se acortó o se añadió una frase breve delante | [4](#a4), [7](#a7), [9](#a9), [11](#a11), [12](#a12), [21](#a21), [23](#a23), [25](#a25), [27](#a27), [31](#a31), [32](#a32), [35](#a35), [38](#a38), [43](#a43), [51](#a51), [61](#a61), [65](#a65), [67](#a67) |
| Una división dejaba 3 párrafos seguidos: se añadió un subtítulo más | [25](#a25), [30](#a30), [34](#a34), [52](#a52), [53](#a53), [55](#a55), [56](#a56), [58](#a58), [62](#a62), [63](#a63), [66](#a66) |
| La frase que se cambiaba tenía enlaces: se reescribió conservándolos | [14](#a14), [16](#a16), [40](#a40), [41](#a41) |
| La nueva primera frase dejaba suelta la siguiente («No estás solo», «Es normal», «Esta decisión»…): se quitó o se ajustó | [11](#a11), [30](#a30), [31](#a31), [32](#a32), [35](#a35), [36](#a36), [46](#a46), [58](#a58), [60](#a60), [61](#a61), [68](#a68) |
| El párrafo bajo un subtítulo nuevo empezaba por «Además», «Otro aspecto», «Eso sí»…: se quitó el conector | [4](#a4), [6](#a6), [7](#a7), [11](#a11), [17](#a17), [22](#a22), [24](#a24), [40](#a40), [42](#a42), [45](#a45), [51](#a51), [52](#a52), [53](#a53), [56](#a56), [58](#a58), [63](#a63) |
| La propuesta repetía un mismo cambio: se aplicó una vez | [39](#a39), [51](#a51) |
| Errores que ya estaban en el artículo | [12](#a12) y [14](#a14) (espacios duros), [22](#a22) (frase rota «Ambos influyen…»), [58](#a58) (repetía el título en la entrada), [61](#a61) («¿Se las puede llevar el comprador?» pasó a «¿Te las puedes llevar?») |

**Lo que queda.** Los párrafos de menos de 40 palabras (prioridad baja) siguen como estaban: «Validar» los muestra como aviso menor. Siguen también los avisos de enlaces que el comprobador no puede abrir (403 de iea.org y une.org), que ya existían. Las cifras marcadas en «Datos por verificar» no se han comprobado con fuentes externas.

**Cómo deshacerlo.** El «Historial» de cada artículo guarda la versión anterior. La copia de reserva del 12/12/2026 sigue fuera del repositorio, en `copias-de-reserva/2026-12-12-articulos/`.

## Cómo usar esta lista

1. Lee cada artículo y marca **Aprobado** (todo, solo título y resumen, o no). Si quieres otro texto, escríbelo en **Comentarios**.
2. Los artículos marcados con **No aplicar todavía** o **Verificar antes de aplicar** dependen de que primero se corrija el contenido o se compruebe un dato.
3. Se aplica en el editor del admin, artículo por artículo, sin tocar la dirección (slug), y se pulsa «Validar» antes de guardar. El «Historial» guarda la versión anterior y la copia de reserva del 12/12/2026 sigue fuera del repositorio.

## Criterios aplicados

Son los del propio sistema: el panel SEO y las reglas de párrafo con el perfil de la plantilla activa de la automatización, que es el mismo que usa «Validar».

| Criterio | Límite |
|---|---|
| Título | De 20 a 65 caracteres, y que quepa en Google con « - unautonomo» (600 px) |
| Resumen (meta description) | De 70 a 160 caracteres; empieza por la respuesta, no por «Descubre» |
| Responder de inmediato | La primera frase del artículo y la de cada sección responden en 25 palabras o menos, sin fórmulas de relleno («Hoy en día», «Cabe destacar»…) |
| Longitud del párrafo | Recomendado de 40 a 80 palabras; 120 es el máximo absoluto |
| Párrafos seguidos | Como máximo 2 sin encabezado, lista ni tabla |

**Cómo se midió.** Se usó la copia de reserva del 12/12/2026 con un script que reproduce las reglas. Da los mismos avisos que «Validar» en los dos artículos de prueba (5 + 3 + 1 en el acta, 2 + 2 en la batería). Ningún aviso es grave: ningún párrafo pasa de 120 palabras y ninguna sección tiene más de 4 párrafos seguidos.

**Cómo se redactó.** Las propuestas salen solo del texto de cada artículo y no añaden ningún dato. Dos comprobaciones automáticas lo confirman: cada frase «actual» citada existe en el artículo, y ninguna frase nueva lleva cifras que no estén ya en él. Lo que no se ha hecho es **comprobar las cifras con fuentes externas**. Cuando una propuesta destaca una cifra que el artículo no respalda con una fuente concreta enlazada, aparece en «Datos por verificar».

## En números

| Propuesta | Cantidad |
|---|---|
| Títulos nuevos | 62 |
| Resúmenes nuevos | 58 |
| Aperturas que no responden al título | 62 |
| Primeras frases de sección | 92 |
| Párrafos largos que dividir o recortar | 82 |
| Subtítulos nuevos para cortar párrafos seguidos | 91 |
| Párrafos cortos (prioridad baja) | 46 |
| Frases con instrucciones de la IA | 11 |
| Datos por verificar | 68 |

**Fuera de esta lista** (ver [correcciones-admin.md](correcciones-admin.md)): enlaces internos rotos, `alt` de las portadas, errata «tie» del slug y redirecciones.

## Resumen por artículo

| # | Artículo | Título | Resumen | Primeras frases | Largos | Subtítulos | Fugas | Verificar | Aprobado |
|---|---|---|---|---|---|---|---|---|---|
| 1 | [Aprende a elegir la mejor tarifa solar con batería virtual](#a1) | sí | sí | 3 | 0 | 1 | — | — | [ ] |
| 2 | [Autoconsumo colectivo en comunidad de vecinos: cómo funciona](#a2) | sí | sí | 1 | 3 | 2 | 1 | — | [ ] |
| 3 | [Autoconsumo compartido a menos de 2 km: requisitos y ejemplo…](#a3) | sí | sí | 1 | 0 | 1 | — | 1 | [ ] |
| 4 | [Autoconsumo con excedentes acogido vs no acogido a compensac…](#a4) | sí | sí | 1 | 1 | 4 | — | — | [ ] |
| 5 | [Batería virtual vs batería física: cuál te conviene](#a5) | — | — | 2 | 0 | 0 | — | 1 | [ ] |
| 6 | [Baterías con modo respaldo (EPS) para apagones: cómo funcion…](#a6) | sí | sí | 2 | 1 | 6 | — | — | [ ] |
| 7 | [Bonificación del IBI por placas solares: ayuntamientos que l…](#a7) | sí | sí | 2 | 2 | 2 | 1 | 2 | [ ] |
| 8 | [Bonificación del ICIO para instalaciones solares: cómo solic…](#a8) | sí | sí | 2 | 0 | 0 | — | 2 | [ ] |
| 9 | [Cómo ahorrar más con placas: programar electrodomésticos en …](#a9) | sí | — | 2 | 4 | 2 | — | 1 | [ ] |
| 10 | [Cómo aprobar placas solares en junta de propietarios: mayorí…](#a10) ⚠ | sí | sí | 1 | 1 | 0 | — | 1 | [ ] |
| 11 | [Cómo comparar presupuestos de placas solares sin que te enga…](#a11) | sí | sí | 2 | 3 | 3 | 1 | — | [ ] |
| 12 | [¿Cómo dos Felicity Solar de 8 kW y baterías de litio de 280 …](#a12) | sí | sí | 1 | 2 | 2 | — | 1 | [ ] |
| 13 | [Cómo elegir instalador de placas solares: 9 preguntas antes …](#a13) | sí | sí | 5 | 1 | 0 | — | 1 | [ ] |
| 14 | [¿Cómo leer tu factura de la luz con autoconsumo?](#a14) | — | sí | 4 | 0 | 2 | — | — | [ ] |
| 15 | [Cómo pedir la subvención de baterías de almacenamiento paso …](#a15) | sí | sí | 1 | 0 | 0 | — | — | [ ] |
| 16 | [Comparando Huawei LUNA2000 vs BYD vs Pylontech ¿Cuál es mejo…](#a16) | sí | sí | 4 | 3 | 0 | — | 1 | [ ] |
| 17 | [Compensación de excedentes: qué es y cómo solicitarla a tu c…](#a17) | sí | sí | 1 | 4 | 2 | — | — | [ ] |
| 18 | [Comunidades energéticas locales: qué son y cómo unirse](#a18) | sí | sí | 3 | 1 | 3 | — | 1 | [ ] |
| 19 | [Conexión en paralelo de paneles solares](#a19) | — | sí | 3 | 0 | 4 | — | — | [ ] |
| 20 | [¿Cuál es la forma correcta para dimensionar baterías en inst…](#a20) | sí | sí | 1 | 0 | 0 | — | — | [ ] |
| 21 | [¿Cuál es la mejor orientación e inclinación para las placas …](#a21) | sí | sí | 2 | 0 | 2 | — | 1 | [ ] |
| 22 | [¿Cuándo conviene un inversor híbrido o de red?](#a22) | — | sí | 2 | 0 | 3 | — | — | [ ] |
| 23 | [¿Cuánta energía produce una placa de 450 W al día?](#a23) | sí | sí | 5 | 0 | 4 | — | 1 | [ ] |
| 24 | [Cuánto cuesta instalar placas solares en una casa: precios, …](#a24) | sí | sí | 1 | 0 | 4 | — | 1 | [ ] |
| 25 | [Cuánto duran las placas solares y cuánto se degradan: lo que…](#a25) | sí | sí | 4 | 1 | 2 | 1 | 2 | [ ] |
| 26 | [¿Cuánto pagan por kWh de excedentes según la comercializador…](#a26) | sí | sí | 1 | 1 | 0 | — | 1 | [ ] |
| 27 | [Cuánto se ahorra en la factura de la luz con placas solares:…](#a27) | sí | sí | 3 | 2 | 1 | — | 1 | [ ] |
| 28 | [¿Cuánto tie tardan en amortizarse las placas solares en una …](#a28) | sí | sí | 1 | 0 | 0 | — | 2 | [ ] |
| 29 | [Deducción en el IRPF por placas solares: requisitos y cómo a…](#a29) ⚠ | sí | sí | 2 | 1 | 2 | 1 | 1 | [ ] |
| 30 | [En cuántos años se amortiza una batería solar: guía realista…](#a30) ⚠ | sí | sí | 2 | 2 | 0 | — | 1 | [ ] |
| 31 | [¿Es posible instalar placas solares en pisos y áticos?](#a31) | — | sí | 2 | 0 | 3 | — | — | [ ] |
| 32 | [Huawei vs Fronius vs Growatt vs Solax ¿Cual es mejor para au…](#a32) | sí | sí | 6 | 0 | 5 | — | 4 | [ ] |
| 33 | [Los mejores precios de kit solares](#a33) ⚠ | — | sí | 3 | 0 | 3 | — | 2 | [ ] |
| 34 | [Mantenimiento y limpieza de placas solares: frecuencia y cos…](#a34) | sí | sí | 3 | 1 | 0 | — | 3 | [ ] |
| 35 | [Mejores baterías solares para casa: comparativa de opciones …](#a35) | sí | sí | 1 | 4 | 3 | — | — | [ ] |
| 36 | [Mejores comercializadoras para vender excedentes solares](#a36) | sí | sí | 1 | 1 | 0 | — | 2 | [ ] |
| 37 | [Mejores empresas de autoconsumo colectivo en España: compara…](#a37) | sí | sí | 2 | 0 | 0 | — | 1 | [ ] |
| 38 | [¿Merece la pena instalar baterías solares en casa hoy en día…](#a38) ⚠ | sí | sí | 2 | 0 | 4 | — | 1 | [ ] |
| 39 | [¿Necesito licencia de obra para instalar placas solares?](#a39) | sí | sí | 3 | 1 | 0 | — | 1 | [ ] |
| 40 | [Normativa de autoconsumo en España: Real Decreto 244/2019 ex…](#a40) | sí | — | 1 | 0 | 2 | — | — | [ ] |
| 41 | [Placas solares + aerotermia: cuánto ahorras combinándolas](#a41) | sí | — | 3 | 0 | 0 | — | 1 | [ ] |
| 42 | [Placas solares + coche eléctrico: cargar tu coche con el sol…](#a42) | sí | sí | 1 | 2 | 1 | — | — | [ ] |
| 43 | [Placas solares en Andalucía: precios, ayudas y producción](#a43) | sí | sí | 3 | 1 | 1 | 1 | 1 | [ ] |
| 44 | [Placas solares en Baleares: ayudas, precios y rentabilidad](#a44) | sí | sí | 3 | 2 | 1 | — | 2 | [ ] |
| 45 | [Placas solares en Canarias: ayudas, rentabilidad y autoconsu…](#a45) | sí | sí | 2 | 2 | 1 | — | 2 | [ ] |
| 46 | [Placas solares en Castilla-La Mancha: ayudas y precios para …](#a46) | sí | sí | 2 | 2 | 0 | — | 2 | [ ] |
| 47 | [Placas solares en Cataluña: precios, ayudas y trámites](#a47) | sí | sí | 2 | 0 | 2 | 1 | 2 | [ ] |
| 48 | [Placas solares en el País Vasco: ayudas y bonificaciones que…](#a48) | sí | sí | 2 | 0 | 0 | — | 1 | [ ] |
| 49 | [Placas solares en Galicia: ¿compensa con menos sol?](#a49) | sí | — | 1 | 4 | 0 | — | 2 | [ ] |
| 50 | [Placas solares en la Comunidad Valenciana: precios y ayudas](#a50) | sí | sí | 3 | 1 | 0 | — | 2 | [ ] |
| 51 | [Placas solares en la Región de Murcia: producción y subvenci…](#a51) | sí | sí | 4 | 2 | 2 | — | 2 | [ ] |
| 52 | [Placas solares en Madrid: ayudas, bonificaciones y trámites](#a52) ⚠ | sí | sí | 1 | 2 | 0 | — | — | [ ] |
| 53 | [Placas solares en una comunidad: costes y reparto entre veci…](#a53) | sí | sí | 2 | 5 | 0 | — | 1 | [ ] |
| 54 | [Placas solares en urbanizaciones y casas adosadas: qué permi…](#a54) | sí | sí | 5 | 0 | 0 | — | 1 | [ ] |
| 55 | [Placas solares para pequeños negocios y locales: costes y re…](#a55) | sí | — | 3 | 4 | 0 | — | 2 | [ ] |
| 56 | [Placas solares para zonas comunes: cómo ahorrar en ascensor,…](#a56) | sí | sí | 1 | 4 | 3 | — | 2 | [ ] |
| 57 | [Placas solares y granizo, nieve o tormentas: qué cubre el se…](#a57) | sí | sí | 3 | 0 | 0 | 1 | — | [ ] |
| 58 | [Problemas comunes: el inversor da error o la producción baja](#a58) | sí | sí | 2 | 3 | 1 | — | — | [ ] |
| 59 | [¿PVPC o una tarifa de comercializadora eléctrica? Cuál te co…](#a59) | sí | — | 2 | 0 | 0 | — | — | [ ] |
| 60 | [Qué capacidad de batería necesito según mi consumo](#a60) | sí | sí | 1 | 0 | 0 | — | — | [ ] |
| 61 | [Qué pasa con las placas solares si vendes la casa: todo lo q…](#a61) | sí | sí | 1 | 0 | 3 | — | 1 | [ ] |
| 62 | [Rentabilidad de las placas solares con ejemplos reales](#a62) | sí | — | 4 | 1 | 0 | — | 1 | [ ] |
| 63 | [¿Se pueden instalar placas solares uno mismo? Legalidad y re…](#a63) | sí | — | 1 | 3 | 0 | 1 | 1 | [ ] |
| 64 | [Seguro para placas solares: coberturas y precio medio](#a64) | sí | sí | 2 | 1 | 0 | 1 | 1 | [ ] |
| 65 | [¿Son una buena opción las placas bifaciales para una viviend…](#a65) | sí | — | 3 | 0 | 1 | — | 1 | [ ] |
| 66 | [Subvenciones para placas solares por comunidad autónoma: tod…](#a66) ⚠ | sí | sí | 2 | 1 | 0 | — | 1 | [ ] |
| 67 | [¿Te has preguntado por qué algunos paneles solares son azule…](#a67) | sí | sí | 3 | 0 | 3 | — | 2 | [ ] |
| 68 | [Trámites para legalizar una instalación de autoconsumo](#a68) | sí | sí | 3 | 2 | 0 | 1 | — | [ ] |

## <a id="a1"></a>1. Aprende a elegir la mejor tarifa solar con batería virtual

[Ver artículo](https://unautonomo.com/articulos/aprende-a-elegir-la-mejor-tarifa-solar-con-bateria-virtual) · 34 bloques

> Los datos de las cuatro tarifas solo remiten a «la información pública de cada comercializadora»; conviene revisar que siguen vigentes antes de reeditar.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Aprende a elegir la mejor tarifa solar con batería virtual<br>*58 car. · 614 px* | **Cómo elegir la mejor tarifa solar con batería virtual**<br>*53 car. · 575 px* |
| Resumen | Comparamos cuatro tarifas solares con batería virtual para que elijas la que mejor se adapta a tu consumo y excedentes. Analizamos precio, compensación, facilidad y servicios.<br>*175 car.* | **La mejor tarifa con batería virtual depende de tus excedentes: comparamos Naturgy, Iberdrola, Endesa y Repsol en precio, compensación y caducidad.**<br>*146 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Elegir la mejor tarifa solar con batería virtual puede parecer complicado, pero con la información adecuada resulta más sencillo de lo que imaginas. | **La mejor tarifa solar con batería virtual es la que encaja con cuántos excedentes generas y cuándo los consumes.** |
| P11 · Ventajas y desventajas de las tarifas solares con batería virtual | Cada tarifa solar con batería virtual tiene sus puntos fuertes y débiles, y conocerlos te ayuda a elegir la que mejor se adapta a tu hogar. | **Cada tarifa combina de forma distinta el precio del kWh, la compensación y la caducidad del saldo, y ninguna gana en todo.** |
| P18 · ¿La batería virtual tiene coste adicional? | En las tarifas comparadas, la batería virtual está incluida sin coste adicional, pero algunas comercializadoras pueden aplicar un límite de compensación o una cuota de gestión. | **En las tarifas comparadas, la batería virtual no tiene coste adicional, aunque algunas comercializadoras pueden aplicar límites de compensación o cuotas de gestión.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Recomendación según tu perfil de consumo», antes de P15: H3 **Según el tamaño de tu instalación**


## <a id="a2"></a>2. Autoconsumo colectivo en comunidad de vecinos: cómo funciona

[Ver artículo](https://unautonomo.com/articulos/autoconsumo-colectivo-en-comunidad-de-vecinos-como-funciona) · 36 bloques

> Con la nueva apertura, la segunda frase encaja mejor si empieza «Es útil porque no todos los residentes…» en lugar de «Pero no siempre es fácil:». Los subtítulos de P11 y P13 solo hacen falta si se dividen P10 y P12. P6 y P15 dicen que basta mayoría simple, y el artículo sobre la junta de propietarios dice 3/5: hay que unificar el criterio entre los dos artículos.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Autoconsumo colectivo en comunidad de vecinos: cómo funciona<br>*60 car. · 708 px* | **Autoconsumo colectivo en comunidad de vecinos**<br>*45 car. · 566 px* |
| Resumen | El autoconsumo colectivo permite a varios vecinos compartir una instalación solar y repartir la energía generada. Te explicamos cómo se organiza, qué normativa aplica y qué ventajas tiene.<br>*188 car.* | **Varios vecinos comparten una sola instalación solar y se reparten la energía con coeficientes acordados. Te explicamos requisitos, ventajas y un ejemplo.**<br>*153 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Cada vez más comunidades de vecinos se plantean instalar placas solares en la azotea. | **El autoconsumo colectivo permite que varios vecinos compartan una única instalación fotovoltaica y se repartan la energía según coeficientes acordados.** |

**Párrafos de más de 80 palabras**

- P1 (85 palabras): Quitar la frase «El autoconsumo colectivo surge como una solución que permite compartir una única instalación fotovoltaica…», que repite la nueva apertura (queda en unas 61 palabras).
- P10 (85 palabras): Dividir tras «…la burocracia puede ser tediosa y requiere tiempo.»: el segundo párrafo empezaría por «Otro desafío es la variabilidad de la generación solar…» (42 + 43).
- P12 (89 palabras): Dividir tras «…la instalación produce 50 kWh.»: el segundo párrafo empezaría por «A cada vecino le corresponden 5 kWh…» (44 + 45).

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Inconvenientes y retos a tener en cuenta», antes de P11: H3 **Compensar los excedentes**
- En «Ejemplo práctico: reparto de una instalación de 10 kW», antes de P13: H3 **Consumir cuando hay sol**

**Instrucciones de la IA dentro del texto**

- «En este artículo explicamos, con un lenguaje sencillo, cómo funciona este modelo, qué requisitos legales existen y qué ventajas e inconvenientes presenta.» → **«En este artículo explicamos paso a paso cómo funciona este modelo, qué requisitos legales existen y qué ventajas e inconvenientes presenta.»**


## <a id="a3"></a>3. Autoconsumo compartido a menos de 2 km: requisitos y ejemplos

[Ver artículo](https://unautonomo.com/articulos/autoconsumo-compartido-a-menos-de-2-km-requisitos-y-ejemplos) · 31 bloques

> P3 mezcla «tejado común» con vecinos de un barrio; P2 es casi todo relleno («sin tecnicismos innecesarios»).

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Autoconsumo compartido a menos de 2 km: requisitos y ejemplos<br>*61 car. · 712 px* | **Autoconsumo compartido a menos de 2 km**<br>*38 car. · 514 px* |
| Resumen | El autoconsumo compartido a menos de 2 km permite que varios usuarios se beneficien de una misma instalación solar. Descubre los requisitos técnicos y legales, y ejemplos prácticos para entenderlo.<br>*197 car.* | **Puedes compartir una instalación solar con consumidores situados a menos de 2 km. Te explicamos los requisitos, cómo se reparte la energía y tres ejemplos.**<br>*155 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | El autoconsumo compartido a menos de 2 km permite que varias personas o entidades se beneficien de la energía generada por una misma instalación solar, siempre que estén ubicadas en un radio de 2 kilómetros. | **El autoconsumo compartido a menos de 2 km permite que varios consumidores usen la energía de una misma instalación solar situada en ese radio.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Qué es el autoconsumo compartido y por qué importa?», antes de P5: H3 **Por qué importa esta modalidad**

**Datos por verificar antes de aplicar**

- Radio de 2 km (título, resumen y apertura): el artículo lo atribuye al Real Decreto 244/2019 y dice que la figura está «regulada desde 2019», pero solo enlaza el BOE de forma general; comprobar qué norma fija hoy ese límite y cómo se mide.


## <a id="a4"></a>4. Autoconsumo con excedentes acogido vs no acogido a compensación: claves para elegir

[Ver artículo](https://unautonomo.com/articulos/autoconsumo-con-excedentes-acogido-vs-no-acogido-a-compensacion-claves-para-elegir) · 45 bloques

> P5 y la sección «Requisitos y trámites comparados» (P6) se solapan; podrían fundirse. P9 atribuye a la CNMC un pool de 60-70 €/MWh en 2025 sin enlace concreto.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Autoconsumo con excedentes acogido vs no acogido a compensación: claves para elegir<br>*83 car. · 920 px* | **Acogerse o no a compensación de excedentes**<br>*42 car. · 544 px* |
| Resumen | El autoconsumo con excedentes acogido a compensación permite verter la energía sobrante a la red y descontarla en la factura; el no acogido opta por otras vías. Este artículo compara ambos modelos con criterios explícitos.<br>*222 car.* | **Acogerte a compensación descuenta tus excedentes en la factura sin trámites extra; no acogerte permite venderlos, con más gestión. Te ayudamos a elegir.**<br>*152 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | El autoconsumo fotovoltaico con excedentes reduce el coste de la factura eléctrica en España y la normativa distingue entre instalaciones acogidas a compensación y no acogidas. | **A la mayoría de hogares les suele convenir acogerse a compensación; no acogerse solo encaja con excedentes muy elevados y asesoramiento para la venta.** |

**Párrafos de más de 80 palabras**

- P20 (81 palabras): Quitar la frase «Asimismo, la elección del inversor puede influir en la gestión de excedentes; el artículo sobre inversor híbrido o de red… ofrece criterios útiles.» (queda en unas 54 palabras; el enlace puede pasar a la lista de aspectos prácticos). Dividir no deja dos párrafos de 40.

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Marco regulatorio y características de cada modalidad», antes de P5: H3 **Contrato y registro en cada modalidad**
- En «Rendimiento económico: retribución de los excedentes», antes de P10: H3 **Qué pasa si no vendes el excedente**
- En «Facilidad de uso y gestión para el usuario», antes de P17: H3 **Instalaciones grandes y mantenimiento**
- En «Perfil de usuario y recomendación razonada», antes de P19: H3 **Instalaciones grandes o industriales**


## <a id="a5"></a>5. Batería virtual vs batería física: cuál te conviene

[Ver artículo](https://unautonomo.com/articulos/bateria-virtual-vs-bateria-fisica-cual-te-conviene) · 41 bloques

> Título, resumen y apertura ya cumplen. Los precios (4.000-8.000 €, amortización 8-12 años) y la eficiencia del 90-95 % «según fabricantes» no tienen enlace concreto.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| P2 · Qué es cada opción y por qué te interesa compararlas | La batería física es un dispositivo que instalas en tu casa, normalmente en el garaje o en un cuarto técnico, y almacena la energía sobrante de tus placas para usarla por la noche o cuando hay poca producción. | **La batería física es un equipo que instalas en casa y guarda los excedentes de tus placas para usarlos por la noche.** |
| P6 · Capacidad y autonomía: ¿cuánta energía puedes guardar? | Una batería física típica de 10 kWh cubre el consumo nocturno de una familia media, pero su capacidad es finita: si un día generas mucho y no consumes, ese excedente se pierde o se vierte a la red. | **Una batería física de 10 kWh cubre el consumo nocturno de una familia media, pero al llenarse vierte el excedente a la red.** |

**Datos por verificar antes de aplicar**

- «Una batería de 10 kWh cubre el consumo nocturno de una familia media» (primera frase de P6): el artículo no da fuente.


## <a id="a6"></a>6. Baterías con modo respaldo (EPS) para apagones: cómo funcionan

[Ver artículo](https://unautonomo.com/articulos/baterias-con-modo-respaldo-eps-para-apagones-como-funcionan) · 45 bloques

> Con la nueva apertura, la última frase de P1 («Una de las más eficaces son las baterías con modo respaldo (EPS)…») queda repetida y puede quitarse. P17 cita «el apagón de la península en 2021»: revisar la fecha. P16 cita un informe de la AEMA sin enlace.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Baterías con modo respaldo (EPS) para apagones: cómo funcionan<br>*62 car. · 728 px* | **Baterías EPS para apagones: cómo funcionan**<br>*42 car. · 539 px* |
| Resumen | Descubre cómo las baterías con modo EPS mantienen la electricidad durante un corte. Explicamos su funcionamiento, datos clave y aplicaciones prácticas.<br>*151 car.* | **Una batería con modo EPS alimenta automáticamente tus equipos esenciales cuando se va la luz. Te explicamos cómo funciona, cuánto dura y cómo dimensionarla.**<br>*156 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Te ha pasado que se va la luz y te quedas a oscuras, sin poder trabajar o con la nevera apagada? | **Una batería con modo respaldo (EPS) detecta el corte de red y pasa automáticamente a alimentar los circuitos que elijas con la energía almacenada.** |
| P7 · Cómo funciona una batería con respaldo automático | El corazón del sistema es un inversor híbrido o un cargador-inversor que gestiona la energía de la red, las baterías y, si las hay, los paneles solares. | **Un inversor híbrido o cargador-inversor reparte la energía entre la red, las baterías y, si los hay, los paneles solares.** |

**Párrafos de más de 80 palabras**

- P15 (82 palabras): Quitar la frase de relleno «Por eso es fundamental hacer un análisis previo de tus cargas críticas antes de comprar el equipo.», que repite P14 (queda en unas 65 palabras).

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Qué es el modo EPS y por qué importa?», antes de P5: H3 **Por qué importa la continuidad**
- En «Cómo funciona una batería con respaldo automático», antes de P9: H3 **La salida EPS o backup**
- En «Datos clave para entender el respaldo con baterías», antes de P13: H3 **Ejemplo de autonomía**
- En «Contexto actual: apagones y necesidad de resiliencia», antes de P18: H3 **Frente a los generadores diésel**
- En «Aplicaciones prácticas: del hogar a la empresa», antes de P22: H3 **Industria y telecomunicaciones**
- En «Ventajas y consideraciones antes de instalar un sistema EPS», antes de P26: H3 **Mantenimiento y vida útil**


## <a id="a7"></a>7. Bonificación del IBI por placas solares: ayuntamientos que la ofrecen

[Ver artículo](https://unautonomo.com/articulos/bonificacion-del-ibi-por-placas-solares-ayuntamientos-que-la-ofrecen) · 36 bloques

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Bonificación del IBI por placas solares: ayuntamientos que la ofrecen<br>*69 car. · 740 px* | **Bonificación del IBI por placas: ayuntamientos**<br>*46 car. · 538 px* |
| Resumen | Descubre qué ayuntamientos bonifican el IBI por instalar placas solares, cómo funciona esta deducción municipal y cuánto puedes ahorrar en tu recibo.<br>*149 car.* | **Muchos ayuntamientos rebajan entre un 25 % y un 90 % el IBI durante unos años si tienes placas. Te explicamos requisitos, ejemplos y cómo pedirla.**<br>*146 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La bonificación del IBI por placas solares es una reducción municipal que muchos propietarios desconocen y que puede aliviar su recibo anual. | **Ayuntamientos como Madrid o Barcelona rebajan el IBI a quien tiene placas de autoconsumo, aunque no existe una lista única y cerrada.** |
| P14 · Cómo saber si tu ayuntamiento la ofrece | La forma más fiable de saber si tu ayuntamiento ofrece la bonificación del IBI por placas solares es consultar la ordenanza fiscal del IBI de tu municipio. | **Para saberlo con seguridad, consulta la ordenanza fiscal del IBI de tu municipio.** |

**Párrafos de más de 80 palabras**

- P1 (84 palabras): Quitar la frase «Además del ahorro en la factura de la luz, existe otra ventaja: una reducción en el Impuesto sobre Bienes Inmuebles…», que repite la apertura (queda en unas 53 palabras).
- P2 (87 palabras): Quitar la frase «Su importe lo gestiona el ayuntamiento y se calcula a partir del valor catastral del inmueble.» (queda en unas 71 palabras). Dividir no deja dos párrafos de 40.

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Cómo funciona esta deducción municipal en la práctica», antes de P6: H3 **Porcentaje y duración del descuento**
- En «¿Cuánto puedes ahorrar realmente? Ejemplo práctico», antes de P13: H3 **Calcular la amortización**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P4 (18 palabras): Dejar: abre la sección con la respuesta directa; unirlo a P5 lo dejaría en 91 palabras.
- P9 (22 palabras): Dejar: introduce la lista de requisitos.

**Instrucciones de la IA dentro del texto**

- «En este artículo explicamos en qué consiste, qué requisitos piden los consistorios y qué municipios ya la tienen en marcha, con un lenguaje sencillo para que sepas si te conviene y cómo solicitarla.» → **«En este artículo explicamos en qué consiste, qué requisitos piden los consistorios y qué municipios ya la tienen en marcha, para que sepas si te conviene y cómo solicitarla.»**

**Datos por verificar antes de aplicar**

- Porcentajes del 25 % al 90 % de bonificación (resumen): P6 los da sin fuente.
- Madrid y Barcelona bonifican el IBI por placas (apertura): sale de la tabla, sin enlace a sus ordenanzas fiscales.


## <a id="a8"></a>8. Bonificación del ICIO para instalaciones solares: cómo solicitarla

[Ver artículo](https://unautonomo.com/articulos/bonificacion-del-icio-para-instalaciones-solares-como-solicitarla) · 36 bloques

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Bonificación del ICIO para instalaciones solares: cómo solicitarla<br>*66 car. · 701 px* | **Bonificación del ICIO por placas: cómo solicitarla**<br>*50 car. · 562 px* |
| Resumen | Descubre cómo funciona la bonificación del ICIO para instalaciones solares, qué requisitos exigen los ayuntamientos y cómo tramitarla correctamente.<br>*148 car.* | **Tu ayuntamiento puede bonificar hasta el 95 % del ICIO de tu instalación solar si lo pides a tiempo. Te explicamos requisitos, documentos y plazos.**<br>*147 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La bonificación del ICIO para instalaciones solares es un descuento municipal que puede alcanzar el 95% y que debes solicitar expresamente. | **La bonificación del ICIO, que puede alcanzar el 95%, se solicita al ayuntamiento, normalmente junto con la licencia de obras.** |
| P12 · Ejemplos concretos: así bonifican algunos ayuntamientos | Para que veas que no es ciencia ficción, aquí tienes una tabla con ejemplos reales de bonificaciones del ICIO para instalaciones solares en distintos municipios (datos orientativos que debes verificar en cada ordenanza): | **Madrid bonifica hasta el 95% y Barcelona hasta el 75%; la tabla recoge más ejemplos orientativos que debes verificar en cada ordenanza:** |

**Párrafos de menos de 40 palabras** (prioridad baja)

- P6 (14 palabras): Dejar: introduce la lista de requisitos.
- P8 (21 palabras): Dejar: introduce la lista de documentos.
- P12 (33 palabras): Dejar: introduce la tabla de ejemplos.
- P14 (12 palabras): Dejar: introduce la lista de datos clave.

**Datos por verificar antes de aplicar**

- Bonificación de hasta el 95 % (resumen y apertura): el artículo no enlaza ninguna ordenanza.
- Madrid hasta el 95 % y Barcelona hasta el 75 % (primera frase de P12): datos de la tabla, marcados como orientativos y sin enlace.


## <a id="a9"></a>9. Cómo ahorrar más con placas: programar electrodomésticos en horas de sol

[Ver artículo](https://unautonomo.com/articulos/como-ahorrar-mas-con-placas-programar-electrodomesticos-en-horas-de-sol) · 40 bloques

> El resumen ya cumple (158 caracteres) y no empieza por «Descubre». El subtítulo antes de P15 se refiere a su segunda mitad, la que empieza por «Además, si se dispone de batería…»: solo hace falta si se divide P15. P3 repite la definición de P2. P15 tiene «en en cuántos años».

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Cómo ahorrar más con placas: programar electrodomésticos en horas de sol<br>*72 car. · 809 px* | **Cómo ahorrar con placas: programa en horas de sol**<br>*49 car. · 592 px* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Tener placas solares en casa es solo el primer paso para reducir la factura de la luz. | **Para ahorrar más con placas, pon la lavadora, el lavavajillas, la secadora o el termo en las horas centrales del día, cuando más producen.** |
| P2 · Qué significa programar los electrodomésticos en horas de sol | Programar los electrodomésticos en horas de sol significa activar los aparatos de mayor consumo durante las horas centrales del día, cuando tus paneles generan a pleno rendimiento. | **Significa poner en marcha los aparatos que más consumen en las horas centrales del día, cuando tus paneles producen al máximo.** |

**Párrafos de más de 80 palabras**

- P1 (83 palabras): Quitar la frase «En este artículo explicamos, con ejemplos cotidianos, cómo programar los electrodomésticos…», que repite la nueva apertura (queda en unas 63 palabras).
- P15 (84 palabras): Dividir antes de «Además, si se dispone de batería…» (39 + 45); para que el primero llegue a 40, la primera frase puede decir «…puede ser de entre 0,15 y 0,25 € por ciclo…».
- P16 (84 palabras): Dividir tras «…enchufes programables de bajo coste que hacen la misma función.»: el segundo párrafo empezaría por «Para un control más fino…» (42 + 41).
- P17 (89 palabras): Dividir antes de «Aun así, conviene comparar…» (51 + 38): cada parte trata una idea, aunque la segunda queda algo por debajo de 40.

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Qué significa programar los electrodomésticos en horas de sol», antes de P4: H3 **Sin estar pendiente del cielo**
- En «Ejemplo práctico: un día en la vida de una casa con placas», antes de P15: H3 **Y si tienes batería**

**Datos por verificar antes de aplicar**

- Ahorro de 0,15 a 0,25 € por ciclo y más de 100 € al año (P15, reutilizado en la propuesta de división): sin fuente.


## <a id="a10"></a>10. Cómo aprobar placas solares en junta de propietarios: mayorías necesarias

> **14/12/2026:** las mayorías del artículo se corrigieron según el BOE ([correccion-mayorias.md](correccion-mayorias.md)). La regla ya no es 3/5: un tercio si pagan solo quienes votan a favor (art. 17.1) y mayoría simple de propietarios y cuotas si paga toda la comunidad dentro de doce mensualidades (art. 17.2). El título, el resumen y la apertura propuestos abajo hablan de 3/5 y no deben aplicarse tal cual.

[Ver artículo](https://unautonomo.com/articulos/como-aprobar-placas-solares-en-junta-de-propietarios-mayorias-necesarias) · 34 bloques

> **Verificar antes de aplicar.** Los artículos del sitio no coinciden en la mayoría necesaria: este dice 3/5, el de autoconsumo colectivo dice mayoría simple y el del acta dice mayoría de propietarios y cuotas. Hay que contrastarlo con el art. 17 vigente de la LPH y unificar los tres. Esta cifra es la que más conviene revisar del lote: si el art. 17 vigente fija otra mayoría, hay que corregir también P6, P13, P18 y la tabla.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Cómo aprobar placas solares en junta de propietarios: mayorías necesarias<br>*73 car. · 799 px* | **Placas solares en junta de propietarios: qué mayoría**<br>*52 car. · 594 px* |
| Resumen | Descubre qué mayoría se exige en la junta de propietarios para instalar placas solares en un edificio y cómo evitar conflictos entre vecinos.<br>*141 car.* | **Para placas en zonas comunes suele exigirse el voto de 3/5 de propietarios y cuotas (art. 17 LPH), aunque a veces basta mayoría simple. Ejemplo incluido.**<br>*153 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Instalar placas solares en un edificio es una decisión que afecta a toda la comunidad. | **Para instalar placas en zonas comunes, la junta suele exigir el voto favorable de tres quintas partes de los propietarios y de las cuotas.** |

**Párrafos de más de 80 palabras**

- P11 (90 palabras): Dividir tras «…al menos 8 votos a favor (ya que no se pueden fraccionar votos).»: el segundo párrafo empezaría por «Además, esos 8 votos deben representar…» (42 + 48).

**Datos por verificar antes de aplicar**

- Mayoría de 3/5 de propietarios y cuotas (resumen y apertura): el artículo no enlaza el texto del art. 17 de la LPH, y el artículo del sitio sobre autoconsumo colectivo dice que basta mayoría simple. Comprobar el art. 17 vigente antes de publicar.


## <a id="a11"></a>11. Cómo comparar presupuestos de placas solares sin que te engañen

[Ver artículo](https://unautonomo.com/articulos/como-comparar-presupuestos-de-placas-solares-sin-que-te-enganen) · 39 bloques

> Con la nueva apertura, «No estás solo.» deja de tener sentido y puede quitarse. Tras el subtítulo antes de P4, conviene quitar el «Por eso,» inicial. Los subtítulos de P9 y P11 solo hacen falta si se dividen P8 y P10. El resumen actual decía «guía cercana» (otra fuga). P3 da 4.000-12.000 € «según datos del sector» sin enlace.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Cómo comparar presupuestos de placas solares sin que te engañen<br>*63 car. · 734 px* | **Cómo comparar presupuestos de placas solares**<br>*44 car. · 559 px* |
| Resumen | Aprende a comparar presupuestos de placas solares con criterio: qué mirar, qué desconfiar y cómo evitar sobrecostes ocultos. Una guía cercana para tomar decisiones con confianza.<br>*178 car.* | **Compara partida por partida, con IVA y extras incluidos, y exige marcas y garantías por escrito. Te explicamos qué mirar y qué trampas evitar.**<br>*142 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Estás pensando en instalar placas solares y te han llegado varios presupuestos que no sabes interpretar? | **Antes de elegir un presupuesto de placas solares, compara el precio final con IVA y extras, y exige por escrito marcas, modelos y garantías.** |
| P12 · Comparativa de presupuestos: ejemplo práctico | Para que veas cómo cambia la cosa según lo que se incluya, aquí tienes una tabla con tres presupuestos ficticios para una instalación de 3 kWp en una vivienda unifamiliar. | **Esta tabla compara tres presupuestos ficticios para una instalación de 3 kWp en una vivienda unifamiliar.** |

**Párrafos de más de 80 palabras**

- P3 (85 palabras): Dividir antes de «Si comparas solo el precio final…» (49 + 36): la segunda parte queda algo por debajo de 40, pero no hay frase de relleno que quitar.
- P8 (86 palabras): Dividir antes de «Para evitarlo, compara siempre el precio final…» (43 + 43).
- P10 (85 palabras): Dividir antes de «Pero no basta con el papel…» (43 + 42).

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Por qué comparar bien los presupuestos marca la diferencia», antes de P4: H3 **Partidas, ayudas y bonificaciones**
- En «Cómo detectar sobrecostes y letra pequeña en las ofertas», antes de P9: H3 **Calidad de los materiales**
- En «La importancia de la garantía y el servicio postventa», antes de P11: H3 **Mantenimiento incluido**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P18 (34 palabras): Dejar: introduce la lista de errores.

**Instrucciones de la IA dentro del texto**

- «En este artículo te contamos, con un tono cercano y ejemplos concretos, qué debes mirar, qué preguntar y cómo detectar las trampas más habituales.» → **«En este artículo te contamos, con ejemplos concretos, qué debes mirar, qué preguntar y cómo detectar las trampas más habituales.»**


## <a id="a12"></a>12. ¿Cómo dos Felicity Solar de 8 kW y baterías de litio de 280 Ah garantizan 16 kW en el hogar?

[Ver artículo](https://unautonomo.com/articulos/como-dos-felicity-solar-de-8-kw-y-baterias-de-litio-de-280-ah-garantizan-16-kw-en-el-hogar) · 39 bloques

> Con la nueva apertura, la segunda frase de P1 («Dos inversores Felicity Solar de 8 kW con dos baterías de litio de 280 Ah entregan 16 kW…») queda repetida y puede quitarse. Los subtítulos van antes de la segunda mitad de P15 y P17: solo hacen falta si se dividen. El título y el slug actuales dicen «garantizan», más de lo que sostiene el texto. P17 usa «costo» (mejor «coste»).

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿Cómo dos Felicity Solar de 8 kW y baterías de litio de 280 Ah garantizan 16 kW en el hogar?<br>*92 car. · 960 px* | **Dos Felicity Solar de 8 kW y baterías de 280 Ah**<br>*47 car. · 552 px* |
| Resumen | Análisis de una instalación con dos inversores Felicity Solar de 8 kW en paralelo y dos baterías de litio de 280 Ah que suministran 16 kW a una vivienda, incluso durante cortes de red.<br>*184 car.* | **Dos inversores Felicity Solar de 8 kW en paralelo suman 16 kW y, con dos baterías de litio de 280 Ah y respaldo configurado, mantienen la casa en un corte.**<br>*155 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La demanda de independencia energética y la necesidad de afrontar cortes eléctricos impulsan configuraciones fotovoltaicas robustas. | **Dos inversores Felicity Solar de 8 kW en paralelo suman 16 kW, y dos baterías de litio de 280 Ah los respaldan durante los cortes.** |

**Párrafos de más de 80 palabras**

- P15 (83 palabras): Dividir antes de «Para dimensionar correctamente el sistema…» (42 + 41).
- P17 (82 palabras): Dividir antes de «Para quienes buscan opciones más económicas…» (41 + 41).

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «La importancia de un sistema energético resiliente», antes de P15: H3 **Dimensionar con los aportes reales**
- En «¿Qué otras soluciones hay en el mercado?», antes de P17: H3 **Opciones más económicas**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P21 (29 palabras): Dejar: cierra la respuesta con un enlace útil; unirlo a P20 lo dejaría en 82 palabras.

**Datos por verificar antes de aplicar**

- 16 kW en paralelo y respaldo durante cortes (resumen y apertura): el artículo remite a las fichas de Felicity Solar sin enlace concreto y condiciona el respaldo a que los inversores estén configurados para ello.


## <a id="a13"></a>13. Cómo elegir instalador de placas solares: 9 preguntas antes de contratar

[Ver artículo](https://unautonomo.com/articulos/como-elegir-instalador-de-placas-solares-9-preguntas-antes-de-contratar) · 34 bloques

> El resumen actual cumple la longitud, pero dice «doce preguntas» y el artículo tiene nueve; por eso se propone otro. P2 dice «Las siguientes doce cuestiones, agrupadas en seis bloques»: debería decir «Las siguientes nueve preguntas». La cifra de 4.000-9.000 € de la apertura actual no tiene enlace.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Cómo elegir instalador de placas solares: 9 preguntas antes de contratar<br>*72 car. · 773 px* | **Elegir instalador de placas solares: 9 preguntas**<br>*48 car. · 550 px* |
| Resumen | Guía con doce preguntas clave para seleccionar un instalador de placas solares, verificar su solvencia y evitar riesgos antes de firmar el contrato.<br>*148 car.* | **Antes de contratar un instalador, comprueba su habilitación, garantías, seguro y solvencia. Estas 9 preguntas te ayudan a comparar y evitar riesgos.**<br>*148 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La instalación de placas solares para autoconsumo exige una inversión que, según datos del sector, suele situarse entre 4.000 y 9.000 euros para una vivienda unifamiliar media en España. | **Para elegir instalador, comprueba su habilitación, su experiencia, qué incluye el presupuesto, las garantías, el seguro y su solvencia antes de firmar.** |
| P7 · ¿Qué incluye exactamente el presupuesto y qué partidas pueden variar? | Un presupuesto comparable debe desglosar los módulos fotovoltaicos (marca, modelo, potencia y garantía), el inversor, la estructura de montaje, el cableado y protecciones, la mano de obra, la legalización y los trámites con la distribuidora. | **Un presupuesto comparable desglosa cada componente con marca y modelo, la mano de obra, la legalización y los trámites con la distribuidora.** |
| P15 · ¿Es obligatorio contratar un seguro de responsabilidad civil al instalador? | No existe una obligación legal general para todas las instalaciones, pero muchas comunidades autónomas y la mayoría de los fabricantes de módulos exigen que el instalador cuente con un seguro de responsabilidad civil. | **No hay una obligación legal general, pero muchas comunidades autónomas y fabricantes exigen al instalador un seguro de responsabilidad civil.** |
| P16 · ¿Cómo se puede comprobar si el instalador está al corriente de pago? | La solvencia financiera del instalador puede verificarse mediante la solicitud del certificado de estar al corriente de pago con la Agencia Tributaria y la Seguridad Social, que la empresa debe poder aportar. | **Pide a la empresa el certificado de estar al corriente de pago con la Agencia Tributaria y la Seguridad Social.** |
| P18 · ¿Qué señales de alerta deben llevar a descartar una oferta? | Las ofertas que exigen un pago anticipado superior al 30 % del total, que no identifican la marca y modelo de los componentes o que prometen rentabilidades garantizadas sin estudio previo son señales de alerta. | **Son señales de alerta las ofertas que piden más del 30 % por adelantado, no identifican los componentes o garantizan rentabilidades sin estudio previo.** |

**Párrafos de más de 80 palabras**

- P15 (86 palabras): Con la nueva primera frase (20 palabras en lugar de 33) queda en unas 73 palabras y no hace falta dividir.

**Datos por verificar antes de aplicar**

- Umbral del 30 % de pago anticipado como señal de alerta (primera frase de P18): el artículo no da fuente.


## <a id="a14"></a>14. ¿Cómo leer tu factura de la luz con autoconsumo?

[Ver artículo](https://unautonomo.com/articulos/como-leer-tu-factura-de-la-luz-con-autoconsumo) · 36 bloques

> El título ya cumple. En P4, si se acepta la nueva primera frase, la imagen del agua puede pasar a la segunda: «Piensa en la red como la tubería general, en tus placas como un depósito propio y en tu consumo como el grifo»; si no, la frase «La factura refleja cuánta agua tomas…» queda sin contexto. En P21, los enlaces deben pasar a «CNMC» e «IDAE».

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Resumen | Interpretar la factura eléctrica con placas solares exige entender la energía consumida de la red, la autoconsumida, los excedentes y la compensación simplificada. Te explicamos cada concepto con un ejemplo práctico y te ayudamos a comprobar el ahorro real de tu instalación.<br>*275 car.* | **Tu factura con autoconsumo separa la energía comprada a la red de los excedentes compensados, y la autoconsumida no se paga. Te lo explicamos con un ejemplo.**<br>*157 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Cada vez son más los hogares que instalan placas solares para producir su propia electricidad. | **En la factura con autoconsumo, fíjate en la energía comprada a la red, que pagas, y en los excedentes, que se descuentan como compensación.** |
| P4 · Los conceptos básicos que debes conocer | Piensa en la electricidad como el agua: la red es la tubería general, tus placas son un depósito propio y tu consumo es el grifo que abres. | **Los conceptos clave son la energía consumida de la red, la autoconsumida y los excedentes, que se compensan en la factura.** |
| P5 · ¿Cómo identificar la energía autoconsumida y los excedentes? | La energía autoconsumida no suele aparecer como importe a pagar, pero puede mostrarse en el apartado de información al consumidor o en el detalle de la lectura del contador. | **La energía autoconsumida no se cobra, pero puede aparecer en la información al consumidor o en el detalle de lecturas del contador.** |
| P21 · Fuentes y referencias | Para elaborar este artículo se han consultado fuentes como la Comisión Nacional de los Mercados y la Competencia (CNMC) , que regula el sector eléctrico, y el Instituto para la Diversificación y Ahorro de la Energía (IDAE) , que ofrece guías sobre autoconsumo. | **Las fuentes son la CNMC, que regula el sector eléctrico, y el IDAE, que publica guías sobre autoconsumo.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Cómo identificar la energía autoconsumida y los excedentes?», antes de P7: H3 **Ejemplo de un día**
- En «¿Qué es la compensación simplificada?», antes de P10: H3 **Cómo aparece en la factura**


## <a id="a15"></a>15. Cómo pedir la subvención de baterías de almacenamiento paso a paso

[Ver artículo](https://unautonomo.com/articulos/como-pedir-la-subvencion-de-baterias-de-almacenamiento-paso-a-paso) · 42 bloques

> El artículo no enlaza ninguna convocatoria ni fuente oficial. P23 termina con «¡Mucho ánimo con tu solicitud!» (exclamación) y P6 y P11 usan primera persona del singular («enumero», «te he dado»).

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Cómo pedir la subvención de baterías de almacenamiento paso a paso<br>*66 car. · 759 px* | **Cómo pedir la subvención de baterías paso a paso**<br>*48 car. · 579 px* |
| Resumen | Guía práctica para solicitar las ayudas públicas a la instalación de baterías de almacenamiento solar, con requisitos, documentación y trámites explicados de forma sencilla.<br>*173 car.* | **La ayuda para baterías se pide a tu comunidad autónoma, con el presupuesto de un instalador registrado. Te explicamos requisitos, documentos y plazos.**<br>*150 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Instalar una batería solar en casa y aprovechar las ayudas públicas es posible si sigues un proceso ordenado. | **La subvención de baterías se pide a tu comunidad autónoma, normalmente por internet, con el presupuesto de un instalador registrado y tu documentación.** |

**Párrafos de menos de 40 palabras** (prioridad baja)

- P6 (36 palabras): Dejar: introduce la lista de documentos.


## <a id="a16"></a>16. Comparando Huawei LUNA2000 vs BYD vs Pylontech ¿Cuál es mejor?

[Ver artículo](https://unautonomo.com/articulos/comparando-huawei-luna2000-vs-byd-vs-pylontech-cual-es-mejor) · 38 bloques

> P22 enlaza «Huawei LUNA2000 vs BYD vs Pylontech: comparativa real», que parece el propio artículo o un duplicado: revisar. Los precios por kWh son de principios de 2024 y conviene actualizarlos.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Comparando Huawei LUNA2000 vs BYD vs Pylontech ¿Cuál es mejor?<br>*62 car. · 762 px* | **Huawei LUNA2000, BYD o Pylontech: ¿cuál elegir?**<br>*47 car. · 585 px* |
| Resumen | Analizamos las baterías solares Huawei LUNA2000, BYD y Pylontech con criterios homogéneos: capacidad, rendimiento, precio, facilidad de uso e integración. Te ayudamos a elegir la mejor opción para tu vivienda.<br>*209 car.* | **Pylontech suele ser la más barata por kWh, BYD la más compatible y Huawei LUNA2000 la mejor integrada con sus inversores. Compara eficiencia y precio.**<br>*150 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Huawei LUNA2000, BYD y Pylontech son las baterías solares más habituales en instalaciones residenciales, pero no funcionan igual ni se adaptan a los mismos perfiles. | **Ninguna es mejor en todo: Huawei LUNA2000 encaja si usas inversor Huawei, BYD si quieres compatibilidad y Pylontech si buscas el menor precio.** |
| P13 · Ventajas y desventajas de cada modelo | Huawei LUNA2000 destaca por su alta eficiencia, integración total con inversores Huawei, diseño compacto y monitorización sencilla; sin embargo, solo es compatible con Huawei, su precio es algo superior y su modularidad en bloques de 5 kWh es menos flexible. | **Huawei LUNA2000 destaca por su eficiencia, su integración con inversores Huawei y su diseño compacto. Sus pegas: solo funciona con Huawei, cuesta algo más y sus módulos de 5 kWh son menos flexibles.** |
| P19 · ¿Qué diferencia hay entre alto y bajo voltaje en una batería solar? | Las baterías de alto voltaje (como Huawei y BYD) trabajan con tensiones superiores a 100 V, lo que reduce las pérdidas en el cableado y simplifica la instalación. | **Las baterías de alto voltaje, como Huawei y BYD, superan los 100 V, lo que reduce pérdidas en el cableado y simplifica la instalación.** |
| P22 · Para seguir profundizando | Si quieres ampliar información sobre almacenamiento y autoconsumo, te recomiendo estos artículos: batería virtual vs batería física: cuál te conviene y placas bifaciales: ¿merecen la pena en una vivienda? | **Para ampliar, lee batería virtual vs batería física: cuál te conviene y placas bifaciales: ¿merecen la pena en una vivienda?** |

**Párrafos de más de 80 palabras**

- P2 (83 palabras): Quitar la frase de relleno «Las tres son válidas, pero responden a filosofías distintas.» (queda en unas 74 palabras).
- P10 (90 palabras): Dividir antes de «En cuanto al uso diario, las tres ofrecen aplicaciones móviles…» (40 + 50).
- P22 (84 palabras): Quitar la frase «Antes de decidir, consulta con un instalador profesional que valore tu caso concreto.», que repite P18; con la nueva primera frase queda en unas 62 palabras.

**Datos por verificar antes de aplicar**

- Pylontech como la más barata por kWh (resumen y apertura): sale de precios de mercado «recogidos en 2024», sin enlace.


## <a id="a17"></a>17. Compensación de excedentes: qué es y cómo solicitarla a tu comercializadora

[Ver artículo](https://unautonomo.com/articulos/compensacion-de-excedentes-que-es-y-como-solicitarla-a-tu-comercializadora) · 35 bloques

> El resumen actual dice que permite «vender la energía sobrante», y el propio artículo aclara que no es una venta: el nuevo lo corrige. El título nuevo deja fuera «qué es» para caber en 600 px.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Compensación de excedentes: qué es y cómo solicitarla a tu comercializadora<br>*75 car. · 823 px* | **Compensación de excedentes: cómo solicitarla**<br>*44 car. · 546 px* |
| Resumen | La compensación de excedentes permite a los autoconsumidores vender la energía sobrante a la red y ahorrar en la factura. Descubre cómo funciona y cómo solicitarla.<br>*164 car.* | **Tu comercializadora descuenta de la factura el valor de la energía solar que viertes a la red. Te explicamos requisitos, límites y cómo solicitarla.**<br>*148 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La compensación de excedentes se ha convertido en uno de los mecanismos más atractivos para los propietarios de instalaciones de autoconsumo solar. | **Para obtener la compensación de excedentes, tu instalación debe estar legalizada y debes firmar el acuerdo con una comercializadora que la ofrezca.** |

**Párrafos de más de 80 palabras**

- P3 (88 palabras): Quitar la frase «A través de él, la energía excedentaria que los paneles solares generan y no se consume en el hogar se inyecta a la red de distribución.», que repite la sección siguiente (queda en unas 62 palabras); la frase que sigue pasaría a «La comercializadora valora la energía vertida y la resta…».
- P5 (81 palabras): Quitar la frase de relleno «El funcionamiento es sencillo desde el punto de vista del usuario.» (queda en unas 70 palabras).
- P9 (86 palabras): Quitar la frase «No todas las comercializadoras lo permiten, y algunas lo limitan a determinadas tarifas.», que repite la anterior (queda en unas 73 palabras). Dividir no deja dos párrafos de 40.
- P20 (85 palabras): Quitar la frase de relleno «Con la información adecuada, el usuario puede tomar decisiones que maximicen el ahorro y la sostenibilidad de su hogar.» (queda en unas 67 palabras).

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Cómo funciona el mecanismo de compensación», antes de P7: H3 **Límites de la compensación**
- En «Ventajas y limitaciones del sistema», antes de P15: H3 **Fiscalidad de la compensación**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P10 (23 palabras): Dejar: introduce la lista de pasos.
- P11 (27 palabras): Dejar: introduce la tabla.


## <a id="a18"></a>18. Comunidades energéticas locales: qué son y cómo unirse

[Ver artículo](https://unautonomo.com/articulos/comunidades-energeticas-locales-que-son-y-como-unirse) · 40 bloques

> Con la nueva apertura, la segunda frase del párrafo 1 repite quién participa; puede quedar en «Así, en lugar de limitarse a comprar electricidad a una gran comercializadora, producen y consumen la suya». El párrafo 5 repite «voz y voto» del párrafo 4.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Comunidades energéticas locales: qué son y cómo unirse<br>*54 car. · 641 px* | **Comunidades energéticas locales: cómo unirte**<br>*44 car. · 544 px* |
| Resumen | Descubre qué son las comunidades energéticas locales, cómo funcionan y cómo puedes unirte para producir y consumir tu propia energía renovable.<br>*143 car.* | **Una comunidad energética local reúne a vecinos, pymes y ayuntamientos para producir y compartir energía renovable. Te explicamos cómo funciona y cómo unirte.**<br>*157 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Las comunidades energéticas locales son una de las fórmulas más interesantes para participar en la transición energética desde el ámbito ciudadano. | **Una comunidad energética local es una entidad de socios voluntarios, como vecinos, pymes o ayuntamientos, que generan y comparten energía renovable de su entorno.** |
| P9 · Datos clave sobre las comunidades energéticas en España | Según datos del Instituto para la Diversificación y Ahorro de la Energía (IDAE), en España existen ya más de 300 comunidades energéticas en funcionamiento o en fase de desarrollo, y el potencial de crecimiento es enorme. | **Según el IDAE, en España hay más de 300 comunidades energéticas en funcionamiento o en fase de desarrollo.** |
| P22 · Perspectivas de futuro y retos | El futuro de las comunidades energéticas locales pasa por superar barreras como la complejidad administrativa, la falta de información y la resistencia de las grandes comercializadoras. | **Su futuro depende de superar barreras como la complejidad administrativa, la falta de información y la resistencia de las grandes comercializadoras.** |

**Párrafos de más de 80 palabras**

- P15 (88 palabras): Dividir tras «…requisitos de participación abierta y voluntaria.»; el segundo párrafo empieza por «Además, si la comunidad quiere vender excedentes a la red…» (48 y 40 palabras).

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Qué es una comunidad energética local?», antes de P5: H3 **Socios, beneficios y marco europeo**
- En «Cómo funciona una comunidad energética: el mecanismo explicado», antes de P8: H3 **Excedentes compartidos entre vecinos**
- En «Perspectivas de futuro y retos», antes de P24: H3 **Más información y fuentes oficiales**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P10 (38 palabras): Dejar: es la transición que introduce la tabla comparativa (unirlo al párrafo 9 lo dejaría en más de 100 palabras).

**Datos por verificar antes de aplicar**

- «Más de 300 comunidades energéticas en España» (atribuido al IDAE en el párrafo 9, sin enlace a una fuente concreta).


## <a id="a19"></a>19. Conexión en paralelo de paneles solares

[Ver artículo](https://unautonomo.com/articulos/conexion-en-paralelo-de-paneles-solares) · 38 bloques

> Con la nueva apertura, la frase siguiente del párrafo 1 puede empezar por «Es una de las tres configuraciones básicas, junto con la serie y la mixta, y determina…».

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Resumen | La conexión en paralelo de paneles solares es una de las tres configuraciones básicas. Este artículo compara serie, paralelo y mixta, con ventajas, desventajas y criterios de elección.<br>*184 car.* | **En paralelo, la tensión es la de un panel y las corrientes se suman. Comparamos serie, paralelo y mixta, con ventajas, límites y cuándo usar cada una.**<br>*150 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La conexión en paralelo de paneles solares es una de las tres formas fundamentales de interconectar módulos fotovoltaicos en una instalación. | **En la conexión en paralelo se unen los positivos y los negativos de todos los paneles: la tensión se mantiene y las corrientes se suman.** |
| P6 · ¿Cuáles son las tres configuraciones principales? | La conexión en serie suma tensiones y mantiene la corriente; la conexión en paralelo mantiene la tensión y suma corrientes; la configuración mixta busca un equilibrio entre ambas para adaptarse a inversores con rangos de tensión y corriente específicos. | **Las tres configuraciones son serie, que suma tensiones; paralelo, que suma corrientes, y mixta, que combina ambas para adaptarse al inversor.** |
| P12 · Aspectos técnicos clave a tener en cuenta | La norma IEC 62548 recoge requisitos específicos para la protección de las instalaciones fotovoltaicas, y los fabricantes de módulos suelen indicar la corriente máxima de fusible recomendada. | **El primer aspecto clave es la protección: la norma IEC 62548 recoge sus requisitos y los fabricantes indican la corriente máxima de fusible.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Qué es la conexión en paralelo de paneles solares y cómo funciona?», antes de P4: H3 **Paneles iguales y protecciones**
- En «Aspectos técnicos clave a tener en cuenta», antes de P14: H3 **Sombreado y sección del cableado**
- En «Ejemplo práctico con dos paneles solares», antes de P17: H3 **La configuración depende del equipo**
- En «¿Cómo afecta el sombreado a una conexión en paralelo?», antes de P22: H3 **Criterios para decidir**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P6 (39 palabras): Unir con el párrafo 7 (con la frase nueva quedan unas 54 palabras).
- P7 (33 palabras): Unir con el párrafo 6.
- P8 (39 palabras): Dejar: es la transición que introduce la lista de ventajas y desventajas.
- P10 (39 palabras): Dejar: es la transición que introduce la lista de escenarios.
- P22 (24 palabras): Unir con el párrafo 23, bajo el subtítulo «Criterios para decidir» (unas 68 palabras).


## <a id="a20"></a>20. ¿Cuál es la forma correcta para dimensionar baterías en instalaciones renovables?

[Ver artículo](https://unautonomo.com/articulos/cual-es-la-forma-correcta-para-dimensionar-baterias-en-instalaciones-renovables) · 39 bloques

> El párrafo 2 tiene un error gramatical: «es fundamental que se suman los aportes» debe ser «es fundamental sumar los aportes». La expresión «sumar los aportes energéticos reales de cada fuente» se repite en casi todas las secciones; conviene aligerarla.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿Cuál es la forma correcta para dimensionar baterías en instalaciones renovables?<br>*81 car. · 863 px* | **Cómo dimensionar baterías en sistemas renovables**<br>*48 car. · 589 px* |
| Resumen | Calcular correctamente las baterías requiere sumar los aportes energéticos reales de cada fuente y considerar el consumo diario y los días de autonomía. Te explicamos cómo hacerlo.<br>*180 car.* | **Para dimensionar baterías, multiplica el consumo diario por los días de autonomía y divide por la profundidad de descarga y la eficiencia. Con un ejemplo.**<br>*154 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Calcular la capacidad de las baterías en una instalación autónoma exige sumar los aportes energéticos reales de cada fuente. | **Para dimensionar una batería, multiplica el consumo diario por los días de autonomía y divide el resultado por la profundidad de descarga y la eficiencia.** |


## <a id="a21"></a>21. ¿Cuál es la mejor orientación e inclinación para las placas solares?

[Ver artículo](https://unautonomo.com/articulos/cual-es-la-mejor-orientacion-e-inclinacion-para-las-placas-solares) · 34 bloques

> El resumen actual no da la respuesta, por eso se propone uno nuevo aunque no tenía aviso. El encabezado «Cuál es la inclinación recomendada según la latitud y el uso?» no lleva «¿». En el H2 «Algunos tips…», «tips» puede cambiarse por «consejos».

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿Cuál es la mejor orientación e inclinación para las placas solares?<br>*68 car. · 724 px* | **Mejor orientación e inclinación para placas solares**<br>*51 car. · 576 px* |
| Resumen | Cómo maximizar el rendimiento solar según el tipo de cubierta: ángulos, orientación y ajustes clave para tejados inclinados, planos y de teja.<br>*142 car.* | **En España, orienta las placas al sur con una inclinación de 30° a 35°. Te explicamos cómo ajustarlas en tejados inclinados, planos y de teja.**<br>*141 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La orientación e inclinación ideal de las placas en tejado inclinado, plano o de teja determina el rendimiento solar. | **La mejor orientación para las placas solares en España es el sur, con una inclinación de 30° a 35°, cercana a la latitud.** |
| P9 · Algunos tips de orientación para tejados inclinados, planos y de teja | En un tejado inclinado, la estructura suele adaptarse fácilmente a la inclinación existente, pero si esta es muy pronunciada, más de 45°, puede ser necesario usar estructuras coplanares o incluso modificar la orientación de los paneles. | **En un tejado inclinado se suele aprovechar la inclinación existente; si supera los 45°, puede hacer falta una estructura coplanar o reorientar los paneles.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Algunos tips de orientación para tejados inclinados, planos y de teja», antes de P11: H3 **Cubiertas de teja**
- En «¿Cómo afecta la orientación e inclinación a la tarifa solar con batería virtual?», antes de P19: H3 **Conclusión y fuentes para contrastar**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P9 (36 palabras): Unir con el párrafo 10 (tejados inclinados y planos; unas 77 palabras con la frase nueva).

**Datos por verificar antes de aplicar**

- Inclinación recomendada de 30° a 35° en España (párrafo 7: «se suelen recomendar», sin fuente concreta enlazada).


## <a id="a22"></a>22. ¿Cuándo conviene un inversor híbrido o de red?

[Ver artículo](https://unautonomo.com/articulos/cuando-conviene-un-inversor-hibrido-o-de-red) · 41 bloques

> La frase que se sustituye en la apertura explica qué hace un inversor; si se quiere conservar, puede pasar a la segunda frase del párrafo 1. El párrafo 25 cierra con «Fuentes externas consultadas…», que encaja mejor como párrafo aparte fuera de la pregunta frecuente.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Resumen | Descubre las diferencias clave entre un inversor híbrido y uno de red, y aprende a elegir el más adecuado según tus necesidades energéticas.<br>*140 car.* | **Elige un inversor de red si no vas a poner baterías y uno híbrido si quieres almacenar energía o tener respaldo ante cortes. Te explicamos sus diferencias.**<br>*155 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | El inversor transforma la corriente continua de los paneles en corriente alterna para el consumo o la red. | **Conviene un inversor de red si no vas a instalar baterías, y uno híbrido si quieres almacenar energía o tener respaldo ante cortes.** |
| P14 · ¿Cuándo conviene un inversor híbrido? | Conviene cuando se busca maximizar el autoconsumo, almacenar energía para usarla de noche o en momentos de baja producción, o cuando se necesita respaldo eléctrico ante cortes de red. | **Conviene si quieres maximizar el autoconsumo, guardar energía para la noche o tener respaldo ante cortes de red.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Qué es un inversor de red y cómo funciona?», antes de P5: H3 **Ventajas y límites del inversor de red**
- En «¿Qué es un inversor híbrido y cómo funciona?», antes de P8: H3 **Ampliaciones y mantenimiento**
- En «¿Qué papel tienen las baterías y la conexión en paralelo?», antes de P21: H3 **Batería virtual frente a batería física**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P9 (39 palabras): Dejar: es la transición que introduce la tabla comparativa.
- P17 (36 palabras): Dejar: es la transición que introduce la lista de factores.


## <a id="a23"></a>23. ¿Cuánta energía produce una placa de 450 W al día?

[Ver artículo](https://unautonomo.com/articulos/cuanta-energia-produce-una-placa-de-450-w-al-dia) · 36 bloques

> Con la nueva apertura, la frase «La respuesta no es única: depende de la irradiación…» del párrafo 1 puede quedar en «La cifra depende de la irradiación que recibe el panel, que varía mucho entre provincias». La frase nueva del párrafo 10 sustituye a la mención de la irradiación media anual, que puede añadirse a la segunda frase. Los párrafos 13 y 22 tienen casi el mismo texto.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿Cuánta energía produce una placa de 450 W al día?<br>*50 car. · 602 px* | **Cuánta energía produce una placa de 450 W al día**<br>*48 car. · 580 px* |
| Resumen | La energía diaria de una placa solar de 450 W varía según la irradiación de cada provincia. Este artículo explica el cálculo, ofrece datos por provincia y analiza los factores que influyen.<br>*189 car.* | **Una placa de 450 W genera de media entre 1,30 y 1,98 kWh al día, según la provincia (valores orientativos). Te explicamos el cálculo y sus factores.**<br>*148 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La producción diaria de una placa solar de 450 W es una de las consultas más habituales entre quienes consideran instalar autoconsumo fotovoltaico. | **Una placa de 450 W produce entre 1,30 y 1,98 kWh al día de media anual en España, según la irradiación de cada provincia.** |
| P3 · ¿Qué significa que una placa sea de 450 W? | La potencia nominal de 450 W (vatios pico, Wp) indica la producción máxima que el panel puede alcanzar en condiciones estándar de laboratorio: irradiancia de 1000 W/m², temperatura de célula de 25 °C y espectro AM 1.5. | **Significa que su potencia máxima es de 450 W (vatios pico, Wp) en condiciones estándar de laboratorio. Esas condiciones son una irradiancia de 1000 W/m², 25 °C de temperatura de célula y espectro AM 1.5.** |
| P10 · Producción estimada por provincia | La siguiente tabla recoge estimaciones de energía diaria producida por una placa de 450 W en distintas provincias españolas, calculadas con datos de irradiación media anual y un factor de rendimiento de 0,8. | **Según la tabla, una placa de 450 W produce de 1,30 kWh diarios en Bilbao a 1,98 kWh en Almería, con un rendimiento de 0,8.** |
| P14 · Ejemplo práctico: una vivienda en Madrid y otra en La Coruña | Para ilustrar la diferencia provincial, considérese una instalación de autoconsumo con una sola placa de 450 W en Madrid y otra en La Coruña, ambas con orientación sur e inclinación de 30°. | **La misma placa de 450 W, orientada al sur e inclinada 30°, rinde más en Madrid que en La Coruña.** |
| P17 · Aplicaciones y contexto del autoconsumo fotovoltaico | Conocer la producción diaria de una placa de 450 W es útil para dimensionar instalaciones de autoconsumo, calcular el retorno de la inversión y comparar ofertas. | **La producción diaria de una placa de 450 W sirve para dimensionar el autoconsumo, calcular el retorno de la inversión y comparar ofertas.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Qué significa que una placa sea de 450 W?», antes de P5: H3 **Horas solares pico y rendimiento**
- En «¿Cómo se calcula la energía diaria de un panel de 450 W?», antes de P9: H3 **La fórmula aplicada a 450 W**
- En «Ejemplo práctico: una vivienda en Madrid y otra en La Coruña», antes de P15: H3 **Qué parte del consumo cubre**
- En «Aplicaciones y contexto del autoconsumo fotovoltaico», antes de P19: H3 **Dónde consultar la irradiación de tu zona**

**Datos por verificar antes de aplicar**

- Producción de 1,30 a 1,98 kWh/día por provincia (tabla de HSP del artículo; PVGIS y CIEMAT solo se citan como herramientas generales, sin la fuente concreta de cada valor).


## <a id="a24"></a>24. Cuánto cuesta instalar placas solares en una casa: precios, factores y datos clave

[Ver artículo](https://unautonomo.com/articulos/cuanto-cuesta-instalar-placas-solares-en-una-casa-precios-factores-y-datos-clave) · 36 bloques

> Con la nueva apertura sobra la frase «La pregunta clave es cuánto cuesta.» del párrafo 1. El resumen actual daba 3.000-12.000 €, cifras que no aparecen así en el cuerpo; el nuevo usa los rangos de la tabla. Las secciones «Normativa y trámites» y «Perspectiva de futuro» van después de las preguntas frecuentes; convendría moverlas delante.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Cuánto cuesta instalar placas solares en una casa: precios, factores y datos clave<br>*82 car. · 855 px* | **Cuánto cuesta instalar placas solares en una casa**<br>*49 car. · 575 px* |
| Resumen | El coste de instalar placas solares en una vivienda depende de la potencia, el tipo de instalación y las ayudas disponibles. Los precios medios se sitúan entre 3.000 y 12.000 euros para sistemas residenciales.<br>*209 car.* | **Una instalación de 3 a 8 kWp cuesta, de forma orientativa, entre 3.500 y 10.500 € sin batería ni ayudas. Te explicamos qué sube o baja el precio.**<br>*145 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Instalar placas solares en una vivienda reduce el consumo eléctrico y avanza hacia la autosuficiencia energética. | **Instalar placas solares en una casa cuesta de forma orientativa entre 3.500 y 10.500 euros para 3 a 8 kWp, sin batería ni ayudas.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Qué determina el precio de una instalación solar residencial», antes de P4: H3 **El coste de añadir baterías**
- En «Ejemplos concretos de presupuesto», antes de P10: H3 **Presupuesto con batería**
- En «Normativa y trámites que influyen en el coste final», antes de P19: H3 **Diferencias entre comunidades autónomas**
- En «Perspectiva de futuro y evolución de precios», antes de P22: H3 **Fuentes para contrastar presupuestos**

**Datos por verificar antes de aplicar**

- Rangos de 3.500 a 10.500 € para 3 a 8 kWp (tabla de precios orientativos del párrafo 5, sin fuente concreta enlazada).


## <a id="a25"></a>25. Cuánto duran las placas solares y cuánto se degradan: lo que debes saber antes de instalarlas

[Ver artículo](https://unautonomo.com/articulos/cuanto-duran-las-placas-solares-y-cuanto-se-degradan-lo-que-debes-saber-antes-de-instalarlas) · 43 bloques

> La fuga «de forma cercana» del párrafo 2 no venía marcada por el sistema. Con la nueva apertura, el resto del párrafo 1 sobra en parte: «Es una duda muy razonable» ya no encaja y «La buena noticia es que…» repite la idea. La frase nueva del párrafo 12 quita «se compensa con la subida del precio de la luz», que ya aparece en el mismo párrafo; esa afirmación no tiene fuente.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Cuánto duran las placas solares y cuánto se degradan: lo que debes saber antes de instalarlas<br>*93 car. · 971 px* | **Cuánto duran las placas solares y su degradación**<br>*48 car. · 572 px* |
| Resumen | Descubre la vida útil real de los paneles solares, cómo se degradan con el tiempo y qué factores influyen en su rendimiento. Te contamos todo con ejemplos claros.<br>*162 car.* | **Las placas solares duran entre 25 y 30 años y pierden entre un 0,3% y un 0,8% de rendimiento al año. Te explicamos qué influye y cómo alargar su vida.**<br>*150 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Si estás pensando en instalar placas solares, seguramente te habrás preguntado cuánto duran y cuánto se degradan con el paso del tiempo. | **Las placas solares tienen una vida útil estimada de 25 a 30 años, y muchas siguen produciendo pasados los 35, con una degradación lenta.** |
| P5 · Vida útil media: ¿cuántos años aguantan las placas solares? | La mayoría de los paneles fotovoltaicos instalados hoy tienen una vida útil estimada de entre 25 y 30 años, aunque muchos siguen funcionando más allá de los 35 años con un rendimiento algo menor. | **La mayoría de los paneles actuales duran entre 25 y 30 años, y muchos siguen funcionando pasados los 35 con menor rendimiento.** |
| P12 · Cómo afecta la degradación a tu ahorro y a la amortización | La degradación reduce ligeramente la producción anual, pero el impacto en el ahorro es pequeño y se compensa con la subida del precio de la luz. | **La degradación reduce poco la producción anual, así que su efecto en el ahorro es pequeño.** |
| P19 · ¿Cuántos años duran realmente las placas solares? | La mayoría de los paneles solares de calidad duran entre 25 y 30 años, e incluso más allá de los 35 años siguen produciendo electricidad, aunque con menor rendimiento. | **Las placas solares de calidad duran entre 25 y 30 años, y muchas siguen produciendo pasados los 35, aunque rinden menos.** |

**Párrafos de más de 80 palabras**

- P3 (87 palabras): Dividir tras «…para la misma cantidad de luz solar.»; el segundo párrafo empieza por «No se trata de un fallo repentino…» (48 y 39 palabras; no hay corte que deje los dos en 40 o más).

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Vida útil media: ¿cuántos años aguantan las placas solares?», antes de P7: H3 **Influencia del clima y la instalación**
- En «Ejemplos prácticos: así se degradan tus placas en la vida real», antes de P16: H3 **Averías frente a degradación**

**Instrucciones de la IA dentro del texto**

- «Te lo contamos de forma cercana, con ejemplos y datos concretos, para que tomes decisiones con confianza.» → **«Te lo contamos con ejemplos y datos concretos, para que tomes decisiones con confianza.»**

**Datos por verificar antes de aplicar**

- Vida útil de 25 a 30 años y funcionamiento más allá de los 35 (sin fuente concreta enlazada).
- Degradación anual del 0,3% al 0,8% (sin fuente concreta enlazada).


## <a id="a26"></a>26. ¿Cuánto pagan por kWh de excedentes según la comercializadora?

[Ver artículo](https://unautonomo.com/articulos/cuanto-pagan-por-kwh-de-excedentes-segun-la-comercializadora) · 32 bloques

> La apertura sustituye a «No todas las compañías ofrecen las mismas condiciones…», cuya idea queda en la frase nueva. Conviene revisar que los precios y servicios (batería virtual, límite del 50%) siguen vigentes para cada compañía.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿Cuánto pagan por kWh de excedentes según la comercializadora?<br>*62 car. · 730 px* | **Cuánto pagan las comercializadoras por excedentes**<br>*49 car. · 594 px* |
| Resumen | Descubre cuánto pagan las comercializadoras por tus excedentes solares y compara las opciones para elegir la que mejor se adapte a tu perfil.<br>*141 car.* | **Iberdrola, Som Energia, Holaluz y Lucera pagan entre 0,10 y 0,13 €/kWh por tus excedentes. Compara también la modalidad de compensación y sus límites.**<br>*150 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | No todas las compañías ofrecen las mismas condiciones por los excedentes solares, ni los precios son iguales. | **Las comercializadoras analizadas pagan entre 0,10 y 0,13 €/kWh por los excedentes solares, y no todas ofrecen las mismas condiciones.** |

**Párrafos de más de 80 palabras**

- P2 (83 palabras): Dividir tras «…precios fijos por kWh vertido.»; el segundo párrafo empieza por «Conviene revisar bien las condiciones…» (42 y 41 palabras).

**Datos por verificar antes de aplicar**

- Precios de 0,10 a 0,13 €/kWh por comercializadora (tabla y pregunta frecuente, sin fuente concreta enlazada; son precios que cambian a menudo y conviene fecharlos).


## <a id="a27"></a>27. Cuánto se ahorra en la factura de la luz con placas solares: claves y datos

[Ver artículo](https://unautonomo.com/articulos/cuanto-se-ahorra-en-la-factura-de-la-luz-con-placas-solares-claves-y-datos) · 31 bloques

> El resumen actual decía «entre el 30% y el 70%»; el 70% no aparece en el cuerpo visible, por eso el nuevo usa el rango del párrafo 18. Con la nueva apertura, las frases «La pregunta que más se repite…» y «La respuesta no es única…» del párrafo 1 pueden resumirse en «Depende de la ubicación, el tamaño de la instalación, los hábitos de consumo y el precio de la luz».

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Cuánto se ahorra en la factura de la luz con placas solares: claves y datos<br>*75 car. · 788 px* | **Cuánto se ahorra en la factura con placas solares**<br>*49 car. · 570 px* |
| Resumen | El ahorro en la factura eléctrica con placas solares depende del autoconsumo, la ubicación y el precio de la luz. Los expertos cifran el recorte entre el 30% y el 70% del coste anual.<br>*183 car.* | **El ahorro con placas solares va del 30% a más del 60% del término de energía, según el autoconsumo, la ubicación y el precio de la luz. Con ejemplos.**<br>*149 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La instalación de placas solares en viviendas y empresas se ha extendido en España como una vía para reducir el coste de la electricidad. | **Con placas solares se ahorra entre un 30% y más de un 60% del término de energía, según cada instalación.** |
| P3 · Cómo funciona el ahorro con autoconsumo solar | El ahorro se produce principalmente por el autoconsumo: la energía generada por las placas se consume directamente en la vivienda, evitando comprarla a la red eléctrica. | **El ahorro viene sobre todo del autoconsumo: la energía de las placas se usa en casa y no se compra a la red.** |
| P15 · ¿Qué pasa si produzco más energía de la que consumo? | Los excedentes vertidos a la red pueden acogerse a compensación simplificada, que descuenta su valor del término de energía de la factura, con el límite del coste de la energía consumida. | **Con la compensación simplificada, los excedentes descuentan su valor del término de energía, hasta el coste de la energía consumida.** |

**Párrafos de más de 80 palabras**

- P8 (81 palabras): Quitar la frase de relleno «Para ilustrar cuánto se ahorra en la factura de la luz con placas solares, se presenta un caso hipotético basado en datos medios.» (queda en 58 palabras; ningún corte deja dos párrafos de 40).
- P12 (81 palabras): Dividir tras «…ayuntamientos que la ofrecen .»; el segundo párrafo empieza por «Estos incentivos fiscales y las subvenciones autonómicas…» (43 y 38 palabras).

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Contexto normativo y ayudas que influyen en el ahorro», antes de P12: H3 **Cuánto reducen el coste los incentivos**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P16 (38 palabras): Dejar: es un cierre útil con el enlace a la amortización de baterías (unido al 15 pasaría de 80 palabras).

**Datos por verificar antes de aplicar**

- Ahorro del 30% a más del 60% del término de energía (párrafo 18; las cifras del artículo se atribuyen a AIE, UNEF y CNMC sin enlace concreto).


## <a id="a28"></a>28. ¿Cuánto tie tardan en amortizarse las placas solares en una vivienda?

[Ver artículo](https://unautonomo.com/articulos/cuanto-tie-tardan-en-amortizarse-las-placas-solares-en-una-vivienda) · 29 bloques

> El título actual tiene una errata («tie»); el slug también la lleva, pero no hace falta cambiarlo. Con la nueva apertura, las frases «Antes de adoptar esta tecnología surge una pregunta recurrente…» y «La respuesta depende de múltiples variables…» del párrafo 1 repiten la idea y pueden acortarse.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿Cuánto tie tardan en amortizarse las placas solares en una vivienda?<br>*69 car. · 752 px* | **¿Cuánto tardan en amortizarse las placas solares?**<br>*49 car. · 580 px* |
| Resumen | La amortización de las placas solares depende del coste inicial, la producción energética, el autoconsumo y las ayudas. Los plazos habituales oscilan entre 5 y 12 años, según los expertos.<br>*188 car.* | **Las placas solares de una vivienda se amortizan en 5 a 12 años según el coste, el autoconsumo y las ayudas; lo habitual son entre 6 y 8 años.**<br>*141 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La instalación de placas solares fotovoltaicas reduce el consumo de electricidad de la red y disminuye la factura energética en viviendas y empresas. | **Las placas solares de una vivienda suelen amortizarse en un plazo de entre 5 y 12 años, según el coste, la producción y las ayudas.** |

**Datos por verificar antes de aplicar**

- Plazo de 5 a 12 años (párrafo 5, «diversos estudios y organismos», sin fuente concreta).
- Media de 6 a 8 años «según datos de UNEF» (párrafo 12; UNEF solo aparece enlazada como página general).


## <a id="a29"></a>29. Deducción en el IRPF por placas solares: requisitos y cómo aplicarla

[Ver artículo](https://unautonomo.com/articulos/deduccion-en-el-irpf-por-placas-solares-requisitos-y-como-aplicarla) · 32 bloques

> **No aplicar todavía.** La auditoría (content-review.md §3.1) encontró errores fiscales en este artículo: plazos caducados, el 40 % exige certificados energéticos y los límites están mal. Primero hay que corregir el contenido con alguien con criterio fiscal; el resumen propuesto se rehará después. Contradicción interna: la lista de requisitos dice que no se aplica a segundas residencias y la pregunta frecuente del párrafo 13 dice que sí. Con la nueva apertura, la frase «Además del ahorro en la factura de la luz, existe una deducción…» del párrafo 1 sobra. Hay más relleno con preguntas retóricas («¿Te parece poco?», «¿Sabías que…?») y el cierre «El sol es gratis, y ahora también puede serlo una parte de tu factura fiscal» promete más de lo que dice el artículo.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Deducción en el IRPF por placas solares: requisitos y cómo aplicarla<br>*68 car. · 738 px* | **Deducción en el IRPF por placas solares: requisitos**<br>*51 car. · 588 px* |
| Resumen | Descubre cómo funciona la deducción en el IRPF por instalar placas solares, qué requisitos debes cumplir y cómo aplicarla correctamente en tu declaración de la renta.<br>*166 car.* | **La deducción en el IRPF por placas solares puede llegar al 40% de la inversión, con límites. Te explicamos los requisitos y cómo aplicarla en la renta.**<br>*151 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Tienes placas solares en casa o estás pensando en instalarlas? | **La deducción en el IRPF por placas solares permite desgravar hasta el 40% de la inversión si cumples ciertos requisitos de vivienda y documentación.** |
| P6 · Porcentajes y límites: ¿cuánto puedo desgravar? | La deducción en el IRPF por placas solares no es única, sino que se articula en tres tramos según el tipo de actuación y el año en que se realice. | **Puedes desgravar hasta el 40%: la deducción tiene tres tramos según el tipo de actuación y el año en que se realice.** |

**Párrafos de más de 80 palabras**

- P10 (90 palabras): Quitar las frases de relleno «¡Un ahorro nada despreciable!» y «¿Ves cómo merece la pena?» y dividir antes de «Si tu cuota íntegra del IRPF es de 6.000 euros…» (quedan 42 y 39 palabras).

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Qué es la deducción en el IRPF por placas solares y por qué existe?», antes de P3: H3 **Diferencia con las subvenciones**
- En «Más allá de la deducción: otros aspectos a considerar», antes de P18: H3 **Conclusión y fuentes oficiales**

**Instrucciones de la IA dentro del texto**

- «En este artículo te contamos, con un tono cercano, todo lo que necesitas saber: desde los requisitos hasta cómo aplicarla en tu declaración.» → **«En este artículo te contamos todo lo que necesitas saber: desde los requisitos hasta cómo aplicarla en tu declaración.»**

**Datos por verificar antes de aplicar**

- Deducción de hasta el 40% con una base máxima de 7.500 € anuales (tabla y párrafo 7, sin fuente concreta enlazada; comprobar también que la deducción sigue vigente en 2026).


## <a id="a30"></a>30. En cuántos años se amortiza una batería solar: guía realista para tu hogar

[Ver artículo](https://unautonomo.com/articulos/en-cuantos-anos-se-amortiza-una-bateria-solar-guia-realista-para-tu-hogar) · 33 bloques

> Contradice al artículo «¿Merece la pena tener baterías solares en casa?» (7–12 años frente a 12–20). Conviene unificar el criterio antes de destacar la cifra en el resumen. Con la nueva apertura, «La respuesta no es única…» puede seguir en el párrafo 1 como matiz. El párrafo 13 enlaza al propio artículo («Consulta también en cuántos años se amortiza una batería solar…»); conviene quitar esa frase.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | En cuántos años se amortiza una batería solar: guía realista para tu hogar<br>*74 car. · 784 px* | **¿En cuántos años se amortiza una batería solar?**<br>*47 car. · 563 px* |
| Resumen | Descubre en cuántos años se amortiza una batería solar según tu consumo, el precio de la luz y las subvenciones. Te damos cifras, ejemplos y claves para calcularlo.<br>*164 car.* | **Una batería solar se amortiza en 7 a 12 años si consumes bastante de noche, y en 5 a 8 con subvenciones. Te damos ejemplos y cómo calcularlo.**<br>*141 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Te has preguntado alguna vez en cuántos años se amortiza una batería solar? | **Una batería solar suele amortizarse en 7 a 12 años, o en 5 a 8 con subvenciones, si consumes bastante de noche.** |
| P4 · Cómo se calcula el periodo de retorno de un acumulador solar | Para saber en cuántos años se amortiza una batería solar se comparan dos cifras: el coste inicial de la batería (incluida la instalación) y el ahorro anual que te proporciona. | **Para calcularlo se comparan dos cifras: el coste de la batería instalada y el ahorro anual que te proporciona.** |

**Párrafos de más de 80 palabras**

- P1 (90 palabras): Quitar la frase de relleno «Es una de las preguntas más frecuentes cuando alguien se plantea dar el paso hacia el autoconsumo con almacenamiento.» (con la apertura propuesta queda en 80 palabras).
- P10 (82 palabras): Dividir tras «…en algunos casos.»; el segundo párrafo empieza por «Si restas esa ayuda al coste inicial…» (40 y 42 palabras).

**Párrafos de menos de 40 palabras** (prioridad baja)

- P6 (20 palabras): Dejar: es la transición que introduce la lista de factores.

**Datos por verificar antes de aplicar**

- Amortización de 7 a 12 años y de 5 a 8 con subvenciones (párrafo 14; el párrafo 18 dice que son estimaciones propias, sin fuente concreta enlazada).


## <a id="a31"></a>31. ¿Es posible instalar placas solares en pisos y áticos?

[Ver artículo](https://unautonomo.com/articulos/es-posible-instalar-placas-solares-en-pisos-y-aticos) · 31 bloques

> Con la nueva apertura, la frase siguiente («Sin embargo, la realidad urbana es muy distinta…») puede empezar por «Aun así, la realidad urbana es distinta…». Conviene comprobar con fuente la mayoría necesaria en junta (párrafo 8) y la legalidad de los kits de balcón en España (párrafo 7).

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Resumen | Analizamos la viabilidad técnica, legal y económica de instalar paneles solares en pisos y áticos, con soluciones como la energía solar comunitaria o los balcones fotovoltaicos.<br>*177 car.* | **Sí, puedes tener placas solares en un piso o ático: con autoconsumo colectivo, en una terraza privativa o, si la normativa lo permite, con un kit de balcón.**<br>*156 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La imagen de una vivienda unifamiliar con el tejado cubierto de paneles fotovoltaicos se ha convertido en un símbolo de la transición energética. | **Sí, es posible instalar placas solares en pisos y áticos mediante autoconsumo colectivo, una terraza privativa o un kit de balcón.** |
| P16 · ¿Cómo se reparte la energía en el autoconsumo colectivo? | El reparto se establece en el acuerdo de la comunidad y puede ser fijo (por coeficientes de participación) o dinámico (ajustado al consumo real de cada vecino). | **La energía se reparte según el acuerdo de la comunidad, con coeficientes fijos o de forma dinámica según el consumo real de cada vecino.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Qué requisitos técnicos tener en cuenta antes de instalar placas solares?», antes de P6: H3 **Áticos con terraza y balcones**
- En «Marco legal del autoconsumo colectivo», antes de P10: H3 **Instalación individual en áticos**
- En «¿Qué alternativas existen para pisos sin cubierta?», antes de P13: H3 **Elección del inversor**


## <a id="a32"></a>32. Huawei vs Fronius vs Growatt vs Solax ¿Cual es mejor para autoconsumo?

[Ver artículo](https://unautonomo.com/articulos/huawei-vs-fronius-vs-growatt-vs-solax-cual-es-mejor-para-autoconsumo) · 50 bloques

> El título nuevo corrige «¿Cual» sin tilde. Con la nueva apertura, la frase «Este dispositivo convierte la corriente continua…» del párrafo 1 debe empezar por «El inversor convierte…». En el párrafo 10, la segunda frase empieza por «Mientras que Fronius…» y queda incompleta; mejor «Fronius, por su parte, dispone de Solar.web…». Los párrafos 20 y 29 se contradicen sobre si Fronius admite bien baterías de terceros.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Huawei vs Fronius vs Growatt vs Solax ¿Cual es mejor para autoconsumo?<br>*70 car. · 798 px* | **Huawei vs Fronius vs Growatt vs Solax: ¿cuál elegir?**<br>*52 car. · 600 px* |
| Resumen | Te proporcionamos un análisis comparativo de los inversores Huawei, Fronius, Growatt y Solax para autoconsumo fotovoltaico, con criterios de rendimiento, precio y facilidad de uso.<br>*180 car.* | **Growatt es la opción más económica, Huawei la más eficiente y Fronius la de garantía más amplia. Comparamos estos cuatro inversores para autoconsumo.**<br>*149 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La elección del inversor es una de las decisiones más determinantes en una instalación fotovoltaica de autoconsumo. | **Growatt y Solax encajan con presupuestos ajustados, Huawei si quieres baterías y monitorización avanzada, y Fronius si priorizas fiabilidad y soporte.** |
| P3 · Criterios de comparación entre inversores para autoconsumo | Todos los modelos analizados pertenecen a la categoría de inversores de red o híbridos residenciales, con potencias que oscilan entre 3 y 10 kW, el rango habitual en viviendas unifamiliares. | **Comparamos eficiencia, flexibilidad, monitorización, precio y garantía en inversores de red o híbridos residenciales de 3 a 10 kW.** |
| P10 · Monitorización y facilidad de uso | En este punto, Huawei ofrece la aplicación FusionSolar, muy valorada por su interfaz clara y sus informes detallados, aunque requiere registro en la nube del fabricante. | **Cada marca tiene su propia plataforma: Huawei usa FusionSolar, muy valorada por su interfaz clara, aunque exige registro en la nube.** |
| P13 · Precio y relación calidad-precio | En este aspecto, Growatt se posiciona como la opción más económica, con inversores de 5 kW por debajo de los 800 € en el mercado español. | **Growatt es la opción más económica, con inversores de 5 kW por debajo de 800 € en el mercado español.** |
| P16 · Garantía y soporte técnico | Fronius ofrece hasta 10 años de garantía en sus inversores (ampliable a 20 en algunos modelos), con una red de servicio técnico muy consolidada en Europa. | **Fronius ofrece hasta 10 años de garantía, ampliable a 20 en algunos modelos, y una red de servicio técnico muy consolidada en Europa.** |
| P26 · ¿Qué inversor es más eficiente para autoconsumo? | El inversor de Huawei lidera ligeramente con un 98,6 % de eficiencia máxima, seguido de Growatt (98,3 %), Fronius (98,2 %) y Solax (98,0 %), según las especificaciones de los fabricantes. | **Huawei lidera con un 98,6 % de eficiencia máxima, seguido de Growatt (98,3 %), Fronius (98,2 %) y Solax (98,0 %), según los fabricantes.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Eficiencia y rendimiento energético», antes de P6: H3 **Seguidores MPPT y sombras**
- En «Flexibilidad y compatibilidad con baterías», antes de P9: H3 **Conexión de los paneles**
- En «Monitorización y facilidad de uso», antes de P12: H3 **Montaje y documentación técnica**
- En «Precio y relación calidad-precio», antes de P15: H3 **El inversor dentro del presupuesto total**
- En «Recomendación según el perfil del usuario», antes de P25: H3 **Inversor híbrido o de red**

**Datos por verificar antes de aplicar**

- Eficiencias máximas de 98,6 %, 98,3 %, 98,2 % y 98,0 % (especificaciones de fabricantes, sin enlace a las fichas).
- Growatt de 5 kW por debajo de 800 € (sin fuente concreta; precio que cambia a menudo).
- Garantía de Fronius de 10 años ampliable a 20 (sin enlace a las condiciones del fabricante).
- «Fronius, la de garantía más amplia» en el resumen se apoya en esa ampliación a 20 años.


## <a id="a33"></a>33. Los mejores precios de kit solares

[Ver artículo](https://unautonomo.com/articulos/los-mejores-precios-de-kit-solares) · 38 bloques

> **No aplicar todavía.** Es la página fuera de mercado (content-review.md §3.2: dólares, Zelle, crédito fiscal de EE. UU.). Antes hay que decidir si se reescribe para España o se retira con una redirección. El artículo trata de una oferta en dólares con pago por Zelle y el crédito fiscal de EE. UU., poco útil para un lector en España; conviene una revisión editorial de fondo. El título «Los mejores precios de kit solares» cumple los límites, pero tiene un error de concordancia («de kits solares»). El H2 «¿El kit solar de 3 kW por 2300 USD, conviene?» quedaría mejor como «¿Conviene el kit solar de 3 kW por 2300 USD?». La SEIA es la Solar Energy Industries Association, no «Asociación Solar de la Industria Fotovoltaica».

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Resumen | El mercado de kits solares ofrece alternativas para autoconsumo. Se analiza una propuesta de 3 kW con batería de 5 kWh por 2300 USD, sus componentes y su viabilidad económica.<br>*175 car.* | **Un kit solar de 3 kW con batería de 5 kWh e instalación por 2300 USD está en un rango competitivo. Analizamos sus componentes y qué revisar antes.**<br>*146 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Los kits solares se han consolidado como una opción accesible para hogares y pequeños negocios. | **Un kit solar de 3 kW con batería de 5 kWh e instalación incluida por 2300 USD está entre los precios competitivos del mercado.** |
| P7 · ¿El kit solar de 3 kW por 2300 USD, conviene? | Este kit incluye una batería de 5 kWh (25,6 V / 200 Ah), cuatro paneles de 590 W, un inversor de 3 kW con salida de 110-220 V, y los servicios de instalación y transporte. | **Puede convenir a viviendas con consumo moderado: incluye batería de 5 kWh, cuatro paneles de 590 W, inversor e instalación.** |
| P15 · Relevancia de la oferta en el contexto actual | El precio de 2300 USD por un kit de 3 kW con batería de 5 kWh resulta atractivo en un mercado donde los costos de los sistemas de autoconsumo han disminuido pero aún representan una inversión significativa para muchos hogares. | **Por 2300 USD, un kit de 3 kW con batería de 5 kWh resulta atractivo, aunque el autoconsumo sigue siendo una inversión importante.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Qué es un kit solar y cómo funciona?», antes de P5: H3 **Por qué se han popularizado**
- En «¿Merece la pena invertir en un kit solar con batería de litio?», antes de P22: H3 **Conclusión sobre la oferta**
- En «¿Merece la pena invertir en un kit solar con batería de litio?», antes de P23: H3 **Fuentes para contrastar precios**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P1 (33 palabras): Dejar: con la apertura propuesta pasa a unas 42 palabras (unirlo al párrafo 2 lo dejaría en más de 100).
- P24 (34 palabras): Dejar: es el cierre con las fuentes, bajo el subtítulo «Fuentes para contrastar precios» junto al párrafo 23.

**Datos por verificar antes de aplicar**

- «Rango competitivo» de los 2300 USD (tabla comparativa genérica con «datos de mercado de 2025», sin fuente concreta).
- Producción de 9 a 15 kWh al día para 3 kW (párrafo 18, sin fuente; no se usa en la propuesta, pero conviene revisarla).


## <a id="a34"></a>34. Mantenimiento y limpieza de placas solares: frecuencia y coste

[Ver artículo](https://unautonomo.com/articulos/mantenimiento-y-limpieza-de-placas-solares-frecuencia-y-coste) · 31 bloques

> El título nuevo deja fuera «limpieza» para caber en Google; el resumen y la apertura la recogen. El párrafo 3 cita «la asociación solar internacional» sin nombrarla ni enlazarla. El párrafo 16 («Esperamos que esta guía te haya ayudado…») es relleno de cierre y puede quitarse.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Mantenimiento y limpieza de placas solares: frecuencia y coste<br>*62 car. · 688 px* | **Mantenimiento de placas solares: frecuencia y coste**<br>*51 car. · 593 px* |
| Resumen | Descubre cada cuánto tiempo conviene limpiar y revisar tus placas solares, cuánto cuesta y por qué este cuidado es clave para mantener su rendimiento y durabilidad.<br>*164 car.* | **Limpia tus placas solares cada 6 o 12 meses y revísalas una vez al año. Una limpieza profesional cuesta entre 100 y 200 € en una vivienda unifamiliar.**<br>*150 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Las placas solares requieren limpieza y revisión periódicas para mantener su rendimiento y alargar su vida útil. | **Conviene limpiar las placas solares cada 6 o 12 meses y revisarlas una vez al año; una limpieza profesional cuesta entre 100 y 200 euros.** |
| P4 · Frecuencia de limpieza: ¿cada cuánto tiempo hay que limpiar las placas? | La frecuencia ideal de limpieza depende de la ubicación geográfica, el clima, la inclinación de los paneles y el entorno, y como norma general se recomienda una limpieza cada 6 o 12 meses. | **Como norma general, se recomienda limpiar las placas cada 6 o 12 meses, según la ubicación, el clima, la inclinación y el entorno.** |
| P13 · ¿Cada cuánto tiempo es obligatorio revisar la instalación? | No existe una obligación legal específica de revisión para viviendas, pero se recomienda una revisión anual por un técnico cualificado para garantizar la seguridad y el rendimiento. | **No hay una obligación legal específica de revisión para viviendas, aunque se recomienda una revisión anual por un técnico cualificado.** |

**Párrafos de más de 80 palabras**

- P6 (90 palabras): Dividir tras «…suele costar entre 100 y 200 euros.»; el segundo párrafo empieza por «Si se incluye una revisión completa…» (40 y 50 palabras).

**Datos por verificar antes de aplicar**

- Limpieza cada 6 o 12 meses (párrafo 4, sin fuente concreta).
- Limpieza profesional de 100 a 200 € en una vivienda unifamiliar (párrafo 6 y tabla, sin fuente concreta).
- «No hay una obligación legal específica de revisión para viviendas» (párrafo 13, sin fuente).


## <a id="a35"></a>35. Mejores baterías solares para casa: comparativa de opciones y criterios para acertar

[Ver artículo](https://unautonomo.com/articulos/mejores-baterias-solares-para-casa-comparativa-de-opciones-y-criterios-para-acertar) · 45 bloques

> Los H3 antes de los párrafos 12 y 14 evitan que las divisiones de los párrafos 11, 13 y 14 creen tramos de tres párrafos seguidos. El párrafo 18 enlaza al propio artículo («mejores baterías solares para casa»).

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Mejores baterías solares para casa: comparativa de opciones y criterios para acertar<br>*84 car. · 878 px* | **Mejores baterías solares para casa: comparativa**<br>*47 car. · 560 px* |
| Resumen | Analizamos las mejores baterías solares para casa comparando litio, plomo-ácido y salinas. Descubre cuál encaja mejor según tu consumo, presupuesto y espacio disponible.<br>*169 car.* | **Para la mayoría de hogares, el litio (LFP) es la batería solar más equilibrada. Comparamos litio, plomo-ácido y salinas por eficiencia, vida útil y precio.**<br>*155 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Elegir entre las mejores baterías solares para casa afecta a tu factura, al espacio que ocuparán y a tu tranquilidad energética. | **Para la mayoría de hogares, la mejor batería solar es la de litio (LFP); el plomo-ácido y las salinas encajan en casos concretos.** |

**Párrafos de más de 80 palabras**

- P9 (89 palabras): Dividir antes de «A cambio, su eficiencia es menor…» (quedan 41 y 48 palabras)
- P11 (101 palabras): Dividir antes de «Las salinas ofrecen un rendimiento intermedio,…» (quedan 47 y 54 palabras)
- P13 (95 palabras): Dividir antes de «Las salinas tienen un precio intermedio-alto,…» (quedan 43 y 52 palabras)
- P14 (87 palabras): Dividir antes de «El litio, con más ciclos y…» (quedan 43 y 44 palabras)

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Rendimiento y vida útil: ¿cuánto durarán y cómo rinden?», antes de P12: H3 **Vida útil en ciclos**
- En «Precio y coste por kWh almacenado: la inversión a largo plazo», antes de P14: H3 **Cómo calcular el coste por kWh almacenado**
- En «Recomendación según tu perfil: ¿qué batería te conviene?», antes de P18: H3 **Litio para hogares con consumo nocturno**


## <a id="a36"></a>36. Mejores comercializadoras para vender excedentes solares

[Ver artículo](https://unautonomo.com/articulos/mejores-comercializadoras-para-vender-excedentes-solares) · 39 bloques

> Los precios de las tarifas cambian a menudo; conviene revisar la tabla con las webs de cada comercializadora antes de aplicar el resumen.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Mejores comercializadoras para vender excedentes solares<br>*56 car. · 656 px* | **Mejores comercializadoras para vender excedentes**<br>*48 car. · 586 px* |
| Resumen | Comparamos las principales comercializadoras para vender excedentes solares según precio, facilidad, servicios y compensación. Descubre cuál encaja mejor con tu perfil y optimiza tu factura.<br>*190 car.* | **Las comercializadoras pagan unos 0,10-0,12 €/kWh por tus excedentes y se diferencian por la batería virtual. Comparamos cinco opciones según tu perfil.**<br>*151 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Si tienes placas solares en casa, seguro que más de una vez te has preguntado qué pasa con la energía que generas y no consumes. | **Iberdrola y Holaluz pagan algo más por tus excedentes y Holaluz los acumula sin caducidad, aunque la mejor opción depende de tu consumo.** |

**Párrafos de más de 80 palabras**

- P5 (88 palabras): Dividir antes de «En cambio, otras comercializadoras limitan la…» (quedan 42 y 46 palabras)

**Datos por verificar antes de aplicar**

- Precio de compensación de 0,10-0,12 €/kWh (tabla «a fecha de redacción», sin fuente concreta enlazada).
- Que Iberdrola y Holaluz ofrezcan el mejor precio de compensación y que la batería virtual de Holaluz no caduque (sin fuente enlazada).


## <a id="a37"></a>37. Mejores empresas de autoconsumo colectivo en España: comparativa y cómo elegir

[Ver artículo](https://unautonomo.com/articulos/mejores-empresas-de-autoconsumo-colectivo-en-espana-para-elegir) · 39 bloques

> Con la nueva apertura sobra la pregunta que sigue («¿Qué empresas lideran este segmento en España?»).

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Mejores empresas de autoconsumo colectivo en España: comparativa y cómo elegir<br>*78 car. · 875 px* | **Mejores empresas de autoconsumo colectivo**<br>*41 car. · 530 px* |
| Resumen | Comparamos las principales empresas de autoconsumo colectivo en España según criterios como experiencia, tecnología, precio y facilidad de uso. Descubre cuál encaja mejor con tu perfil.<br>*185 car.* | **Ecooo destaca en soporte legal y SotySolar y Otovo en gestión digital. Comparamos cinco empresas de autoconsumo colectivo en España y cómo elegir.**<br>*146 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | El autoconsumo colectivo permite a comunidades de vecinos, polígonos industriales o grupos de empresas compartir una instalación solar. | **Entre las empresas de autoconsumo colectivo en España, Ecooo destaca en soporte legal, y SotySolar y Otovo, en gestión digital.** |
| P18 · ¿Qué diferencia a una empresa especializada en autoconsumo colectivo de una instaladora convencional? | Una empresa especializada conoce los trámites específicos del autoconsumo colectivo, como el reparto de energía entre varios titulares, la firma de acuerdos y la comunicación con la distribuidora. | **Una empresa especializada domina los trámites propios del autoconsumo colectivo: reparto entre titulares, acuerdos y comunicación con la distribuidora.** |

**Datos por verificar antes de aplicar**

- Que Ecooo destaque en soporte legal y SotySolar y Otovo en gestión digital (valoraciones orientativas de la tabla, sin fuente enlazada).


## <a id="a38"></a>38. ¿Merece la pena instalar baterías solares en casa hoy en día?

[Ver artículo](https://unautonomo.com/articulos/merece-la-pena-instalar-baterias-solares-en-casa) · 36 bloques

> Contradice al artículo «¿En cuántos años se amortiza una batería solar?» (12–20 años frente a 7–12). Conviene unificar el criterio antes de destacar la cifra en el resumen. La apertura actual ya responde al título.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿Merece la pena instalar baterías solares en casa hoy en día?<br>*61 car. · 679 px* | **¿Merece la pena tener baterías solares en casa?**<br>*47 car. · 562 px* |
| Resumen | Analizamos la rentabilidad de las baterías solares domésticas, con datos de costes, ahorro y vida útil para decidir si compensan frente al autoconsumo sin almacenamiento.<br>*170 car.* | **Una batería solar solo compensa en algunos perfiles: una de 5 kWh tarda de 12 a 20 años en amortizarse, cerca de su vida útil. Costes, ahorro y casos útiles.**<br>*157 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| P3 · Qué es una batería solar doméstica y cómo funciona | Una batería solar doméstica acumula la energía producida por los paneles fotovoltaicos durante las horas de sol para utilizarla después, cuando la generación es nula o insuficiente. | **Una batería solar doméstica guarda la energía de los paneles durante las horas de sol para usarla cuando la producción no basta.** |
| P8 · Datos clave: costes, ahorro y periodo de amortización | Los precios de las baterías de litio para uso residencial han experimentado una corrección a la baja en los últimos años, impulsada por el aumento de la producción y la competencia entre fabricantes. | **Los precios de las baterías de litio residenciales han bajado en los últimos años por el aumento de la producción y la competencia.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Qué es una batería solar doméstica y cómo funciona», antes de P5: H3 **El ciclo de carga y descarga**
- En «Datos clave: costes, ahorro y periodo de amortización», antes de P10: H3 **Ahorro anual y amortización**
- En «Contexto regulatorio y evolución del mercado», antes de P15: H3 **Proyectos piloto en España**
- En «Aplicaciones prácticas y ejemplos concretos», antes de P18: H3 **Componentes que influyen en el rendimiento**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P15 (37 palabras): Dejar: cierra la sección con la situación en España (unirlo al párrafo 14 lo dejaría en 94 palabras)

**Datos por verificar antes de aplicar**

- Amortización de 12 a 20 años para una batería de 5 kWh (cálculo orientativo del artículo; el párrafo 8 cita «asociaciones del sector» sin enlace).


## <a id="a39"></a>39. ¿Necesito licencia de obra para instalar placas solares?

[Ver artículo](https://unautonomo.com/articulos/necesito-licencia-de-obra-para-instalar-placas-solares) · 34 bloques

> El aviso de primera frase del párrafo 1 es la misma propuesta que la apertura. Con ella sobra la pregunta de la segunda frase del párrafo 1. El párrafo 19 presenta el Real Decreto 900/2015 como la norma que regula el autoconsumo: lo sustituyó el Real Decreto 244/2019 y conviene corregirlo.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿Necesito licencia de obra para instalar placas solares?<br>*56 car. · 623 px* | **¿Necesito licencia de obra para placas solares?**<br>*47 car. · 553 px* |
| Resumen | La instalación de placas solares puede requerir licencia de obra según la comunidad autónoma y el tipo de inmueble. Conocer la normativa evita sanciones y retrasos.<br>*164 car.* | **En una vivienda unifamiliar suele bastar con una declaración responsable; hace falta licencia si tocas la estructura o el edificio está protegido.**<br>*146 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La instalación de placas solares para autoconsumo se ha extendido en España en los últimos años, impulsada por la reducción de costes y las ayudas públicas. | **En la mayoría de viviendas unifamiliares no: suele bastar con una declaración responsable, salvo si la obra toca la estructura o el edificio está protegido.** |
| P1 · (inicio) | La instalación de placas solares para autoconsumo se ha extendido en España en los últimos años, impulsada por la reducción de costes y las ayudas públicas. | **En la mayoría de viviendas unifamiliares no: suele bastar con una declaración responsable, salvo si la obra toca la estructura o el edificio está protegido.** |
| P4 · ¿Cuándo se exige licencia de obra para placas solares? | Con carácter general, las instalaciones solares de pequeña potencia en viviendas unifamiliares suelen estar sujetas a declaración responsable o comunicación previa, no a licencia de obra. | **En viviendas unifamiliares, las instalaciones pequeñas no suelen exigir licencia de obra, sino declaración responsable o comunicación previa.** |

**Párrafos de más de 80 palabras**

- P3 (83 palabras): Quitar la frase de relleno «La normativa que regula las instalaciones solares se distribuye en varios niveles.» (queda en 71 palabras); la sección empezaría por «El Estado establece las bases…», que ya responde al encabezado. Dividirlo dejaría un párrafo de 34 palabras

**Párrafos de menos de 40 palabras** (prioridad baja)

- P5 (27 palabras): Dejar: introduce la lista de supuestos (unirlo al párrafo 4 lo dejaría en 91 palabras)
- P10 (38 palabras): Dejar: cierra la sección con el enlace a ayudas (unirlo al párrafo 9 lo dejaría en 106 palabras)

**Datos por verificar antes de aplicar**

- Que en la mayoría de viviendas unifamiliares baste con declaración responsable (el artículo no enlaza normativa concreta; depende de la comunidad y del municipio).


## <a id="a40"></a>40. Normativa de autoconsumo en España: Real Decreto 244/2019 explicado fácil

[Ver artículo](https://unautonomo.com/articulos/normativa-de-autoconsumo-en-espana-real-decreto-244-2019-explicado-facil) · 34 bloques

> Resumen y apertura ya cumplen. Al reescribir el párrafo 20 hay que conservar sus tres enlaces.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Normativa de autoconsumo en España: Real Decreto 244/2019 explicado fácil<br>*73 car. · 822 px* | **Normativa de autoconsumo: RD 244/2019 explicado**<br>*47 car. · 592 px* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| P20 · Enlaces de referencia y normativa relacionada | Para ampliar información sobre la normativa de autoconsumo, puedes consultar el texto consolidado del Real Decreto 244/2019 en el BOE , la página de autoconsumo del Ministerio para la Transición Ecológica y la Asociación de Empresas de Energías Renovables (APPA) . | **El texto consolidado del Real Decreto 244/2019 está en el BOE. Amplían la información la página de autoconsumo del Ministerio para la Transición Ecológica y la Asociación de Empresas de Energías Renovables (APPA).** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Requisitos técnicos y administrativos para acogerse al autoconsumo», antes de P9: H3 **Normas técnicas y propiedad horizontal**
- En «Autoconsumo colectivo y otras aplicaciones», antes de P15: H3 **Baterías de almacenamiento**


## <a id="a41"></a>41. Placas solares + aerotermia: cuánto ahorras combinándolas

[Ver artículo](https://unautonomo.com/articulos/placas-solares-aerotermia-cuanto-ahorras-combinandolas) · 33 bloques

> El resumen actual (hasta un 70 %) tampoco tiene fuente concreta. Al reescribir el párrafo 19 hay que conservar sus enlaces.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares + aerotermia: cuánto ahorras combinándolas<br>*57 car. · 661 px* | **Placas solares y aerotermia: cuánto ahorras**<br>*43 car. · 520 px* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La combinación de placas solares y aerotermia es una de las fórmulas más eficientes para reducir el consumo energético del hogar. | **Combinar placas solares y aerotermia puede recortar un 70 % o más el gasto en calefacción y agua caliente frente al gas, según cada caso.** |
| P7 · Datos clave: ¿cuánto ahorras realmente? | El ahorro depende de múltiples factores: el tamaño de la instalación solar, el consumo de la vivienda, la zona climática, el precio de la electricidad y la eficiencia de la bomba de calor. | **Lo que ahorras depende del tamaño de la instalación, el consumo, el clima, el precio de la luz y la bomba de calor.** |
| P19 · Fuentes y referencias | Este artículo se basa en datos del IDAE sobre eficiencia energética y bombas de calor, en las estadísticas de precios de la electricidad de Red Eléctrica de España y en la normativa de autoconsumo del Ministerio para la Transición Ecológica . | **Los datos proceden del IDAE, de Red Eléctrica de España y de la normativa de autoconsumo del Ministerio para la Transición Ecológica.** |

**Párrafos de menos de 40 palabras** (prioridad baja)

- P14 (29 palabras): Dejar: cierra la sección con el enlace a tarifas (unirlo al párrafo 13 lo dejaría en 93 palabras)

**Datos por verificar antes de aplicar**

- Ahorro del 70 % o más con aerotermia y placas frente al gas (párrafo 8; el IDAE se cita sin enlace concreto).


## <a id="a42"></a>42. Placas solares + coche eléctrico: cargar tu coche con el sol de casa

[Ver artículo](https://unautonomo.com/articulos/placas-solares-coche-electrico-cargar-tu-coche-con-el-sol-de-casa) · 32 bloques

> La apertura actual ya responde al título. El párrafo 8 no admite un corte con dos mitades de 40 palabras; el propuesto es el más equilibrado. El H3 antes del párrafo 9 evita tres párrafos seguidos tras la división.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares + coche eléctrico: cargar tu coche con el sol de casa<br>*68 car. · 729 px* | **Placas solares y coche eléctrico: carga con el sol**<br>*50 car. · 564 px* |
| Resumen | Descubre cómo combinar placas solares y coche eléctrico para cargar tu vehículo con energía solar en casa, ahorrando en la factura y reduciendo emisiones.<br>*154 car.* | **Si cargas el coche eléctrico con excedentes solares, el coste por kilómetro es casi nulo, salvo la amortización. Qué necesitas y cuánto puedes ahorrar.**<br>*151 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| P18 · Referencias y fuentes | Este artículo se basa en datos de la Unión Española Fotovoltaica (UNEF) sobre potencia instalada en autoconsumo y en guías técnicas del IDAE sobre movilidad eléctrica y autoconsumo. | **Los datos proceden de la Unión Española Fotovoltaica (UNEF), sobre potencia instalada en autoconsumo, y de guías técnicas del IDAE.** |

**Párrafos de más de 80 palabras**

- P4 (81 palabras): Quitar la frase de relleno «Es como un traductor que adapta el idioma de la energía para que el coche lo entienda.» (queda en 64 palabras)
- P8 (84 palabras): Dividir antes de «Si compras electricidad de la red…» (quedan 39 y 45 palabras)

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Cuánto puedes ahorrar cargando con placas solares», antes de P9: H3 **Batería y carga en horas de sol**


## <a id="a43"></a>43. Placas solares en Andalucía: precios, ayudas y producción

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-andalucia-precios-ayudas-y-produccion) · 34 bloques

> La apertura y la fuga están redactadas para encajar juntas en el párrafo 1. El H3 antes del párrafo 10 evita tres párrafos seguidos tras dividir el 9.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en Andalucía: precios, ayudas y producción<br>*57 car. · 650 px* | **Placas solares en Andalucía: ayudas y precios**<br>*45 car. · 541 px* |
| Resumen | Guía práctica para entender cuánto cuestan las placas solares en Andalucía, qué ayudas existen y cómo estimar la producción de tu instalación.<br>*142 car.* | **En Andalucía, cada kWp bien orientado genera entre 1.500 y 1.700 kWh al año. Precios orientativos, ayudas vigentes y cómo estimar tu producción.**<br>*144 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Instalar placas solares en Andalucía requiere conocer tres claves: precios, ayudas y producción estimada. | **En Andalucía, cada kWp bien orientado genera entre 1.500 y 1.700 kWh al año, y hay ayudas autonómicas y deducciones fiscales.** |
| P11 · Factores que influyen en la producción | No todas las instalaciones producen lo mismo: la orientación, la inclinación, la temperatura, la limpieza de los paneles y la calidad de los componentes marcan diferencias. | **La producción varía con la orientación, la inclinación, la temperatura, la limpieza de los paneles y la calidad de los componentes.** |
| P12 · Errores comunes y recomendaciones prácticas | Evita los errores más repetidos al instalar placas solares en Andalucía: un mal dimensionamiento, elegir instalador solo por precio o descuidar la legalización pueden costarte dinero o disgustos. | **Los errores más repetidos son dimensionar mal, elegir instalador solo por precio y descuidar la legalización.** |

**Párrafos de más de 80 palabras**

- P9 (86 palabras): Dividir antes de «Pero ¿cómo se traduce esto en…» (quedan 42 y 44 palabras)

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Producción de energía solar en Andalucía: ¿cuánta electricidad generarás?», antes de P10: H3 **Cómo estimar tu producción**

**Instrucciones de la IA dentro del texto**

- «Esta guía práctica las explica paso a paso, con un tono cercano y ejemplos concretos para que puedas tomar decisiones con seguridad.» → **«Esta guía práctica explica precios, ayudas y producción paso a paso, con ejemplos concretos para que puedas decidir con seguridad.»**

**Datos por verificar antes de aplicar**

- Producción de 1.500-1.700 kWh por kWp al año en Andalucía (párrafo 9, sin fuente enlazada).


## <a id="a44"></a>44. Placas solares en Baleares: ayudas, precios y rentabilidad

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-baleares-ayudas-precios-y-rentabilidad) · 37 bloques

> El artículo da plazos de amortización que no cuadran entre sí (párrafos 11 y 16); conviene unificarlos. El párrafo 14 habla de «nuestra experiencia acompañando a lectores», difícil de sostener.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en Baleares: ayudas, precios y rentabilidad<br>*58 car. · 646 px* | **Placas solares en Baleares: precio, ayudas y ahorro**<br>*51 car. · 591 px* |
| Resumen | Guía práctica para instalar placas solares en Baleares: descubre las ayudas disponibles, los precios orientativos y cómo calcular la rentabilidad de tu inversión.<br>*162 car.* | **En Baleares, una instalación solar suele amortizarse en 6 a 10 años y hay ayudas del IDAE y del Govern. Precios orientativos y cálculo de la rentabilidad.**<br>*154 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Aprovechar el sol de Baleares para reducir la factura de la luz es una decisión inteligente. | **En Baleares hay ayudas del IDAE y del Govern, y una instalación de autoconsumo suele amortizarse en 6 a 10 años.** |
| P8 · Precios de las placas solares en Baleares: ¿cuánto cuesta la instalación? | El coste de una instalación de autoconsumo depende de varios factores: la potencia, la calidad de los componentes, la complejidad del montaje y si se incluye batería. | **Una instalación de 3 kWp sin batería cuesta orientativamente entre 4.500 y 6.000 €, y el precio sube con la potencia y la batería.** |
| P16 · ¿Cuánto tiempo tarda en amortizarse una instalación de placas solares en Baleares? | Con los precios actuales y las ayudas disponibles, el periodo de amortización suele oscilar entre 6 y 10 años, dependiendo del tamaño de la instalación y de tu consumo. | **Suele amortizarse en 6 a 10 años, según el tamaño de la instalación y tu consumo.** |

**Párrafos de más de 80 palabras**

- P2 (81 palabras): Quitar la frase de relleno «Eso se traduce en una mayor producción de energía por cada panel instalado.» (queda en 68 palabras)
- P10 (87 palabras): Quitar la frase de relleno «La rentabilidad es uno de los aspectos que más preocupan.» (queda en 77 palabras); la frase que abriría la sección («Para calcularla…») tiene 27 palabras y puede acortarse a «Para calcularla, suma el ahorro en factura y los ingresos por excedentes, y compáralos con el coste inicial.»

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Rentabilidad de las placas solares en Baleares: ¿cuánto puedo ahorrar?», antes de P12: H3 **Comparación con otras regiones**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P4 (36 palabras): Dejar: introduce la lista de requisitos
- P6 (34 palabras): Dejar: introduce la lista de ayudas
- P13 (17 palabras): Dejar: introduce la lista de pasos
- P14 (24 palabras): Dejar: introduce la lista de errores

**Datos por verificar antes de aplicar**

- Amortización de 6 a 10 años (párrafo 16, sin fuente; el párrafo 11 da 7-10 años sin ayudas y 5-7 con ayudas).
- Precio de 4.500-6.000 € para 3 kWp sin batería (tabla orientativa, sin fuente enlazada).


## <a id="a45"></a>45. Placas solares en Canarias: ayudas, rentabilidad y autoconsumo

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-canarias-ayudas-rentabilidad-y-autoconsumo) · 33 bloques

> El párrafo 2 no admite un corte con dos mitades de 40 palabras; el propuesto separa la irradiación del precio de la luz. El H3 antes del párrafo 3 evita tres párrafos seguidos. El párrafo 11 dice «A lo largo de los años hemos visto…», difícil de sostener.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en Canarias: ayudas, rentabilidad y autoconsumo<br>*62 car. · 703 px* | **Placas solares en Canarias: ayudas y rentabilidad**<br>*49 car. · 572 px* |
| Resumen | Guía práctica para instalar placas solares en Canarias: subvenciones, retorno de la inversión y claves del autoconsumo con ejemplos concretos.<br>*142 car.* | **En Canarias, una vivienda unifamiliar suele recuperar la inversión solar en 5 a 8 años. Ayudas disponibles, rentabilidad y cómo funciona el autoconsumo.**<br>*152 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Te has planteado alguna vez cuánto podrías ahorrar si el sol de Canarias trabajara para ti? | **En Canarias, las ayudas pueden cubrir entre un 30 % y un 50 % de la instalación, que suele amortizarse en 5 a 8 años.** |
| P14 · ¿Cuánto tiempo tarda en amortizarse una instalación solar en las islas? | Con las ayudas actuales y los precios de la luz, la mayoría de las viviendas unifamiliares amortizan la inversión en un plazo de 5 a 8 años. | **La mayoría de viviendas unifamiliares la amortizan en 5 a 8 años, con las ayudas y los precios de la luz actuales.** |

**Párrafos de más de 80 palabras**

- P1 (81 palabras): Quitar la frase de relleno «En esta guía práctica te acompañamos paso a paso para que tomes una decisión informada y sin sorpresas.» (queda en 63 palabras)
- P2 (82 palabras): Dividir antes de «Además, el precio de la luz…» (quedan 52 y 30 palabras)

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Por qué Canarias es un territorio ideal para la energía solar», antes de P3: H3 **Calima, salinidad y dimensionamiento**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P11 (38 palabras): Dejar: introduce la lista de errores

**Datos por verificar antes de aplicar**

- Ayudas del 30 % al 50 % del coste (párrafo 4, sin fuente enlazada).
- Amortización de 5 a 8 años (párrafos 7 y 14, sin fuente enlazada).


## <a id="a46"></a>46. Placas solares en Castilla-La Mancha: ayudas y precios para que aciertes

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-castilla-la-mancha-ayudas-y-precios-para-que-aciertes) · 33 bloques

> Con la nueva apertura sobra «Es normal.», que respondía a la pregunta inicial. La frase que se propone quitar del párrafo 3 promete ahorro sin datos.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en Castilla-La Mancha: ayudas y precios para que aciertes<br>*72 car. · 784 px* | **Placas solares Castilla-La Mancha: ayudas y precios**<br>*51 car. · 596 px* |
| Resumen | Guía práctica sobre placas solares en Castilla-La Mancha: ayudas, precios, trámites y consejos para instalar fotovoltaica con buen pie.<br>*135 car.* | **En Castilla-La Mancha, 3 kWp cuestan entre 4.000 y 6.000 € antes de ayudas, que pueden rebajar el coste un 20-40 %. Ayudas, precios y trámites.**<br>*143 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Estás pensando en poner placas solares en tu casa de Castilla-La Mancha y no sabes por dónde empezar? | **En Castilla-La Mancha, una instalación de 3 kWp cuesta entre 4.000 y 6.000 € antes de las ayudas del IDAE, la Junta y los ayuntamientos.** |
| P6 · Precios de las placas solares en Castilla-La Mancha: ¿cuánto cuesta instalarlas? | El precio de una instalación de placas solares en Castilla-La Mancha depende de varios factores: la potencia contratada, el tipo de paneles, la complejidad de la cubierta, la inclusión de baterías y la mano de obra. | **El precio depende sobre todo de la potencia, los paneles, la cubierta, las baterías y la mano de obra.** |

**Párrafos de más de 80 palabras**

- P3 (89 palabras): Quitar la frase de relleno «Eso se traduce en un ahorro notable en la factura de la luz y en un periodo de amortización atractivo.» (queda en 69 palabras)
- P6 (89 palabras): Con la nueva primera frase queda en 72 palabras; no hace falta dividirlo

**Párrafos de menos de 40 palabras** (prioridad baja)

- P10 (37 palabras): Dejar: introduce la lista de errores

**Datos por verificar antes de aplicar**

- Precio de 4.000-6.000 € para 3 kWp antes de ayudas (párrafo 6, sin fuente enlazada).
- Reducción del 20-40 % con ayudas (párrafo 7, sin fuente enlazada).


## <a id="a47"></a>47. Placas solares en Cataluña: precios, ayudas y trámites

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-cataluna-precios-ayudas-y-tramites) · 31 bloques

> La fuga («de forma clara y cercana») no la marcó el sistema; se añade a mano.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en Cataluña: precios, ayudas y trámites<br>*54 car. · 615 px* | **Placas solares en Cataluña: precios y ayudas**<br>*44 car. · 533 px* |
| Resumen | Guía práctica para instalar placas solares en Cataluña: cuánto cuestan, qué ayudas existen y qué trámites debes cumplir para aprovechar el sol y ahorrar en tu factura.<br>*167 car.* | **En Cataluña, 3 kWp cuestan entre 4.500 y 7.000 € antes de ayudas, que suelen cubrir del 15 % al 40 %. Precios, subvenciones y trámites.**<br>*135 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Aprovechar el sol para reducir la factura de la luz es una opción cada vez más elegida en Cataluña. | **En Cataluña, una instalación de 3 kWp cuesta entre 4.500 y 7.000 € antes de ayudas, que suelen cubrir del 15 % al 40 %.** |
| P3 · Precios de placas solares en Cataluña: ¿cuánto cuesta dar el paso? | El coste de una instalación de placas solares en Cataluña depende de la potencia, el tipo de paneles, la complejidad de la cubierta, si incluyes baterías y los trámites asociados. | **El precio depende de la potencia, los paneles, la cubierta, las baterías y los trámites.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Precios de placas solares en Cataluña: ¿cuánto cuesta dar el paso?», antes de P5: H3 **Cómo comparar presupuestos**
- En «Ayudas y subvenciones para placas solares en Cataluña», antes de P8: H3 **Quién gestiona la solicitud**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P9 (35 palabras): Dejar: introduce la lista de trámites

**Instrucciones de la IA dentro del texto**

- «Esta guía responde de forma clara y cercana para que puedas tomar una decisión informada.» → **«Esta guía responde a esas dudas para que puedas tomar una decisión informada.»**

**Datos por verificar antes de aplicar**

- Precio de 4.500-7.000 € para 3 kWp antes de ayudas (párrafo 3, sin fuente enlazada).
- Ayudas del 15 % al 40 % del coste (párrafo 6; la web del ICAEN solo se enlaza de forma general).


## <a id="a48"></a>48. Placas solares en el País Vasco: ayudas y bonificaciones que puedes aprovechar

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-el-pais-vasco-ayudas-y-bonificaciones-que-puedes-aprovechar) · 36 bloques

> El párrafo 20 termina con una pregunta comercial («¿A qué esperas…?») que puede quitarse.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en el País Vasco: ayudas y bonificaciones que puedes aprovechar<br>*78 car. · 852 px* | **Ayudas para placas solares en el País Vasco**<br>*43 car. · 529 px* |
| Resumen | Descubre las ayudas y bonificaciones para instalar placas solares en el País Vasco. Guía práctica con requisitos, pasos y consejos para ahorrar en tu factura.<br>*158 car.* | **En el País Vasco, el EVE subvenciona el autoconsumo y muchos ayuntamientos bonifican el IBI y el ICIO. Requisitos, pasos y errores que evitar.**<br>*142 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Instalar placas solares en el País Vasco puede ser más asequible gracias a las ayudas públicas y bonificaciones municipales. | **En el País Vasco hay subvenciones del Ente Vasco de la Energía (EVE) y bonificaciones municipales en el IBI y el ICIO.** |
| P16 · ¿Qué documentación necesito para pedir la bonificación del IBI? | Normalmente deberás presentar el certificado de eficiencia energética, el proyecto técnico o memoria, la licencia de obra, el boletín eléctrico y el certificado de la instalación. | **Suelen pedir el certificado de eficiencia energética, la memoria técnica, la licencia de obra, el boletín eléctrico y el certificado de instalación.** |

**Datos por verificar antes de aplicar**

- Que el EVE tenga abierta una línea de ayudas al autoconsumo y que muchos ayuntamientos bonifiquen el IBI y el ICIO (solo se enlaza la web general del EVE).


## <a id="a49"></a>49. Placas solares en Galicia: ¿compensa con menos sol?

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-galicia-compensa-con-menos-sol) · 27 bloques

> El resumen actual cumple los límites, pero lleva «Descubre» en mitad del texto; conviene cambiarlo aunque el sistema no lo marque. En el párrafo 5, la frase «Como ves…» comenta una tabla que aparece después.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en Galicia: ¿compensa con menos sol?<br>*51 car. · 613 px* | **¿Compensan las placas solares en Galicia?**<br>*41 car. · 518 px* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Te imaginas llenar tu tejado de placas solares en Galicia y que no rindan por culpa de la lluvia? | **En Galicia, 3 kWp generan entre 3.000 y 3.500 kWh al año, y la inversión suele recuperarse en 6 a 9 años.** |

**Párrafos de más de 80 palabras**

- P1 (90 palabras): Quitar «Es una duda muy común.» (sobra con la nueva apertura) y dividir antes de «La respuesta corta es sí, pero con matices.» (quedan 47 y 41 palabras con la nueva apertura)
- P2 (86 palabras): Dividir antes de «Según datos del IDAE, la irradiación…» (quedan 45 y 41 palabras)
- P4 (88 palabras): Quitar la frase «Primero, calcula tu consumo anual revisando tus facturas de luz de los últimos 12 meses y sumando los kWh consumidos.», que repite el primer punto de la lista (queda en 68 palabras)
- P5 (86 palabras): Dividir antes de «Además, el precio de la luz…» (quedan 44 y 42 palabras)

**Datos por verificar antes de aplicar**

- Producción de 3.000-3.500 kWh al año para 3 kWp en Galicia (párrafo 4; PVGIS se cita sin un cálculo concreto).
- Amortización de 6 a 9 años (párrafo 9, sin fuente; la tabla da 8,5 años en A Coruña).


## <a id="a50"></a>50. Placas solares en la Comunidad Valenciana: precios y ayudas

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-la-comunidad-valenciana-precios-y-ayudas) · 28 bloques

> Las cifras de ayudas no cuadran entre el párrafo 4 y la lista; conviene unificarlas. El párrafo 10 enlaza al propio artículo («placas solares en la Comunidad Valenciana: precios y ayudas»).

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en la Comunidad Valenciana: precios y ayudas<br>*59 car. · 681 px* | **Placas solares en la Comunidad Valenciana: ayudas**<br>*49 car. · 595 px* |
| Resumen | Guía práctica para entender cuánto cuestan las placas solares en la Comunidad Valenciana y qué ayudas puedes solicitar. Te contamos paso a paso cómo aprovechar el sol y ahorrar en tu factura.<br>*191 car.* | **En la Comunidad Valenciana, 3 kWp cuestan entre 4.000 y 6.000 € antes de ayudas, que pueden rebajar la inversión un 30-50 %. Precios, ayudas y pasos.**<br>*149 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Instalar placas solares en la Comunidad Valenciana es viable y rentable gracias a sus más de 2.700 horas de sol al año. | **En la Comunidad Valenciana, una instalación de 3 kWp cuesta entre 4.000 y 6.000 € antes de ayudas, que pueden rebajarla un 30-50 %.** |
| P2 · ¿Cuánto cuestan las placas solares en la Comunidad Valenciana? | El precio de una instalación solar fotovoltaica depende de varios factores: la potencia contratada, el tipo de paneles, la complejidad de la cubierta y los componentes adicionales como baterías o inversores. | **El precio depende de la potencia, el tipo de paneles, la cubierta y extras como baterías o inversores.** |
| P12 · ¿Qué ayudas puedo solicitar si vivo en un piso? | Puedes optar a las mismas ayudas que en una vivienda unifamiliar si la instalación se realiza en la cubierta del edificio y cuentas con la autorización de la comunidad de propietarios. | **Sí, puedes optar a las mismas ayudas si la instalación va en la cubierta del edificio y la comunidad de propietarios la autoriza.** |

**Párrafos de más de 80 palabras**

- P1 (81 palabras): Quitar la frase de relleno «Con tantos modelos, precios y ayudas disponibles, es fácil sentirse abrumado.» (queda en 70 palabras)

**Datos por verificar antes de aplicar**

- Precio de 4.000-6.000 € para 3 kWp (párrafo 2, sin fuente enlazada).
- Ayudas del 30-50 % (párrafo 4, sin fuente; la lista de ayudas habla de hasta el 40 %).


## <a id="a51"></a>51. Placas solares en la Región de Murcia: producción y subvenciones

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-la-region-de-murcia-produccion-y-subvenciones) · 36 bloques

> El aviso de primera frase del párrafo 1 es la misma propuesta que la apertura. El H3 antes del párrafo 4 evita tres párrafos seguidos tras dividir el 3. El párrafo 21 lleva un signo de exclamación («¡Mucho ánimo…!»).

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en la Región de Murcia: producción y subvenciones<br>*64 car. · 722 px* | **Placas solares en Murcia: producción y ayudas**<br>*45 car. · 546 px* |
| Resumen | Guía práctica para entender la producción solar en Murcia y acceder a subvenciones. Te contamos requisitos, pasos y errores comunes para que aproveches al máximo tu instalación.<br>*177 car.* | **En la Región de Murcia, 3 kWp generan entre 4.500 y 5.500 kWh al año. Ayudas del IDAE, bonificaciones municipales y pasos para pedirlas.**<br>*136 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La Región de Murcia es una de las zonas de Europa con más horas de sol al año, lo que se traduce en una producción eléctrica excelente y en un interés creciente por parte de hogares y empresas. | **En la Región de Murcia, una instalación de 3 kWp genera entre 4.500 y 5.500 kWh al año, y hay subvenciones y bonificaciones.** |
| P1 · (inicio) | La Región de Murcia es una de las zonas de Europa con más horas de sol al año, lo que se traduce en una producción eléctrica excelente y en un interés creciente por parte de hogares y empresas. | **En la Región de Murcia, una instalación de 3 kWp genera entre 4.500 y 5.500 kWh al año, y hay subvenciones y bonificaciones.** |
| P5 · Producción solar en Murcia: qué esperar de tu instalación | La producción de placas solares en la Región de Murcia depende de varios factores: la potencia instalada, la orientación e inclinación de los paneles, las sombras y la calidad de los equipos. | **La producción depende de la potencia, la orientación e inclinación, las sombras y la calidad de los equipos.** |
| P17 · ¿Cuánta electricidad puede producir una placa solar en Murcia? | Una placa solar estándar de 400 Wp puede generar alrededor de 550-600 kWh al año en la Región de Murcia, dependiendo de la orientación y las condiciones de instalación. | **Una placa de 400 Wp genera unos 550-600 kWh al año en la Región de Murcia, según su orientación e instalación.** |

**Párrafos de más de 80 palabras**

- P3 (88 palabras): Dividir antes de «Además, las temperaturas suaves en invierno…» (quedan 43 y 45 palabras)
- P8 (87 palabras): Quitar el relleno de la primera frase y dejarla en «Actualmente existen varias líneas de subvención para instalar placas solares en Murcia.» (queda en 75 palabras). Un corte dejaría un párrafo de 24 o de 26 palabras

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «Por qué Murcia es un lugar privilegiado para la energía solar», antes de P4: H3 **Estimar tu producción con PVGIS**
- En «Subvenciones para placas solares en la Región de Murcia: qué hay disponible», antes de P10: H3 **Plazos y bases de las convocatorias**

**Datos por verificar antes de aplicar**

- Producción de 4.500-5.500 kWh al año para 3 kWp (párrafo 5; el párrafo 3 cita AEMET sin enlace concreto).
- Producción de 550-600 kWh al año por placa de 400 Wp (párrafo 17, sin fuente enlazada).


## <a id="a52"></a>52. Placas solares en Madrid: ayudas, bonificaciones y trámites

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-madrid-ayudas-bonificaciones-y-tramites) · 33 bloques

> La auditoría (§3.1) señala que este artículo repite la idea errónea de la deducción del IRPF. Revisa ese párrafo junto con el del IRPF. El título cambia «bonificaciones» por «IBI», que es la bonificación principal del artículo.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en Madrid: ayudas, bonificaciones y trámites<br>*59 car. · 659 px* | **Placas solares en Madrid: ayudas, IBI y trámites**<br>*48 car. · 556 px* |
| Resumen | Guía práctica para instalar placas solares en Madrid: descubre las ayudas disponibles, las bonificaciones fiscales y los trámites necesarios para aprovechar al máximo tu inversión.<br>*180 car.* | **En Madrid puedes combinar ayudas autonómicas, bonificaciones del IBI y el ICIO y deducciones del IRPF. Te explicamos los trámites y plazos orientativos.**<br>*152 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Instalar placas solares en Madrid es una decisión cada vez más común entre los madrileños, atraídos por el ahorro en la factura de la luz y las ayudas disponibles. | **Para instalar placas solares en Madrid puedes combinar ayudas autonómicas, bonificaciones del IBI y el ICIO y deducciones del IRPF, y tramitar licencia y legalización.** |

**Párrafos de más de 80 palabras**

- P6 (86 palabras): Dividir antes de «Además, algunos ayuntamientos ofrecen ayudas locales complementarias…» (42 + 44 palabras).
- P8 (90 palabras): Dividir antes de «A nivel estatal, en el IRPF puedes aplicar…» (60 + 30 palabras). Ninguna división deja dos párrafos de 40; esta separa los impuestos municipales del IRPF.


## <a id="a53"></a>53. Placas solares en una comunidad: costes y reparto entre vecinos

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-una-comunidad-costes-y-reparto-entre-vecinos) · 35 bloques

> El párrafo 10 habla de tres quintos para mejoras y de mayoría simple en otros casos; el artículo de urbanizaciones dice mayoría simple sin matices. Conviene unificar con la fuente legal.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en una comunidad: costes y reparto entre vecinos<br>*63 car. · 707 px* | **Placas solares en una comunidad: costes y reparto**<br>*49 car. · 582 px* |
| Resumen | Descubre cuánto cuesta instalar placas solares en una comunidad de vecinos y cómo se reparten los gastos y beneficios entre los propietarios.<br>*141 car.* | **Una instalación solar en una comunidad cuesta, como orientación, entre 1.000 y 1.500 € por kWp. El reparto entre vecinos se acuerda en junta.**<br>*141 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Instalar placas solares en una comunidad de vecinos puede generar importantes ahorros en la factura eléctrica, pero también plantea dudas sobre quién paga la instalación y cómo se reparten los beneficios. | **El coste de las placas solares en una comunidad se reparte entre los vecinos según el modelo que acuerde la junta de propietarios.** |
| P6 · Costes de instalar placas solares en una comunidad | El coste total de una instalación fotovoltaica en un edificio depende de varios factores: la potencia instalada (medida en kilovatios pico, kWp), el tipo de paneles, la complejidad de la cubierta, los sistemas de monitorización y los trámites administrativos. | **El coste depende sobre todo de la potencia instalada en kWp, el tipo de paneles, la cubierta, la monitorización y los trámites.** |

**Párrafos de más de 80 palabras**

- P2 (84 palabras): Dividir antes de «Su importancia radica en que permiten reducir…» (57 + 27 palabras). Ninguna división deja dos párrafos de 40.
- P6 (85 palabras): Con la nueva primera frase baja a unas 68 palabras; no hace falta dividirlo.
- P14 (86 palabras): Dividir antes de «También influye el tipo de contador…» (47 + 39 palabras).
- P16 (82 palabras): Dividir antes de «No obstante, la comunidad puede acordar…» (53 + 29 palabras). Ninguna división deja dos de 40; esta separa la regla general de la excepción.
- P20 (90 palabras): Dividir antes de «También es útil revisar las guías de la CNMC…» (43 + 47 palabras).

**Párrafos de menos de 40 palabras** (prioridad baja)

- P11 (29 palabras): Dejar: cierra la sección con la recomendación y el enlace; unido al párrafo 10 pasaría de 80 palabras.

**Datos por verificar antes de aplicar**

- 1.000-1.500 € por kWp (resumen): el párrafo 6 lo atribuye a «datos del sector» sin fuente enlazada.


## <a id="a54"></a>54. Placas solares en urbanizaciones y casas adosadas: qué permiten los estatutos

[Ver artículo](https://unautonomo.com/articulos/placas-solares-en-urbanizaciones-y-casas-adosadas-que-permiten-los-estatutos) · 40 bloques

> El título deja «urbanizaciones» fuera para caber en 600 px; si se prefiere conservarla, «Placas solares en urbanizaciones y adosados» (534 px) cabe, pero pierde «estatutos».

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares en urbanizaciones y casas adosadas: qué permiten los estatutos<br>*77 car. · 838 px* | **Placas solares en adosados: qué dicen los estatutos**<br>*51 car. · 594 px* |
| Resumen | Los estatutos de la comunidad determinan cómo y dónde instalar placas solares en urbanizaciones y adosados. Analizamos las opciones y criterios para tomar una decisión informada.<br>*178 car.* | **Si tu adosado tiene cubierta privativa y los estatutos no lo prohíben, basta con comunicarlo a la comunidad; en zonas comunes hace falta acuerdo de la junta.**<br>*157 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La instalación de placas solares en urbanizaciones y casas adosadas plantea una duda recurrente: ¿qué permiten exactamente los estatutos de la comunidad? | **Si los estatutos no lo prohíben y usas tu cubierta privativa, generalmente puedes poner placas solares; en elementos comunes necesitas acuerdo de la junta.** |
| P6 · Criterios de comparación | Para comparar las opciones de forma homogénea, utilizamos seis criterios: permisos y estatutos, viabilidad técnica, coste inicial, ahorro y rendimiento, facilidad de uso y mantenimiento, e impacto en la comunidad. | **Comparamos las opciones con seis criterios: permisos, viabilidad técnica, coste inicial, ahorro, mantenimiento e impacto en la comunidad.** |
| P7 · Permisos y estatutos | La instalación individual suele requerir solo comunicación previa a la comunidad si afecta a elementos privativos, pero si se usan elementos comunes (como la cubierta del edificio) se necesita acuerdo de la junta. | **La instalación individual en elementos privativos suele requerir solo comunicarla a la comunidad; si usa elementos comunes, como la cubierta, necesita acuerdo de la junta.** |
| P14 · Recomendación según el perfil del lector | Si vives en un adosado con cubierta privativa y los estatutos no lo impiden, la instalación individual es la opción más directa y rentable a corto plazo. | **Con un adosado de cubierta privativa y sin prohibición en los estatutos, lo más directo y rentable a corto plazo es la instalación individual.** |
| P17 · ¿Qué mayoría se necesita para aprobar placas solares en zonas comunes? | La Ley de Propiedad Horizontal establece que para instalar infraestructuras de autoconsumo en elementos comunes se requiere mayoría simple de los propietarios, salvo que los estatutos exijan una mayoría cualificada. | **Basta la mayoría simple de los propietarios, según la Ley de Propiedad Horizontal, salvo que los estatutos exijan una mayoría cualificada.** |

**Datos por verificar antes de aplicar**

- Mayoría simple para instalar autoconsumo en elementos comunes (párrafos 4 y 17, y la nueva primera frase del 17): no se enlaza el texto de la Ley de Propiedad Horizontal, y el artículo sobre comunidades habla de tres quintos si es mejora o innovación.


## <a id="a55"></a>55. Placas solares para pequeños negocios y locales: costes y rentabilidad

[Ver artículo](https://unautonomo.com/articulos/placas-solares-para-pequenos-negocios-y-locales-costes-y-rentabilidad) · 44 bloques

> El resumen actual cumple longitud y no empieza por «Descubre»; se deja.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares para pequeños negocios y locales: costes y rentabilidad<br>*70 car. · 760 px* | **Placas solares para negocios: costes y rentabilidad**<br>*51 car. · 583 px* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Instalar placas solares en un pequeño negocio es una decisión económica clave para reducir la factura eléctrica. | **En un pequeño negocio, 5 kWp sin baterías pueden costar entre 4.500 y 6.500 euros antes de ayudas y amortizarse en unos 4-7 años.** |
| P3 · Rentabilidad: un número que depende de tu caso | La rentabilidad de una instalación solar no es un número fijo: depende del precio de la luz, del horario de consumo del negocio y de la ubicación. | **La rentabilidad no es un número fijo: depende del precio de la luz, del horario de consumo del negocio y de la ubicación.** |
| P12 · Inversión y rentabilidad compartida | La inversión inicial para un negocio que se une a una comunidad energética suele ser menor que la de una instalación individual: puede oscilar entre 1.000 y 3.000 euros, dependiendo de la potencia asignada. | **Unirte a una comunidad energética suele costar menos que una instalación individual: entre 1.000 y 3.000 euros, según la potencia asignada.** |

**Párrafos de más de 80 palabras**

- P6 (89 palabras): Dividir antes de «Es la alternativa más sencilla y la que requiere menor inversión…» (46 + 43 palabras).
- P7 (87 palabras): Dividir antes de «Según datos de la Comisión Europea, el precio medio…» (31 + 56 palabras). Ninguna división deja dos de 40; esta separa el coste del ahorro y el retorno.
- P9 (83 palabras): Dividir antes de «La vida útil de las baterías de litio…» (51 + 32 palabras). Ninguna división deja dos de 40.
- P12 (89 palabras): Con la nueva primera frase baja a unas 76 palabras; si aun así se quiere dividir, hacerlo antes de «La clave está en la gestión…» (55 + 34).

**Datos por verificar antes de aplicar**

- 4.500-6.500 € para 5 kWp sin baterías y retorno de 4-7 años (apertura): salen del párrafo 7, sin fuente enlazada.
- 1.000-3.000 € por unirse a una comunidad energética (nueva primera frase del párrafo 12): sin fuente enlazada.


## <a id="a56"></a>56. Placas solares para zonas comunes: cómo ahorrar en ascensor, escaleras y garaje

[Ver artículo](https://unautonomo.com/articulos/placas-solares-para-zonas-comunes-como-ahorrar-en-ascensor-escaleras-y-garaje) · 37 bloques

> El subtítulo «Normativa, licencia y distribuidora» va antes de la segunda parte del párrafo 14 una vez dividido (la que empieza por «En este otro artículo…»), de modo que agrupa esa parte y el párrafo 15. El párrafo 6 repite casi literalmente la definición del párrafo 1 y el párrafo 7 repite su primera frase al final; conviene recortarlos. La apertura ya responde al título.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares para zonas comunes: cómo ahorrar en ascensor, escaleras y garaje<br>*79 car. · 868 px* | **Placas solares para zonas comunes: cómo ahorrar**<br>*47 car. · 580 px* |
| Resumen | Descubre cómo las placas solares para zonas comunes reducen la factura eléctrica del ascensor, la luz de escaleras y el garaje, y qué pasos seguir en una comunidad de vecinos.<br>*175 car.* | **Una instalación solar bien dimensionada puede cubrir entre el 30% y el 60% del consumo de ascensor, escaleras y garaje. Así se aprueba y se reparte el ahorro.**<br>*158 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| P20 · ¿Qué mantenimiento requieren las placas solares para zonas comunes? | El mantenimiento es mínimo: limpieza periódica de los paneles (una o dos veces al año) y revisión de las conexiones y del inversor cada 2-3 años. | **El mantenimiento es mínimo: limpiar los paneles una o dos veces al año y revisar conexiones e inversor cada 2-3 años.** |

**Párrafos de más de 80 palabras**

- P9 (88 palabras): Dividir antes de «En edificios con garaje, la ventilación y la iluminación…» (44 + 44 palabras).
- P14 (90 palabras): Dividir antes de «En este otro artículo explicamos las mayorías necesarias…» (42 + 48 palabras).
- P16 (85 palabras): Dividir antes de «Una instalación bien diseñada puede priorizar…» (58 + 27 palabras). Ninguna división deja dos de 40.
- P21 (82 palabras): Quitar la frase repetida «Se refleja en la factura eléctrica de la comunidad, por lo que se reparte según el coeficiente de participación de cada vecino en los gastos comunes.»: repite la primera. Queda en unas 56 palabras.

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Qué son exactamente las placas solares para zonas comunes?», antes de P5: H3 **La comunidad como titular**
- En «Cómo funciona el autoconsumo en las áreas compartidas», antes de P9: H3 **Requisitos y consumo de cada servicio**
- En «Contexto normativo y mayorías para aprobar la instalación», antes de P14: H3 **Normativa, licencia y distribuidora**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P22 (34 palabras): Dejar: cierre útil con el enlace y el aviso del acta; unido al párrafo 21 pasaría de 80 palabras.

**Datos por verificar antes de aplicar**

- 30-60% del consumo de las zonas comunes (resumen): el párrafo 10 lo atribuye a SolarPower Europe sin enlace al estudio concreto.
- Limpieza una o dos veces al año y revisión cada 2-3 años (nueva primera frase del párrafo 20): sin fuente.


## <a id="a57"></a>57. Placas solares y granizo, nieve o tormentas: qué cubre el seguro

[Ver artículo](https://unautonomo.com/articulos/placas-solares-y-granizo-nieve-o-tormentas-que-cubre-el-seguro) · 31 bloques

> El título deja fuera «tormentas» para caber en 600 px; el resumen y la apertura la mantienen.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Placas solares y granizo, nieve o tormentas: qué cubre el seguro<br>*64 car. · 703 px* | **Placas solares, granizo y nieve: qué cubre el seguro**<br>*52 car. · 592 px* |
| Resumen | Descubre qué cubre el seguro de tus placas solares frente a granizo, nieve o tormentas, y cómo proteger tu inversión con las coberturas adecuadas.<br>*146 car.* | **El seguro de hogar no siempre cubre las placas solares frente a granizo, nieve o tormentas: revisa si están declaradas y qué garantías incluye tu póliza.**<br>*153 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Cada vez son más los hogares que apuestan por la energía solar para reducir su factura eléctrica y ganar en sostenibilidad. | **El seguro puede cubrir los daños de granizo, nieve o tormentas en tus placas, pero depende de la póliza y de que estén declaradas.** |
| P6 · Cómo funciona el seguro para autoconsumo: lo que debes revisar | Si ya tienes placas solares o estás pensando en instalarlas, es probable que tu seguro de hogar incluya alguna cobertura básica para la instalación, pero no siempre es suficiente. | **Tu seguro de hogar puede incluir una cobertura básica para las placas, pero no siempre es suficiente.** |
| P7 · Comparativa de coberturas habituales según el tipo de seguro | Para que lo veas más claro, aquí tienes una tabla orientativa con las coberturas que suelen incluir los seguros de hogar estándar frente a los seguros específicos para placas solares. | **Los seguros específicos para placas suelen cubrir más riesgos meteorológicos que un seguro de hogar estándar, como resume esta tabla orientativa.** |

**Párrafos de menos de 40 palabras** (prioridad baja)

- P5 (28 palabras): Dejar: introduce la lista de coberturas.
- P10 (35 palabras): Dejar: introduce la lista de consejos.

**Instrucciones de la IA dentro del texto**

- «En este artículo te contamos, con un tono cercano, qué cubre el seguro de placas solares y granizo, nieve o tormentas, para que puedas tomar decisiones informadas y dormir más tranquilo.» → **«En este artículo te contamos qué cubre el seguro de tus placas solares frente a granizo, nieve o tormentas, para que puedas tomar decisiones informadas.»**


## <a id="a58"></a>58. Problemas comunes: el inversor da error o la producción baja

[Ver artículo](https://unautonomo.com/articulos/problemas-comunes-el-inversor-da-error-o-la-produccion-baja) · 32 bloques

> Los párrafos 17 y 18 no responden a la pregunta frecuente; quedarían mejor bajo un H2 propio de cierre. La frase «Los problemas comunes: el inversor da error o la producción baja son…» (párrafos 1 y 11) mete el título entero de forma forzada; conviene redactarla con naturalidad.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Problemas comunes: el inversor da error o la producción baja<br>*60 car. · 674 px* | **El inversor da error o la producción baja: qué hacer**<br>*52 car. · 583 px* |
| Resumen | Descubre por qué tu inversor muestra errores o genera menos energía de la esperada y cómo solucionarlo con soluciones prácticas y cercanas.<br>*139 car.* | **Un error del inversor suele deberse a fallos de comunicación, de la red o a sobrecalentamiento; si baja la producción, revisa sombras, suciedad y conexiones.**<br>*157 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Te ha pasado que miras la aplicación de tu instalación solar y ves un mensaje de error en el inversor? | **Si el inversor da error o la producción baja, las causas más habituales son fallos de comunicación, variaciones de la red, sobrecalentamiento, sombras o suciedad.** |
| P13 · ¿Por qué mi inversor muestra un error de conexión a red? | Este error suele indicar que el inversor no detecta la red eléctrica o que los parámetros de tensión y frecuencia están fuera de los límites permitidos. | **Suele indicar que el inversor no detecta la red o que la tensión y la frecuencia están fuera de los límites permitidos.** |

**Párrafos de más de 80 palabras**

- P1 (85 palabras): Con la nueva apertura, quitar también «¿O que, sin ningún aviso, la producción de energía ha caído en picado?» y «No estás solo.», que ya no encajan. Queda en unas 73 palabras.
- P4 (83 palabras): Quitar la frase de relleno «Si el error está relacionado con el inversor o la producción, puedes consultar nuestra guía sobre problemas comunes: el inversor da error o la producción baja para ampliar información.»: enlaza a este mismo artículo. Queda en unas 54 palabras.
- P9 (90 palabras): Dividir antes de «El inversor, por seguridad, se desconecta…» (50 + 40 palabras).

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Cómo puedo saber si el problema es del inversor o de los paneles?», antes de P17: H3 **Dimensionado y otros recursos**


## <a id="a59"></a>59. ¿PVPC o una tarifa de comercializadora eléctrica? Cuál te conviene

[Ver artículo](https://unautonomo.com/articulos/pvpc-o-una-tarifa-de-comercializadora-electrica-cual-te-conviene) · 37 bloques

> El resumen actual cumple y se deja. Revisar la afirmación de que en el PVPC la compensación «no puede superar el 50% de tu factura» (párrafos 7 y 16, y tabla): no tiene fuente enlazada. El párrafo 20 repite dos veces la misma frase sobre la CNMC y Red Eléctrica.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿PVPC o una tarifa de comercializadora eléctrica? Cuál te conviene<br>*66 car. · 730 px* | **PVPC o tarifa de comercializadora: cuál te conviene**<br>*51 car. · 590 px* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La tarifa de luz con placas solares: PVPC vs mercado libre de electricidad marca tu factura. | **Con placas solares, el PVPC suele convenir si consumes en horas de sol; el mercado libre, si quieres mejor pago por excedentes o factura estable.** |
| P4 · ¿Qué debes mirar en la tarifa de cada opción? | Debemos prestar atención a cinco criterios: el precio de la energía, la compensación de excedentes, la estabilidad de la factura, la facilidad de contratación y el perfil de usuario ideal. | **Fíjate en cinco criterios: precio de la energía, compensación de excedentes, estabilidad de la factura, facilidad de contratación y perfil de usuario.** |


## <a id="a60"></a>60. Qué capacidad de batería necesito según mi consumo

[Ver artículo](https://unautonomo.com/articulos/que-capacidad-de-bateria-necesito-segun-mi-consumo) · 32 bloques

> Con la nueva apertura, quitar también la segunda frase («La respuesta suele estar en la capacidad de la batería.»), que respondía a la pregunta eliminada. La frase «qué capacidad de batería necesito según mi consumo» aparece forzada en los párrafos 1, 4 y 8.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Qué capacidad de batería necesito según mi consumo<br>*50 car. · 611 px* | **Qué capacidad de batería necesito para mi consumo**<br>*49 car. · 596 px* |
| Resumen | Elegir la batería solar adecuada depende de tu consumo diario y de cómo lo distribuyes. Te explicamos cómo calcular la capacidad necesaria con ejemplos prácticos.<br>*162 car.* | **La capacidad de batería se calcula con tu consumo nocturno, la profundidad de descarga y el rendimiento. Te lo explicamos con ejemplos para varios perfiles.**<br>*156 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Por qué tu instalación solar no rinde como esperabas? | **La capacidad de batería que necesitas depende sobre todo de tu consumo nocturno, de la profundidad de descarga y del rendimiento de la batería.** |

**Párrafos de menos de 40 palabras** (prioridad baja)

- P6 (21 palabras): Dejar: introduce la lista de factores.


## <a id="a61"></a>61. Qué pasa con las placas solares si vendes la casa: todo lo que necesitas saber

[Ver artículo](https://unautonomo.com/articulos/que-pasa-con-las-placas-solares-si-vendes-la-casa-todo-lo-que-necesitas-saber) · 38 bloques

> Con la nueva apertura, quitar «Es una situación cada vez más común.», que se refería a la pregunta eliminada. El último enlace del párrafo 22 apunta a este mismo artículo.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Qué pasa con las placas solares si vendes la casa: todo lo que necesitas saber<br>*78 car. · 832 px* | **Qué pasa con las placas solares si vendes la casa**<br>*49 car. · 576 px* |
| Resumen | Vender una casa con placas solares plantea dudas sobre su titularidad, el contrato de compensación y las obligaciones fiscales. Te explicamos las opciones y cómo evitar problemas.<br>*179 car.* | **Si están fijas al tejado, las placas solares pasan al comprador, salvo pacto en contra. Revisa el contrato, las ayudas y los impuestos antes de vender.**<br>*151 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Estás pensando en vender tu casa y tienes placas solares en el tejado? | **Si vendes la casa, las placas solares fijas al tejado pasan al comprador, salvo que acordéis otra cosa en el contrato de compraventa.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿De quién son las placas solares cuando vendes la vivienda?», antes de P5: H3 **Qué valorará el comprador**
- En «El contrato de autoconsumo: ¿se puede transferir al nuevo dueño?», antes de P8: H3 **Factura final y lectura del contador**
- En «Aprovecha las ventajas de la energía solar también al vender», antes de P21: H3 **Tarifas, ampliaciones y normativa**

**Datos por verificar antes de aplicar**

- Las placas fijas pasan al comprador salvo pacto en contra (resumen y apertura): el párrafo 3 lo afirma sin fuente legal enlazada.


## <a id="a62"></a>62. Rentabilidad de las placas solares con ejemplos reales

[Ver artículo](https://unautonomo.com/articulos/rentabilidad-de-las-placas-solares-con-ejemplos-reales) · 37 bloques

> El resumen actual cumple y se deja. El título habla de «ejemplos reales», pero el párrafo 5 dice que son «instalaciones tipo»; conviene aclararlo. La frase de la CNMC del párrafo 15 («ha oscilado en los últimos años») no aporta ningún dato.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Rentabilidad de las placas solares con ejemplos reales<br>*54 car. · 615 px* | **Rentabilidad de las placas solares: ejemplos reales**<br>*51 car. · 583 px* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La rentabilidad de las placas solares con ejemplos reales es clave para hogares y empresas que evalúan instalar autoconsumo fotovoltaico. | **En los tres casos analizados, las placas se amortizan en unos 5-7 años, según potencia, autoconsumo y precio de la luz.** |
| P5 · Ejemplos reales de rentabilidad en distintos escenarios | Para ilustrar la rentabilidad de las placas solares con ejemplos reales, se presentan tres casos representativos basados en datos de instalaciones tipo y precios de mercado de 2025. | **Los tres casos siguientes, una vivienda, una comunidad y una nave, usan datos de instalaciones tipo y precios de mercado de 2025.** |
| P18 · ¿La rentabilidad de las placas solares está garantizada? | No hay garantía absoluta, ya que depende de variables como el precio futuro de la electricidad, el rendimiento real de los paneles y la estabilidad regulatoria. | **No hay garantía absoluta: depende del precio futuro de la luz, del rendimiento real de los paneles y de la estabilidad regulatoria.** |
| P21 · Fuentes y referencias | Para la elaboración de este artículo se han consultado datos de la Agencia Internacional de Energía (AIE) sobre costes de la fotovoltaica, informes del IDAE sobre autoconsumo y estadísticas de la CNMC sobre precios eléctricos. | **Este artículo se basa en datos de la AIE, el IDAE y la CNMC sobre costes de la fotovoltaica, autoconsumo y precios eléctricos.** |

**Párrafos de más de 80 palabras**

- P15 (97 palabras): Dividir antes de «Para una vivienda media con un consumo anual de 3.500 kWh…» (45 + 52 palabras).

**Datos por verificar antes de aplicar**

- Amortización de unos 5-7 años en los tres casos (apertura): los datos de las instalaciones (párrafos 6 a 11) no tienen fuente enlazada.


## <a id="a63"></a>63. ¿Se pueden instalar placas solares uno mismo? Legalidad y rentabilidad

[Ver artículo](https://unautonomo.com/articulos/se-pueden-instalar-placas-solares-uno-mismo-legalidad-y-rentabilidad) · 36 bloques

> El resumen actual cumple y se deja. La fuga «con un enfoque cercano» del párrafo 2 no venía marcada en la entrada.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿Se pueden instalar placas solares uno mismo? Legalidad y rentabilidad<br>*70 car. · 771 px* | **Instalar placas solares uno mismo: ley y rentabilidad**<br>*53 car. · 592 px* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Te has preguntado alguna vez si podrías colocar tú mismo esas placas solares que ves en los tejados? | **Puedes montar tú las placas solares, pero legalizarlas exige el boletín de un instalador autorizado y, a menudo, el ahorro se diluye.** |

**Párrafos de más de 80 palabras**

- P4 (86 palabras): Dividir antes de «Además, si la instalación supera cierta potencia…» (47 + 39 palabras).
- P12 (81 palabras): Quitar la frase repetida «Esta opción puede reducir costes sin comprometer la seguridad ni la legalidad.»: repite la primera. Queda en unas 69 palabras.
- P18 (87 palabras): Dividir antes de «Según datos de la IDAE, una instalación bien dimensionada…» (50 + 37 palabras). Ninguna división deja dos de 40.

**Instrucciones de la IA dentro del texto**

- «En este artículo respondemos a la pregunta: ¿se pueden instalar placas solares uno mismo? Legalidad y rentabilidad, con un enfoque cercano y sin promesas exageradas.» → **«En este artículo respondemos a la pregunta de si se pueden instalar placas solares uno mismo, sin promesas exageradas.»**

**Datos por verificar antes de aplicar**

- Para legalizar hace falta el boletín (CIE) de un instalador autorizado (apertura): el párrafo 4 lo afirma sin enlazar la norma.


## <a id="a64"></a>64. Seguro para placas solares: coberturas y precio medio

[Ver artículo](https://unautonomo.com/articulos/seguro-para-placas-solares-coberturas-y-precio-medio) · 35 bloques

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Seguro para placas solares: coberturas y precio medio<br>*53 car. · 613 px* | **Seguro para placas solares: coberturas y precio**<br>*47 car. · 553 px* |
| Resumen | Descubre qué cubre un seguro para placas solares, cuánto cuesta de media y cómo proteger tu inversión fotovoltaica frente a daños, robos o fenómenos meteorológicos.<br>*164 car.* | **Un seguro básico para una instalación solar doméstica cuesta, como orientación, entre 80 y 150 euros al año y cubre daños, robo y responsabilidad civil.**<br>*152 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Te imaginas invertir en placas solares y que un granizo inesperado o un robo te deje sin retorno? | **Una póliza básica para placas solares en una vivienda ronda los 80-150 euros al año, según el valor de la instalación y la zona.** |
| P5 · Coberturas habituales en un seguro para placas solares | Los seguros para instalaciones fotovoltaicas suelen adaptarse a las necesidades de cada usuario, pero hay una serie de coberturas que se repiten en la mayoría de las pólizas. | **La mayoría de las pólizas para placas solares incluyen daños materiales, robo y responsabilidad civil.** |

**Párrafos de más de 80 palabras**

- P13 (90 palabras): Dividir antes de «Con una póliza que cubra daños atmosféricos…» (41 + 49 palabras). Si se prefiere separar por casos, antes de «Otro caso:» (53 + 37).

**Instrucciones de la IA dentro del texto**

- «Todo con un lenguaje sencillo, para que tomes decisiones con la información adecuada.» → **«Así podrás tomar decisiones con la información adecuada.»**

**Datos por verificar antes de aplicar**

- 80-150 € al año para una póliza básica (resumen y apertura): el párrafo 7 lo atribuye a un informe de la «Asociación Empresarial Fotovoltaica (AEF)» sin enlace; conviene confirmar que la fuente existe.


## <a id="a65"></a>65. ¿Son una buena opción las placas bifaciales para una vivienda?

[Ver artículo](https://unautonomo.com/articulos/son-una-buena-opcion-las-placas-bifaciales-para-una-vivienda) · 33 bloques

> El resumen actual cumple y se deja.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿Son una buena opción las placas bifaciales para una vivienda?<br>*62 car. · 698 px* | **Placas bifaciales para una vivienda: ¿compensan?**<br>*48 car. · 578 px* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | La tecnología fotovoltaica avanza a pasos agigantados y cada vez son más las opciones disponibles para quienes desean instalar paneles solares en su vivienda. | **Las placas bifaciales solo suelen compensar en viviendas con cubierta plana clara o montaje elevado; en un tejado inclinado convencional, rara vez.** |
| P15 · ¿Puedo instalar placas bifaciales en un tejado inclinado convencional? | Sí, se pueden instalar, pero la ganancia respecto a un panel monofacial será mínima porque la cara posterior queda muy cerca del tejado y recibe poca luz reflejada. | **Sí, pero la ganancia frente a un panel monofacial será mínima, porque la cara posterior queda muy cerca del tejado y recibe poca luz.** |
| P16 · ¿Qué mantenimiento adicional requieren las placas bifaciales? | Además de la limpieza habitual de la cara frontal, es aconsejable limpiar también la parte posterior al menos una vez al año, especialmente si se instalan sobre una superficie que acumula polvo o suciedad. | **Además de la cara frontal, conviene limpiar la posterior al menos una vez al año, sobre todo si debajo hay polvo o suciedad.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿Qué son las placas bifaciales y cómo funcionan?», antes de P4: H3 **Cuánta energía extra producen**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P5 (39 palabras): Dejar: introduce la lista de ventajas.
- P8 (27 palabras): Dejar: introduce la tabla comparativa.
- P9 (25 palabras): Dejar: introduce la lista de escenarios.

**Datos por verificar antes de aplicar**

- Limpieza de la cara posterior al menos una vez al año (nueva primera frase del párrafo 16): sin fuente.


## <a id="a66"></a>66. Subvenciones para placas solares por comunidad autónoma: todo lo que necesitas saber

[Ver artículo](https://unautonomo.com/articulos/subvenciones-para-placas-solares-por-comunidad-autonoma-todo-lo-que-necesitas-saber) · 36 bloques

> Enlaza al artículo del IRPF, que tiene errores (§3.1). Revisa la referencia cuando se corrija. La frase clave «subvenciones para placas solares por comunidad autónoma» se repite de forma forzada en los párrafos 1, 2, 5, 7 y 11.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Subvenciones para placas solares por comunidad autónoma: todo lo que necesitas saber<br>*84 car. · 921 px* | **Subvenciones para placas solares por comunidades**<br>*48 car. · 592 px* |
| Resumen | Descubre cómo funcionan las subvenciones para placas solares por comunidad autónoma, qué ayudas existen y cómo solicitar las principales. Una guía cercana para entender el mapa de incentivos al autoconsumo.<br>*206 car.* | **Las subvenciones autonómicas para placas solares suelen cubrir entre el 20% y el 50% del coste elegible. Te explicamos cómo varían por región y cómo pedirlas.**<br>*158 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | Las subvenciones para placas solares por comunidad autónoma son ayudas públicas que reducen el coste inicial de una instalación fotovoltaica y hacen más accesible el autoconsumo. | **Las subvenciones para placas solares por comunidad autónoma rebajan el coste inicial del autoconsumo, pero cuantías, requisitos y plazos cambian en cada región.** |
| P2 · ¿Qué son las subvenciones para placas solares por comunidad autónoma? | Las subvenciones para placas solares por comunidad autónoma son incentivos económicos que las regiones conceden para fomentar la instalación de energía solar fotovoltaica en viviendas, empresas y edificios públicos. | **Son incentivos que cada región concede para fomentar la fotovoltaica en viviendas, empresas y edificios públicos.** |

**Párrafos de más de 80 palabras**

- P4 (87 palabras): Dividir antes de «Luego se resuelve la concesión y se abona la ayuda…» (48 + 39 palabras).

**Datos por verificar antes de aplicar**

- 20-50% del coste elegible (resumen): el párrafo 5 lo da sin fuente enlazada.


## <a id="a67"></a>67. ¿Te has preguntado por qué algunos paneles solares son azules y otros negros?

[Ver artículo](https://unautonomo.com/articulos/te-has-preguntado-por-que-algunos-paneles-solares-son-azules-y-otros-negros) · 37 bloques

> La apertura ya responde al título. El resumen actual usaba «costo»; el nuevo evita el término. La primera frase actual del párrafo 3 tiene erratas («La placas», «viene a ser es»).

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | ¿Te has preguntado por qué algunos paneles solares son azules y otros negros?<br>*77 car. · 847 px* | **¿Por qué hay paneles solares azules y negros?**<br>*45 car. · 550 px* |
| Resumen | Los paneles solares se presentan en dos colores principales: azul y negro. Esta diferencia revela la tecnología interna y afecta la eficiencia, el costo y la estética. Descubre cuál conviene a tu proyecto.<br>*205 car.* | **Los paneles negros son monocristalinos y más eficientes; los azules, policristalinos y más baratos. Te explicamos cuál conviene a tu tejado.**<br>*140 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| P3 · ¿De qué se componen las placas solares? | La placas solares están hechas de silicio, y viene a ser es el segundo elemento más abundante en la corteza terrestre, pero debe purificarse y cristalizarse para usarse en células solares. | **Las placas solares están hechas de silicio, el segundo elemento más abundante de la corteza terrestre, que se purifica y cristaliza antes de usarse.** |
| P6 · ¿Cuál es el rendimiento y eficiencia de este tipo de placas solares? | Un panel monocristalino típico de 400 W ocupa alrededor de 1,9 m², mientras que un policristalino de 330 W necesita unos 2,1 m² para entregar menos potencia. | **El monocristalino rinde más por superficie: uno de 400 W ocupa unos 1,9 m², y un policristalino de 330 W, unos 2,1 m².** |
| P10 · ¿Conviene pagar más por una placa de silicio monocristalino? | El sobrecoste inicial del monocristalino se compensa con creces si se aprovecha mejor el espacio o si se necesita maximizar la producción en una superficie reducida. | **Sí, si el espacio es limitado: el sobrecoste del monocristalino se compensa cuando hay que maximizar la producción en poca superficie.** |

**Más de 2 párrafos seguidos: subtítulo nuevo**

- En «¿De qué se componen las placas solares?», antes de P5: H3 **Por qué uno es negro y otro azul**
- En «¿Cuál es el rendimiento y eficiencia de este tipo de placas solares?», antes de P8: H3 **Otros factores del rendimiento real**
- En «¿Conviene pagar más por una placa de silicio monocristalino?», antes de P11: H3 **Instalación, estética y garantía**

**Párrafos de menos de 40 palabras** (prioridad baja)

- P6 (27 palabras): Dejar: con la nueva frase abre la sección con el dato clave.
- P13 (38 palabras): Dejar: resume la tabla e introduce las ventajas y desventajas.

**Datos por verificar antes de aplicar**

- Silicio como segundo elemento más abundante de la corteza terrestre (nueva primera frase del párrafo 3): sin fuente.
- 400 W en 1,9 m² frente a 330 W en 2,1 m² (nueva primera frase del párrafo 6): sin fuente enlazada.


## <a id="a68"></a>68. Trámites para legalizar una instalación de autoconsumo

[Ver artículo](https://unautonomo.com/articulos/tramites-para-legalizar-una-instalacion-de-autoconsumo) · 36 bloques

> Con la nueva apertura, la segunda frase debe empezar por «Cualquier instalación de autoconsumo conectada a la red debe regularizar su situación» (sin «La respuesta corta es sí»). La fuga «con un enfoque práctico y cercano» del párrafo 2 no venía marcada en la entrada.

**Aprobado:** [ ] todo · [ ] solo título y resumen · [ ] no  
**Comentarios:**

| Campo | Actual | Propuesta |
|---|---|---|
| Título | Trámites para legalizar una instalación de autoconsumo<br>*54 car. · 624 px* | **Legalizar una instalación de autoconsumo: trámites**<br>*50 car. · 584 px* |
| Resumen | Pasos para legalizar tu instalación de autoconsumo solar: requisitos, documentación, plazos y verificaciones. Todo lo que necesitas para ponerla en regla sin sustos.<br>*165 car.* | **Para legalizar tu autoconsumo necesitas el boletín eléctrico, el trámite municipal y presentar la documentación ante tu comunidad autónoma.**<br>*139 car.* |

**Responder de inmediato** (primera frase, como máximo 25 palabras)

| Dónde | Ahora empieza | Propuesta |
|---|---|---|
| Inicio del artículo | ¿Acabas de instalar placas solares en casa y te preguntas si estás obligado a legalizarlas? | **Para legalizar tu instalación de autoconsumo necesitas el boletín eléctrico, el trámite municipal que toque y presentar la documentación ante tu comunidad autónoma.** |
| P13 · ¿Es obligatorio legalizar una instalación de autoconsumo aislada? | Las instalaciones aisladas de la red no necesitan los mismos trámites que las conectadas, pero sí deben cumplir el reglamento eléctrico y, en muchos casos, comunicarse a la comunidad autónoma. | **Una instalación aislada no necesita los mismos trámites que una conectada, pero sí cumplir el reglamento eléctrico y, a menudo, comunicarse a la comunidad autónoma.** |
| P17 · Resumen y siguientes pasos | A lo largo de este artículo has visto los trámites para legalizar una instalación de autoconsumo: desde la revisión de la normativa municipal hasta la inscripción en el registro y la comprobación final. | **Legalizar el autoconsumo exige revisar la normativa municipal, conseguir el boletín, presentar la documentación, inscribir la instalación y comprobar el resultado.** |

**Párrafos de más de 80 palabras**

- P5 (84 palabras): Dividir antes de «Aprovecha para preguntar por posibles bonificaciones…» (56 + 28 palabras). Ninguna división deja dos de 40.
- P8 (81 palabras): Dividir antes de «En este punto conviene revisar qué inversor has montado…» (49 + 32 palabras). Ninguna división deja dos de 40.

**Párrafos de menos de 40 palabras** (prioridad baja)

- P11 (25 palabras): Dejar: introduce la tabla de comprobaciones.

**Instrucciones de la IA dentro del texto**

- «En este artículo te explico los trámites para legalizar una instalación de autoconsumo de principio a fin, con un enfoque práctico y cercano.» → **«En este artículo te explico los trámites para legalizar una instalación de autoconsumo de principio a fin.»**

