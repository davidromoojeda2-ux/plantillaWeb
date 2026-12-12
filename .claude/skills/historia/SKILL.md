---
name: historia
description: Lleva un cambio de OpenSpec de principio a fin - lee openspec/changes/<id>/, verifica que la propuesta esté aprobada, prepara la rama, elige el agente y la skill según el área, implementa con pruebas, revisa y prepara el PR sin fusionarlo. Úsala cuando pidan trabajar un cambio o una fase concreta (por ejemplo /historia fase-1-nucleo-limpio).
argument-hint: <id del cambio de OpenSpec>
disable-model-invocation: true
---

# /historia

Argumento: id del cambio de OpenSpec (`$ARGUMENTS`). La fuente de verdad es `openspec/changes/<id>/`.

## 1. Leer y validar
1. Lee `proposal.md`, `design.md`, `specs/*/spec.md` y `tasks.md`. Deben existir el porqué, el qué, los escenarios `WHEN/THEN` y las tareas.
2. Si no existe el cambio, créalo con el agente `spec-writer` y **detente hasta que una persona apruebe la propuesta**.
3. Si toca demasiado (más de una fase del plan o más de ~400 líneas por tarea), propone dividirlo y detente.

## 2. Preparar
- Trabaja en el worktree del proyecto (`proyecto-en-desarrollo`) o en una rama propia desde él; nunca directamente en `main`.
- Ejecuta `python tools/git/revisar_paralelo.py`; si otra rama ya cambia los mismos archivos, detente y pregunta.
- El entorno local usa la base de desarrollo (`docs/operacion/base-de-datos-desarrollo.md`); si arranca contra producción, el guardián lo detiene.

## 3. Implementar según el área
| Área | Agente | Skill |
|---|---|---|
| Módulo nuevo | `backend-implementer` | `nuevo-modulo` |
| Caso de uso, dominio, persistencia | `backend-implementer` | `nuevo-caso-uso` |
| Ruta o acción HTTP | `backend-implementer` | `endpoint` |
| Vista pública o pantalla del admin | `razor-blazor-implementer` | `pantalla-crud` |
| Docker, CI, Dokploy | `devops-agent` | — |
Marca cada tarea de `tasks.md` al terminarla. Si una tarea obliga a cambiar el comportamiento, actualiza primero la especificación.

## 4. Verificar
- `dotnet build paginaWeb.slnx -c Release -p:SkipTailwind=true` y `dotnet test paginaWeb.slnx -c Release` en verde.
- Si cambió una instantánea HTML, explica por qué en el PR.
- Agente `qa-engineer` para huecos de pruebas; `reviewer` siempre; `security-reviewer` si toca autenticación, permisos, scripts de terceros, CSP o datos personales.

## 5. Commits
- Commits atómicos con Conventional Commits en español: `feat(articulos): ...`, `refactor(web): ...`, `test: ...`, `docs: ...`.
- Un cambio mecánico (renombrados) va en su propio commit, sin otros cambios.

## 6. PR y CI
- PR hacia `main` (despliega producción): cambio de OpenSpec, qué cambió, cómo se probó (comandos y resultados), capturas, riesgos y lo que queda fuera.
- Si el CI falla: un solo intento más. Si vuelve a fallar, detente y deja el diagnóstico. Nada de desactivar pruebas.
- No fusiones: la aprobación es humana.

## 7. Cerrar
- Archiva el cambio en OpenSpec cuando esté desplegado: integra sus especificaciones en `openspec/specs/` y mueve la carpeta a `openspec/changes/archive/`.
