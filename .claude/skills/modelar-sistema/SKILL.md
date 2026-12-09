---
name: modelar-sistema
description: Modela el diseño detallado desde los requisitos - modelo de dominio con DDD táctico, modelo de datos por esquema de base de datos, eventos, máquinas de estado, secuencias, casos de uso, componentes y actividades en PlantUML - y lo deja coherente en el documento de diseño, los diagramas y el data-model.md de la historia. Úsala cuando una historia o un módulo agregue o cambie entidades, tablas, estados, eventos o flujos entre módulos (por ejemplo /modelar-sistema devoluciones).
argument-hint: <historia, módulo o flujo>
---

# /modelar-sistema

Argumento: historia, módulo o flujo a modelar (`$ARGUMENTS`).

Rutas por defecto: diseño del sistema según el `CLAUDE.md`, diagramas en `docs/uml/`, modelo de la historia en `specs/<carpeta>/data-model.md`. Los nombres de diagrama de abajo son sugerencias: usa los que ya tenga el proyecto.

## 1. Entradas
- Requisitos: CU, RF, RN y glosario de la especificación; la especificación aprobada si es una historia.
- Forma decidida por el `arquitecto`: módulos y dependencias, ADR vigentes.
- Lo que ya existe: tablas y eventos del diseño, el diagrama de clases de dominio y los diagramas del flujo.

## 2. Qué modelo hace falta
| Si el requisito trae... | Modelo | Dónde (sugerido) |
|---|---|---|
| Actores y objetivos nuevos | Casos de uso | `uml/NN-casos-de-uso.puml` |
| Conceptos y reglas del negocio | Clases de dominio (agregados, entidades, objetos de valor) | `uml/NN-clases-dominio.puml` |
| Datos que se guardan | Tablas por esquema | Diseño (sección de persistencia) y `data-model.md` |
| Algo que "pasa" y otros módulos deben saber | Evento de dominio | Diseño (tabla de eventos) y propuesta para los contratos de eventos |
| Estados (PENDIENTE, VIGENTE, ...) | Máquina de estados | `uml/NN-estado-<tema>.puml` |
| Flujo entre módulos, dispositivos o terceros | Secuencia con errores y sin conexión | `uml/NN-secuencia-<tema>.puml` |
| Proceso con decisiones y paralelismo | Actividad | `uml/NN-actividad-<tema>.puml` |
| Módulo o dependencia nueva | Componentes (lo decide el `arquitecto`) | `uml/NN-componentes.puml` |

## 3. Reglas de modelado
- **Dominio:** agregados pequeños; una transacción modifica un agregado; referencias por ID entre agregados; invariantes como métodos del agregado (`Order.confirm()`); dinero con `Money` (`BigDecimal`, impuestos según la skill `dominio`); sin anotaciones del framework ni del ORM.
- **Datos:** esquema del módulo dueño; UUIDv7; `version` para bloqueo optimista en agregados; `row_version` en tablas replicadas a dispositivos; restricciones que defienden RN (`CHECK`, `UNIQUE`, índices parciales); `timestamptz`; borrado lógico solo donde las reglas lo permitan; nada de claves foráneas entre esquemas (se referencia por ID).
- **Eventos:** nombre en pasado (`OrderConfirmed`), emisor único, carga mínima con IDs y montos, sin secretos, hashes ni datos personales innecesarios; consumidores idempotentes; outbox.
- **Estados:** cada transición con su disparador, guarda y efecto; estados terminales explícitos; qué pasa sin conexión.
- **Secuencias:** participantes por módulo; permiso (`recurso:acción`) y auditoría visibles; caminos de error con su código (`403`, `409`, `422`, `423`); idempotencia (`Idempotency-Key`).
- **Nombres:** código y tablas en inglés (`order_line`), textos y notas en el idioma del proyecto; los mismos nombres en diseño, UML, `data-model.md` y contratos.

## 4. Convenciones de PlantUML
- Un archivo por diagrama con prefijo numérico (`NN-tipo-tema.puml`) y `@startuml NN-tipo-tema`; `title` con el CU o RF.
- Estereotipos `<<AggregateRoot>>`; paquetes por módulo; notas para invariantes y reglas (con su RN).
- Sin estilos ni colores propios; Smetana como motor (no requiere Graphviz).
- Regenerar con el comando del `CLAUDE.md`, por ejemplo `java -jar <ruta>/plantuml.jar -charset UTF-8 -Playout=smetana -tsvg -o svg docs/uml/<archivo>.puml`, y revisar que la imagen se genere sin errores.
- Un diagrama nuevo se agrega al índice de documentación y a la matriz de trazabilidad.

## 5. Verificar y entregar
1. Cada elemento del modelo cita el requisito que lo pide; nada sin requisito (si falta, se lo pasas a `analista-requisitos` o `spec-writer`).
2. `/revisar-consistencia` sobre los archivos tocados.
3. Cambios de contrato como propuesta para `contract-designer`; decisiones de forma grande, para `arquitecto` (ADR).
4. Commits atómicos `docs(design): ...` (un modelo o flujo por commit, con su imagen) en la rama de la historia o en `chore/<tema>`.
