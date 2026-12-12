# Design

## Context

El motor devuelve cifras ya redondeadas, avisos con código, supuestos con fuente y si las cifras están revisadas. La maqueta (`docs/prototipos/rediseno-vistas/Calculadora.dc.html` y `MovilCalculadora.dc.html`) fija el aspecto: cabecera azul con cinco pasos, panel blanco con la pregunta y panel amarillo «Tu recorrido». Su cálculo y sus textos de ejemplo no se usan.

Aprobar este cambio confirma las decisiones C2, C4, C5 y C6 del plan. C3, quién firma, hace falta antes de encender la página, no antes de construirla.

## Goals / Non-Goals

**Goals**
- Entender el resultado y sus límites sin saber de energía.
- Funcionar bien en un móvil de 390 px, con teclado y con lector de pantalla.
- Menos de 20 KB de JavaScript comprimido y ningún salto de diseño al cargar.

**Non-Goals**
- Fórmulas de energía o dinero en el navegador.
- Guardar, compartir por enlace o medir las respuestas.

## Decisions

### D1. Cuándo existe la calculadora

```text
disponible = SolarCalculator:Enabled y (cifras revisadas o no se exige revisión)
```

- `SolarCalculator:RequireReview` vale `true` por defecto. En producción se fuerza a `true` al arrancar, diga lo que diga la configuración.
- En desarrollo puede apagarse, para revisar la página antes de firmar. En ese caso lleva `noindex` y una banda «Cifras sin revisar».
- La condición vive en un solo sitio de la aplicación. La consultan la página, el punto de cálculo, el menú y el sitemap.
- No disponible: las dos rutas responden 404 y no hay enlaces.
- Si en producción está encendida pero las cifras no están firmadas, se registra un aviso al arrancar. Así se sabe por qué da 404.

### D2. Capas

| Capa | Piezas |
|---|---|
| `Application/Solar` | `GetSolarCalculatorPageQuery`: localidades, supuestos, quién y cuándo revisó, artículos relacionados y ejemplo calculado con el mismo caso de uso. Devuelve «no encontrado» si no está disponible |
| `paginaWeb` | `CalculadoraController` con dos acciones finas; modelos de entrada y salida; textos |
| `Scripts/calculadora` | `contract`, `answers` (respuestas y validación), `steps`, `api`, `location`, `charts`, `result`, `dom`, `app` y `main` |

El menú recibe un dato más en `SiteChromeData`.

### D3. Punto de cálculo

`POST /calculadora-solar/estimacion`, JSON de entrada y salida.

- **Entrada**: las respuestas, con las opciones como texto en lugar de números de enumerado. Un valor desconocido es un error de ese campo.
- **Salida**: un modelo propio de la web, no el de la aplicación. Los textos (`«480 €»`, `«7,5 años»`, avisos) salen formateados en `es-ES` del servidor; las series de los gráficos van como números.
- **Errores**: `ProblemDetails`. Los de validación indican el campo con el mismo nombre que la entrada.
- **Sin antiforgery**: no hay sesión y no escribe nada. Solo acepta `application/json`, cuerpo de 4 KB como máximo y responde `no-store`.
- **Límite**: 120 peticiones por minuto e IP, configurable. Es alto porque muchos móviles comparten IP y cada cálculo tarda unos milisegundos.

### D4. Contrato entre C# y TypeScript

Los tipos se escriben en `contract.ts`. Una prueba de integración guarda la respuesta real como ejemplo JSON versionado y `check:js` comprueba ese ejemplo contra los tipos. Si los dos lados se separan, falla el CI.

### D5. Cuándo se calcula

Se pide la estimación **al llegar al resultado** y al cambiar algo en él. Tras el último cambio se esperan 200 ms y se cancela la petición anterior.

La maqueta enseña una «estimación provisional» desde la primera pregunta. No se incluye: habría que inventar provincia, tejado y batería, y la cifra daría saltos con cada respuesta. El panel amarillo muestra en su lugar las respuestas y lo que falta.

### D6. Pasos

- Los cinco paneles van en el HTML. El servidor pinta el primero visible y el resto oculto, así no hay saltos al cargar.
- Se puede volver a un paso ya visto, pero no saltar a uno sin ver, como en la maqueta.
- Las opciones son botones de radio nativos con `fieldset` y `legend`, no los botones de la maqueta: el teclado y los lectores funcionan sin código.
- Al cambiar de paso, el foco va al título. Solo el resumen del resultado usa `aria-live`.
- **Consumo**: campo numérico con un deslizador de 30 a 300 €. Fuera de ese tramo se escribe a mano. Un selector cambia a kWh al año.
- **Tejado**: lista de 52 provincias, inclinación y orientación. No se ofrece el norte y se explica por qué. La cubierta plana oculta la orientación.
- **Batería**: sin, con o comparar.
- En móvil, las acciones van en una barra fija inferior y «Tu recorrido» se pliega.

