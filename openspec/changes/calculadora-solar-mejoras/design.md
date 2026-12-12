# Design

## Context

El motor (`Domain/Solar`) es una función pura; la aplicación redondea una vez y `Application/Solar/Presentation` redacta las frases que usan la página y el PDF. El navegador solo pinta. Todo lo nuevo sigue ese camino: ninguna fórmula en TypeScript.

## Goals / Non-Goals

**Goals**
- Explicar las cifras que hoy sorprenden y decir qué dato las mueve más.
- Dejar al visitante usar su batería y su presupuesto, y valorarlos.
- No mostrar nunca una casilla o un dato que no cambia nada sin decirlo.

**Non-Goals**
- Cambiar las cifras de partida o el método del cálculo.
- Recomendar una capacidad de batería.

## Decisions

### D1. Amortización: se mantiene la definitiva y se explica el retroceso

La amortización sigue siendo el momento a partir del cual el saldo ya no vuelve a ser negativo (spec vigente). El flujo de caja guarda además la **primera** recuperación y el **año del retroceso**. Si un escenario retrocede, el resultado lo explica con una frase, empezando por el central; si no, el prudente, y si no, el favorable.

*Descartado*: dar la primera recuperación como amortización. Es más bonita y engaña: a los 13 años hay que volver a pagar.

### D2. «Qué pesa más»: un dato cada vez, un 20 % a cada lado

Para la instalación propuesta (mismas placas y batería) y en el caso central, se cambian de uno en uno el precio de la luz, la producción, el coste de la instalación y el pago por excedentes, un 20 % a peor y a mejor. Se ordenan por la diferencia de beneficio a 25 años entre los dos extremos. El coste no se mueve si el visitante ha dado su presupuesto.

- Un mismo porcentaje para todos permite compararlos, y la frase lo dice.
- Se ordena por beneficio y no por años: la amortización da saltos (D1) y desordenaría la lista.
- El precio de la luz cambia sin recalcular el consumo: representa que la luz suba o baje después de instalar.
- En la página, una frase con el dato que más pesa y una tabla desplegable. En el PDF, solo la frase.

*Descartado*: un tornado en SVG. Más trabajo y menos legible en móvil que una tabla.

### D3. Batería del visitante y precio a partir del cual compensa

- Nuevos datos opcionales: precio de la batería instalada (500–20.000 €, IVA incluido) y capacidad útil (1–30 kWh). La capacidad exige el precio: sin él habría que inventarlo. La potencia sigue siendo el supuesto.
- El cambio de batería del año 13 cuesta la misma proporción del precio que en los supuestos (3.000 de 4.000 €, hoy un 75 %).
- **Precio límite**: el beneficio a 25 años es lineal en el precio de la batería, así que el límite es `precio + (beneficio con − beneficio sin) / (1 + proporción del cambio)`. Se redondea a decenas hacia abajo. Si sale cero o menos, la batería no compensa a ningún precio.
- **Presupuesto con batería**: la propuesta «sin batería» usa el presupuesto menos el precio de la batería. Si quedan menos de 500 € (el presupuesto mínimo), no se compara ni se da precio límite.

### D4. Valoración del presupuesto

Si hay presupuesto, se calcula la referencia del motor para esa instalación: la parte de las placas, multiplicada por los factores de coste favorable y prudente (hoy de −10 % a +15 %), más la batería (la del visitante tal cual; la de los supuestos, con los mismos factores). Por debajo, dentro o por encima del rango, con una recomendación neutra. El precio por kWp se da sin la batería.

Los factores aún no están firmados, como el resto de cifras: la página no se publica sin esa firma.

### D5. Ayudas: casilla solo si sirve

- La página recibe los tipos de inmueble con alguna ayuda vigente hoy. La casilla lleva esa lista y el script la oculta y la desactiva (no se envía) para los demás. Si no hay ninguna, sale oculta desde el servidor.
- Como la página está en caché y la fecha puede cambiar, el resultado también avisa cuando el visitante marca la casilla y no aplica ninguna ayuda.

La instantánea usa un reloj fijo, para que no cambie el 1 de enero.

### D6. Piso

Se reescribe el aviso: calculamos tu parte como si fuera solo tuya y el precio y el reparto reales dependen del proyecto de la comunidad.

## Risks / Trade-offs

- **Más texto en el resultado** → las piezas nuevas solo aparecen cuando aplican, y la tabla de sensibilidad va plegada.
- **El PDF puede pasar a tres páginas** → solo añade frases; las pruebas de tamaño siguen vigilando.
- **Precio límite con cifras sin firmar** → igual que el resto: sin firma, la página da 404.
