---
name: revisar-consistencia
description: Audita y normaliza la coherencia entre los entregables del proyecto - especificación, diseño, plan de orquestación, guía visual, ADR, UML, specs/ de Spec Kit, contratos, CLAUDE.md, constitución, agentes y skills - revisando IDs, terminología del glosario, valores repetidos, calendario, versiones, comandos y diagramas; reporta los hallazgos clasificados y los corrige en commits atómicos. Úsala al cerrar un sprint, después de un levantamiento o de un cambio de diseño, o cuando pidan "uniformizar" o "buscar inconsistencias".
argument-hint: [alcance: todo | docs | specs/<carpeta> | archivo]
---

# /revisar-consistencia

Alcance: `$ARGUMENTS` (por defecto, todo el repositorio menos el código generado o gestionado por herramientas, como `.specify/scripts` y `.claude/skills/speckit-*`, y los documentos marcados como antecedente).

## 1. Inventario
Lista los entregables y su versión/fecha: los documentos que el `CLAUDE.md` lista en "Documentos que mandan", el índice de documentación, `docs/adr/*`, los diagramas (y que cada imagen generada exista), `specs/*/`, los contratos, `CLAUDE.md`, la constitución de Spec Kit, `.claude/agents/*`, `.claude/skills/*` (propias), `CHANGELOG.md`, prototipos y pruebas.

## 2. Revisiones mecánicas (con Grep, nunca a ojo)
| Revisión | Cómo |
|---|---|
| IDs únicos y en orden | Cada `RF-*`, `RNF-*`, `CU-*`, `RN-*`, `ADR-*` y escenario `<id>-En` (o la convención del proyecto) aparece definido una sola vez y en orden numérico; sin huecos sin explicar |
| Referencias que resuelven | Todo ID citado existe; toda ruta de archivo citada existe; todo enlace de diseño (por ejemplo Figma) está registrado en el índice |
| Glosario | Cada término del dominio usa la forma del glosario de la especificación; sinónimos sueltos son hallazgo |
| Valores repetidos | Cifras que viven en varios lugares coinciden: tasas de impuestos, plazos, número de intentos, tiempos de RNF, porcentajes, tamaños de pantalla |
| Calendario | Sprint de cada RF = fila del calendario = hitos = notas de riesgo = `plan.md`/`research.md` de cada spec |
| Matriz de trazabilidad | Cada CU tiene requisitos, diagrama y prototipo; cada requisito "M" está en algún CU |
| Comandos y reglas | Los comandos de verificación, tipos de rama, canal de avisos y reglas de commits coinciden entre `CLAUDE.md`, el plan, la constitución, agentes y skills |
| Diseño vs. especificación | Tablas, eventos, permisos y estados del diseño y de los diagramas coinciden con los RF/RN y con las especificaciones aprobadas |
| Specs | `spec.md`, `plan.md`, `tasks.md`, `data-model.md` y `contracts/` de cada carpeta coinciden entre sí y con `docs/` (rutas, nombres de campos, sprints) |
| Versiones | Cada documento cambiado tiene versión y fecha nuevas y su entrada en `CHANGELOG.md`; el índice lista lo que existe |
| Agentes y skills | Cada skill citada en un agente existe; las tablas de agentes de `CLAUDE.md`, el plan y el índice cuentan lo mismo |

En scripts de PowerShell, usa variables explícitas en bucles anidados (no `$_` dentro de `Where-Object` anidado).

## 3. Revisión de contenido
Lee las secciones donde se cruzan los temas (seguridad ↔ casos de uso, offline ↔ calendario, flujos de un módulo ↔ los que dependen de él) y busca contradicciones de fondo: algo prometido en un sprint que depende de otro posterior, reglas que se anulan, un diseño que no cumple un RNF.

## 4. Informe
| # | Hallazgo | Documentos y sección | Tipo (ID, término, valor, calendario, diseño, comando, versión) | Severidad (crítica, alta, media, baja) | Corrección propuesta | ¿Decide una persona? |
|---|---|---|---|---|---|---|

- Crítica: contradice una especificación aprobada, la constitución o una regla legal.
- Si la corrección cambia comportamiento o una decisión de negocio, márcala "decide una persona" y no la apliques sin aprobación.

## 5. Normalizar
1. Rama `chore/<tema>` desde la rama principal (o sobre la rama abierta que corrige, avisando). En `specs/<carpeta>` trabaja en la rama de esa historia.
2. Un commit por tipo de inconsistencia (`docs: ...`, `docs(spec): ...`, `docs(design): ...`, `chore(skills): ...`), con el porqué en el cuerpo.
3. Regenera la imagen de cada diagrama tocado con el comando del `CLAUDE.md`.
4. Sube versión y fecha de cada documento cambiado y agrega la línea en `CHANGELOG.md` (sección "Cambiado").
5. Repite las revisiones mecánicas del paso 2 para confirmar que no quedan restos.
6. Avisa por el canal del proyecto (si el `CLAUDE.md` define uno) con el número de hallazgos, ramas y decisiones pendientes. No fusiones a la rama principal.