### D7. Cómo se cuenta el resultado

| Caso | Texto de la amortización |
|---|---|
| Los tres escenarios se recuperan | «De 6,5 a 13,5 años; lo más probable, 8,5» |
| El prudente no se recupera | «Desde 10 años; en el peor caso no se recupera en 25» |
| Solo el favorable se recupera | «Solo se recupera en el mejor caso, en 20 años» |
| Ninguno | «No se recupera en 25 años» |

- «Lo más probable» solo si la persona que firma acepta esa expresión; si no, «caso central».
- El ahorro va en rango y la inversión sin céntimos, con «IVA incluido».
- Los avisos del motor se traducen a frases en un único archivo de textos, con una prueba que falla si falta alguno. Avisos fijos: no es un presupuesto ni asesoramiento financiero, y la capital representa a toda la provincia.
- Las ayudas, si el visitante marca que cumple los requisitos, van en un recuadro aparte con su vigencia.
- Los datos que aporta el visitante aparecen como «dato tuyo».
- Al comparar, las dos propuestas van lado a lado, o una bajo otra en móvil.

### D8. Gráficos

Dos SVG propios: producción y consumo por mes, y saldo acumulado a 25 años. Cada uno tiene una tabla equivalente desplegable. Sin librerías ni estilos en línea, para la CSP de la fase 4. El del saldo señala el cambio de inversor y de batería, que explica las caídas.

### D9. Ubicación

- El permiso se pide solo al pulsar el botón, con precisión baja y 10 segundos de espera.
- La página ya lleva las 52 localidades con sus coordenadas. El navegador elige la más cercana y las coordenadas del visitante no salen de él.
- Muestra «Hemos elegido Las Palmas. ¿Es correcto?» y deja la lista al lado.
- A más de 220 km de todas se considera fuera de España. El margen es amplio porque Lanzarote está a unos 200 km de Las Palmas de Gran Canaria. Parte de Portugal y del sur de Francia recibirá una provincia española: por eso se pide confirmar.
- La función exige HTTPS; sin soporte, el botón no aparece.

### D10. Sin JavaScript y con errores

- Sin JavaScript se ven el método, los supuestos, el ejemplo resuelto y un aviso de que la herramienta lo necesita.
- Si el servidor no responde en 10 segundos o falla, las respuestas se conservan y hay un botón para reintentar.
- Un error de un campo lleva al paso correspondiente y enfoca el campo. Si la persona está escribiendo en ese mismo paso, se señala sin mover el foco.

### D11. SEO y confianza

- Caché de salida `PaginaPublica`. Canonical propia, migas y JSON-LD `WebPage` con los constructores actuales. Sin marcado de aplicación ni de valoraciones.
- En `sitemaps/paginas.xml`, con la fecha de revisión de las cifras.
- Contenido propio e indexable: cómo se calcula, ejemplo, límites y fuentes, con la atribución a PVGIS.
- Se muestra quién revisó las cifras y cuándo.
- Hasta tres artículos de la categoría indicada en `SolarCalculator:RelatedCategorySlug`. Sin categoría o sin artículos, la sección no se pinta.

### D12. Privacidad

La política de privacidad vive en la base de datos y se edita en el admin. El cambio no la toca: deja una propuesta de texto en `docs/operacion/calculadora-solar.md` para que una persona la revise y la publique antes de encender la página.

## Risks / Trade-offs

- **Encenderla sin firmar** → el código lo impide en producción.
- **Cambiar una cifra y dejar la firma vieja** → no lo detecta el código; es una regla de revisión del PR (ADR-011).
- **Creer que es una oferta** → rango, aviso fijo junto al resultado y sin enlaces a instaladores.
- **El enlace del menú aprieta la barra en anchos intermedios** → se comprueba a 1.024 px con todas las categorías.
- **Muchos visitantes tras una misma IP** → límite alto y mensaje claro al superarlo.

## Migration Plan

1. Integrar con el interruptor apagado: nada cambia en la web.
2. Una persona revisa y firma las cifras, los textos y la política de privacidad.
3. Encender con la variable `SolarCalculator__Enabled=true` en Dokploy.
4. Para retirarla, apagar la variable. Si ya estaba indexada, una retirada definitiva exige una redirección.

## Open Questions

Ninguna bloquea la construcción. Antes de encenderla: quién firma (C3) y qué categoría alimenta los artículos relacionados.
