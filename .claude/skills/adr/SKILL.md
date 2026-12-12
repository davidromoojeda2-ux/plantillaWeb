---
name: adr
description: Redacta o actualiza un registro de decisión de arquitectura (ADR) con contexto, opciones comparadas, decisión, consecuencias y estado, y lo enlaza en la tabla de ADRs del diseño. Úsala cuando haya que tomar o documentar una decisión técnica que afecte a más de un módulo, a la seguridad, al contrato o a la infraestructura.
argument-hint: <numero o titulo>
---

# /adr

Rutas por defecto: ADRs en `docs/adr/` y tabla de ADRs en el documento de diseño del sistema. Si el `CLAUDE.md` del proyecto indica otras, usa esas.

## Cuándo hace falta un ADR
- Elegir o cambiar una tecnología, proveedor externo o patrón transversal.
- Agregar un módulo, cambiar reglas de dependencia o el modelo de sincronización.
- Cambios de seguridad (autenticación, permisos, criptografía) o incompatibles en el contrato.

## Pasos
1. Revisa la tabla de ADRs del diseño. Si el ADR ya figura (p. ej. "Pendiente"), usa ese número; si no, el siguiente libre.
2. Crea `docs/adr/ADR-<NNN>-<slug>.md` con esta plantilla:
   ```markdown
   # ADR-NNN <Decisión en una frase>
   | Estado | Propuesta / Aceptada / Reemplazada por ADR-MMM |
   | Fecha | <aaaa-mm-dd> |
   | Requisitos | RF-…, RNF-… |

   ## Contexto
   Qué problema hay, qué restricciones (presupuesto, normativa, conectividad, equipo) y qué pasa si no se decide.

   ## Opciones
   | Opción | A favor | En contra | Costo / riesgo |

   ## Decisión
   Qué se elige y por qué, en pocas líneas.

   ## Consecuencias
   Qué se vuelve más fácil, qué más difícil, qué hay que vigilar y cuándo revisar la decisión.
   ```
3. Compara al menos dos opciones reales, con datos (versiones, precios, límites) verificados en fuentes oficiales cuando aplique.
4. Actualiza la fila en la tabla de ADRs del diseño y, si cambia un diagrama, su fuente y la imagen generada (con el comando que indique el `CLAUDE.md`).
5. Las decisiones de negocio o legales quedan en "Propuesta" con la persona que debe validarlas.
