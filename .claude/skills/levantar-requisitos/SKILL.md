---
name: levantar-requisitos
description: Levanta requisitos con pasos metodológicos - plan de levantamiento, mapa de interesados, elección de técnica, cuestionarios, guías de entrevista, talleres, observación en el lugar de trabajo, análisis documental, priorización MoSCoW y validación - y los convierte en RF, RNF, CU y RN trazables en la especificación. Úsala al empezar un módulo o proceso nuevo, cuando una necesidad llegue vaga o cuando haya que confirmar con el negocio una regla dudosa (por ejemplo /levantar-requisitos devoluciones).
argument-hint: <proceso, módulo o necesidad>
---

# /levantar-requisitos

Argumento: proceso, módulo o necesidad a levantar (`$ARGUMENTS`). Todo lo que generes va en `docs/levantamiento/<NN>-<slug>/` (o la carpeta que indique el `CLAUDE.md`).

## 1. Planificar
Crea `plan.md` con:
- **Objetivo y alcance:** qué proceso, qué queda fuera, qué decisión habilita.
- **Lo que ya se sabe:** RF, CU, RN y supuestos de la especificación relacionados; huecos y contradicciones detectados.
- **Mapa de interesados:** cargo, interés, influencia, conocimiento (alto/medio/bajo) y técnica asignada. Toma los perfiles del negocio de la skill `dominio` (por ejemplo gerencia, supervisores, operadores de primera línea, almacén, soporte técnico, compras, contabilidad, RR. HH., auditoría, clientes).
- **Técnicas elegidas** (tabla de abajo), calendario y quién aplica cada instrumento.

| Objetivo | Técnica | Instrumento (plantilla) |
|---|---|---|
| Datos de muchas personas, volúmenes, frecuencias, prioridades | Cuestionario | `plantillas/cuestionario.md` |
| Entender un proceso, sus excepciones y el porqué | Entrevista semiestructurada | `plantillas/guia-entrevista.md` |
| Acordar reglas entre áreas o resolver conflictos | Taller (JAD) con facilitador | `plantillas/taller.md` |
| Ver lo que de verdad pasa en el lugar de trabajo | Observación (*shadowing*) | `plantillas/observacion.md` |
| Normativa, formatos, reportes actuales | Análisis documental (normas, contratos, hojas de cálculo y sistemas actuales) | Tabla de fuentes en `hallazgos.md` |
| Validar flujos y pantallas | Prototipo con `ux-designer` | Guion de prueba en `plantillas/guia-entrevista.md` §4 |

## 2. Preparar los instrumentos
- Copia la plantilla y adáptala al proceso: preguntas concretas del dominio (los términos y excepciones típicas están en la skill `dominio`), sin jerga técnica.
- Reglas de redacción: una idea por pregunta; neutras (sin sugerir la respuesta); primero las abiertas y después las cerradas; escalas iguales en todo el instrumento; siempre la opción "otro" o "no sé"; pide ejemplos y cifras reales ("¿cuántas veces pasó la semana pasada?").
- Cada pregunta cita el hueco que cubre (`→ RF-XXX-04`, `→ supuesto 3`, `→ nuevo`).
- Datos personales mínimos (según la ley de protección de datos aplicable): cargo y lugar de trabajo, no nombre ni documento de identidad salvo consentimiento.
- Una persona del equipo aplica el instrumento; el agente no contacta al negocio.

## 3. Registrar hallazgos
En `hallazgos.md`, una fila por hallazgo:

| ID | Fuente (técnica, cargo, fecha) | Hallazgo literal o cifra | Tipo (necesidad, regla, restricción, problema, dato) | Requisito afectado | Estado (nuevo, confirma, contradice) |
|---|---|---|---|---|---|

Separa lo que dijo la persona de tu interpretación. Si dos fuentes se contradicen, regístralo y llévalo al taller.

## 4. Analizar y escribir requisitos
- Agrupa por proceso y por módulo dueño (según el diseño del sistema).
- Escribe cada requisito **atómico, verificable, sin ambigüedad y trazable**: "El sistema debe..." con cifras, no "rápido" ni "fácil". Usa los términos del glosario; agrega los nuevos antes.
- Identificadores: siguiente número libre de su serie (`RF-<área>-NN`, `RNF-NN`, `CU-NN`, `RN-NN`, o la convención del proyecto); nunca reutilices uno retirado.
- Prioridad MoSCoW con justificación y sprint propuesto según el calendario de la especificación.
- Casos de uso con actor, precondición, flujo principal, alternos numerados y requisitos (formato de la especificación).
- Reglas legales, tributarias o laborales: "por validar" con la persona responsable.

## 5. Validar
- Prepara `validacion.md` con `plantillas/acta-validacion.md`: requisitos leídos en voz alta o mostrados con prototipo, respuesta de cada interesado (acepta, cambia, rechaza) y pendientes.
- Solo los requisitos aceptados pasan a la especificación. Actualiza la matriz de trazabilidad y, si cambia el calendario, también el calendario.
- Lo que ya es historia pasa a `spec-writer` (`/speckit-specify` si el proyecto usa Spec Kit); lo técnico, a `arquitecto`; lo que cambia el modelo, a `disenador-sistema`.

## 6. Cerrar
- Ejecuta `/revisar-consistencia` sobre los documentos tocados.
- Commits atómicos en `chore/<tema>` (`docs(levantamiento): ...`, `docs(spec): ...`) y aviso por el canal del proyecto (si el `CLAUDE.md` define uno) con lo levantado y las preguntas abiertas.
