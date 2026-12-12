# Proposal

## Why

La revisión de la calculadora del 11-12-2026 encontró puntos que confunden al visitante o le dan menos de lo que podría, sin necesidad de cambiar las cifras de partida:

- **La amortización da saltos sin explicación.** Si el cambio de inversor del año 13 vuelve a dejar el saldo en negativo, la recuperación anterior se descarta: con 80 € al mes en Madrid el rango va de 6,5 a 13,5 años y nadie dice por qué.
- **No dice qué dato pesa más.** Con 3.600 kWh al año, pasar la luz de 0,20 a 0,15 €/kWh sube la amortización de 8,5 a 13 años. El plan (sección 4) lo preveía y la primera versión lo dejó fuera.
- **La batería es fija.** No se puede indicar su precio ni su capacidad, y no se sabe a qué precio empezaría a compensar.
- **Presupuesto con batería mal comparado.** Con un presupuesto y «con batería», la cuenta «sin batería» usa el mismo importe, que incluye la batería: el aviso «la batería no compensa» se calcula mal.
- **El presupuesto recibido no se valora.** Se usa como inversión, pero no se dice si es caro o barato frente a la referencia.
- **La casilla de las ayudas puede no hacer nada.** Las dos deducciones vencen el 31-12-2026 y no existen para negocios. Marcada sin ayuda aplicable, el resultado no dice nada.
- **«Piso» parece un cálculo completo.** Es la casa con un máximo de 4 placas, y el aviso no lo deja claro.

## What Changes

- **Motor**: primera recuperación y año del retroceso en el flujo de caja; análisis «qué pesa más» con cuatro datos; precio y capacidad de la batería del visitante, con el precio a partir del cual compensa; inversión «sin batería» descontando la batería del presupuesto; referencia de precio para comparar el presupuesto.
- **Página**: dos campos nuevos en «Afinar el cálculo» (precio y capacidad de la batería, solo con batería); casilla de ayudas oculta si el tipo de inmueble no tiene ninguna vigente; en el resultado, la explicación del salto, «qué pesa más», el precio límite de la batería, la valoración del presupuesto y el aviso de que no hay ayuda aplicable.
- **Informe en PDF**: las mismas frases, sin la tabla de «qué pesa más», que no cabe en dos páginas.
- **Textos**: aviso del piso más claro.

**Cambia a propósito el HTML de `/calculadora-solar`**: campos nuevos y atributos de la casilla de ayudas. Ninguna otra página cambia. No cambian URL, canonical, JSON-LD, Consent Mode, GTM, AdSense ni `ads.txt`.

## Capabilities

### Modified Capabilities

- `solar-savings-estimate`: amortización explicada, sensibilidad, batería del visitante y referencia del presupuesto.
- `solar-calculator-page`: campos de la batería, casilla de ayudas y resultado ampliado.
- `solar-calculator-report`: el informe repite las frases nuevas.

## Impact

- **Fuera de alcance**: contrastar y firmar las cifras (lo hace una persona); tarifa por tramos; modo autónomo sin IVA; coche eléctrico y aerotermia; reparto real en pisos; potencia de la batería; edición de cifras desde el admin.
- **Archivos**: `Domain/Solar/*`, `Application/Solar/*`, `Infrastructure/Solar/Report/SolarReportRenderer.cs`, `paginaWeb/Controllers/CalculadoraController.cs`, `paginaWeb/Models/Calculadora/*`, `paginaWeb/Views/Calculadora/*`, `paginaWeb/Scripts/calculadora/*`, `paginaWeb/Styles/components/calculadora.css`, sus pruebas, la instantánea `calculadora-solar` y `docs/operacion/calculadora-solar.md`.
