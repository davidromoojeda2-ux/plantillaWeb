# Design

## Context

Hoy `EmbeddedSolarParametersSource` lee `parametros-solares.json` una vez y valida cada valor (unidad, IVA, fuente, rango). La firma (`revisadoPor`, `fechaRevision`) es del archivo entero y decide si la calculadora existe en producción. Los ajustes de publicidad ya resuelven un problema parecido: versiones numeradas en MongoDB, un lector con caché que sigue con la última versión conocida si la base falla, y `Use()` para aplicar al momento lo que se acaba de guardar.

## Goals / Non-Goals

**Goals**: cambiar una cifra sin desplegar; que un agente vigile y proponga con fuente; que solo una persona apruebe y firme; mismas validaciones que hoy; nada cambia hasta la primera aprobación.

**Non-Goals**: aplicar cambios sin revisión; leer fuentes externas desde el servidor; editar escenarios, curvas o la lista de parámetros y ayudas.

## Decisions

### D1. El archivo es la versión 0 y MongoDB guarda la parte editable

Una versión (`SolarFigureVersion`, colección `solar_figures`) guarda **todas** las cifras editables, no solo la que cambió: valor, fuente, URL y fecha de consulta de cada parámetro, y porcentaje, base máxima, fechas, fuente, URL y fecha de consulta de cada ayuda. Además, su número, quién la creó, por qué, la propuesta que la originó y la firma.

Las cifras vigentes salen de superponer la última versión al archivo y validar el resultado con el lector de siempre. Un parámetro o ayuda que el archivo ya no tiene se ignora (y se anota en el registro); uno nuevo en el archivo toma el valor del archivo. Así, un PR puede seguir añadiendo parámetros o cambiando curvas sin migraciones.

*Alternativa descartada*: guardar el archivo entero en MongoDB. Cualquier cambio de esquema exigiría migrar las versiones guardadas.

### D2. Lectura asíncrona con caché, como la publicidad

`ISolarParametersSource.GetAsync` sustituye a `Get()`. `SolarParametersReader` guarda la versión vigente 30 segundos por proceso, lee con un límite de 3 segundos y, si falla, sigue con la última conocida (al arrancar, la del archivo). Tras aprobar o firmar, `Use()` la aplica al momento en ese proceso; las demás réplicas tardan como mucho 30 segundos. El conjunto compuesto se guarda por número de versión para no validar en cada visita.

`SolarCalculatorAvailability.Current` pasa a `GetCurrentAsync`. La comprobación de arranque (aviso si está encendida sin firma) lee las cifras vigentes como cualquier petición: espera como mucho 3 segundos y, si MongoDB no responde, mira las del archivo.

La firma y el historial llevan el nombre visible de la persona, nunca su usuario de acceso: la firma sale en la página pública.

### D3. Una propuesta cambia un dato

`SolarFigureProposal` (colección `solar_figure_proposals`) apunta a un parámetro (`valor`) o a un campo de una ayuda (`porcentaje`, `baseMaxima`, `desde`, `hasta`), con fuente, URL `https`, fecha de consulta (no futura) y motivo. Estados: `Pending` → `Approved`, `Rejected` o `Superseded`. Al proponer se valida el conjunto entero con el dato nuevo: lo que no pasaría la lectura no llega a la cola. Hay un máximo de 50 propuestas pendientes.

Aprobar aplica el dato a la **última** versión (no a la que había al proponer) y marca como `Superseded` las demás pendientes del mismo dato. Si dos aprobaciones coinciden, la segunda falla por número de versión repetido y se pide recargar.

### D4. Firma

Una versión está firmada si consta quién y cuándo. Al aprobar, la versión nueva queda firmada por quien aprueba **solo si la anterior lo estaba**: aprobar un dato no avala los demás. «Firmar todas las cifras» crea una versión igual a la vigente, firmada, y exige marcar «He contrastado cada cifra con su fuente». La versión 0 está firmada si lo está el archivo.

### D5. Permisos y ámbitos

| Permiso | Roles | Ámbito de clave |
|---|---|---|
| `SolarFiguresView` | Administrador, Editor | `solar:read` |
| `SolarFiguresPropose` | Administrador, Editor | `solar:propose` |
| `SolarFiguresApprove` | Administrador, Editor | ninguno |

Ningún ámbito concede aprobar ni firmar.

### D6. Vigilancia

`solar_parameters_health` y la pantalla del admin avisan de: cifras sin firmar; datos consultados hace más de 60 días (precio de la energía y de los excedentes) o de 365 (el resto); ayudas que vencen en 60 días o menos o ya vencidas; propuestas pendientes.

### D7. Efecto de una propuesta

Al proponer y en el admin se muestra el ahorro anual central y la amortización del ejemplo de la página (el mismo que ve el visitante) con las cifras vigentes y con la propuesta. El caso de uso de la estimación admite un conjunto de cifras explícito para esto.

## Risks / Trade-offs

- **Una cifra aprobada por error se publica en 30 segundos.** Mitigación: validación de rango, efecto visible antes de aprobar, auditoría e historial. Volver atrás es proponer y aprobar el valor anterior.
- **MongoDB caído al arrancar**: se sirven las cifras del archivo hasta que se pueda leer. Si el archivo no está firmado, la calculadora da 404 en producción, que es el lado seguro.
- **La firma de la versión no cubre cambios posteriores del archivo** (escenarios, curvas): esos pasan por PR, que ya pide revisión.
