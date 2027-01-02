# unautonomo.com, reglas para agentes

Portal de divulgación en español de España sobre energía solar, baterías y autoconsumo, monetizado con
Google AdSense. Monolito .NET 10 (sitio público MVC + Razor, admin con MVC y Blazor, worker de
automatización con IA) sobre MongoDB Atlas y Cloudflare R2. Fase actual: **refactorización por fases**
según el plan validado; la fase 0 crea la red de seguridad.

## Documentos que mandan
- `docs/plan-refactorizacion-proyecto-actual.md`: plan validado (arquitectura objetivo, patrones, vistas, admin, worker, publicidad, MCP, fases y decisiones D1–D6).
- `docs/plan-futuro-cms-api.md`: plan **aplazado** del CMS como API multi-sitio. No se implementa nada de él sin que se retome.
- `docs/adr/`: decisiones de arquitectura (ADR-001 a ADR-009).
- `openspec/changes/<id>/`: cambio en curso (propuesta, diseño, especificaciones, tareas). `openspec/specs/`: especificaciones vigentes.
- `docs/operacion/`: base de datos de desarrollo, despliegue sin corte, worker, servidor MCP, usuarios del admin, autores, historial de versiones, redirecciones, publicidad y scripts, cabeceras de seguridad, editor de bloques, biblioteca de medios, panel SEO, y monitor de disponibilidad.
- `FLUJO_TRABAJO_DESPLIEGUE.md` y `GUIA_COMANDOS.md`: flujo de ramas, PR y despliegue.

## Estructura y nombres
- `Domain/` (dominio), `Application/` (casos de uso y puertos), `Infrastructure/` (MongoDB, R2/S3, IA, Serper, imágenes), `paginaWeb/` (sitio público, área `Admin`, componentes Blazor, worker embebido). Renombrados en la fase 1 desde `Domine/` y `Aplication/` (decisión D1).
- Pruebas en `tests/`: unitarias por área, `Web.IntegrationTests` (aplicación completa con MongoDB efímero e instantáneas HTML en `Instantaneas/`) y `Architecture.Tests` (reglas de dependencia con línea base).
- Estilos con Tailwind v4 en `paginaWeb/Styles` (se compilan con `pnpm` antes de `Build`).
- Desplegables: siempre un `<select>` nativo. `paginaWeb/Styles/components/select.css` les da a todos el mismo menú, en el sitio y en el admin; no se crean menús a medida ni se cambia su aspecto en cada vista (solo tamaño y borde del campo). El fondo del campo debe ser opaco: la flecha lo hereda.
- Scripts nuevos en TypeScript en `paginaWeb/Scripts/<página>/main.ts`; salen a `wwwroot/js/dist`, que no va al repositorio. `SkipTailwind=true` también los omite. En las vistas públicas, todo `<script>` que se ejecute lleva `nonce="@ViewData.Site().Ads.Nonce"`; sin él, la CSP activa lo bloquea.
- Solución: `paginaWeb.slnx`.

## Agentes y skills (`.claude/agents/`, `.claude/skills/`)
Copia adaptada del kit en `D:\claude-kit-unautonomo` (rama `unautonomo`). **El original `D:\claude-kit` no se modifica.**

| Necesidad | Agente | Skills |
|---|---|---|
| Requisitos y coherencia entre documentos | `analista-requisitos` | `levantar-requisitos`, `revisar-consistencia`, `dominio` |
| Arquitectura, decisión técnica, módulo nuevo | `arquitecto` | `disenar-arquitectura`, `adr`, `dominio` |
| Modelo de dominio, datos, eventos y estados | `disenador-sistema` | `modelar-sistema`, `dominio` |
| Cambio de OpenSpec con escenarios | `spec-writer` | `dominio` y las skills `openspec-*` de `.agents/skills/` |
| Dominio, casos de uso, persistencia, rutas | `backend-implementer` | `nuevo-modulo`, `nuevo-caso-uso`, `endpoint` |
| Vistas públicas, pantallas del admin, estilos | `razor-blazor-implementer` | `pantalla-crud`, `frontend-design`, `webapp-testing` |
| Pruebas y fallos | `qa-engineer` | `webapp-testing` |
| Revisión de código | `reviewer` | `dominio` |
| Revisión de seguridad | `security-reviewer` | `dominio` |
| Docker, CI, Dokploy | `devops-agent` | `dominio` |
| Prototipos | `ux-designer` | `frontend-design`, `webapp-testing` |

Un cambio de punta a punta: `/historia <id-del-cambio>`. Las skills de OpenSpec (`openspec-propose`, `openspec-apply-change`, `openspec-archive-change`…) siguen en `.agents/skills/` y `.opencode/`; no se duplican.

## Reglas que no se negocian
- **Nunca uses la base de datos de producción fuera de producción.** El guardián de entorno lo impide al arrancar; no lo desactives ni uses `MongoDB:ClaimAsDevelopment` sobre una base que no sea una copia tuya.
- **No cambies el HTML público, las URL, canonical, JSON-LD, Consent Mode, GTM, AdSense ni `ads.txt` sin que lo diga el cambio de OpenSpec.** Las instantáneas HTML lo vigilan; un cambio intencionado se acepta y se explica en el PR.
- Dominio sin MongoDB ni ASP.NET; aplicación sin infraestructura; controladores, componentes y herramientas MCP solo llaman a casos de uso; vistas sin `@inject` de servicios.
- No se añaden entradas a la línea base de `tests/Architecture.Tests` (salvo con un ADR); cada fase la reduce.
- Scripts de terceros solo de dominios permitidos de Google y sin HTML libre (sección 7 del plan).
- Contenido generado con IA: nunca se publica sin revisión humana.
- Secretos fuera del repositorio (secretos de usuario en local; GitHub Secrets y Dokploy en producción).

## Ramas, commits y CI/CD
- `main` despliega producción (GitHub Actions → GHCR → webhook de Dokploy). Nada llega a `main` sin PR aprobado por una persona.
- Se trabaja en el worktree `proyecto-en-desarrollo` o en ramas `feature/...` (ver `FLUJO_TRABAJO_DESPLIEGUE.md`). Antes de empezar y antes de cada PR: `python tools/git/revisar_paralelo.py`.
- Un agente por conjunto de archivos. No uses `git stash` (los worktrees comparten la pila): guarda con un commit en tu rama.
- Commits atómicos con Conventional Commits en español (`feat(articulos): ...`, `refactor(web): ...`). Los renombrados mecánicos van en su propio commit.
- CI/CD: máximo dos intentos; si el segundo falla, detente y deja el diagnóstico. Nunca desactives pruebas para que pase.
- Canal de avisos: ninguno; el estado se deja en el resumen final.

## Definición de terminado
- Tareas del cambio de OpenSpec marcadas y especificaciones al día.
- `dotnet build paginaWeb.slnx -c Release -p:SkipTailwind=true` sin errores y `dotnet test paginaWeb.slnx -c Release` en verde (unitarias, integración, instantáneas y arquitectura).
- Si cambian estilos: `pnpm run build:css` en `paginaWeb/`.
- Si cambian scripts de `paginaWeb/Scripts`: `pnpm run check:js` y `pnpm run test:js` en `paginaWeb/`.
- Documentación, ADR y plan actualizados cuando cambia el comportamiento o el diseño.

## Entorno local
- Windows 10, PowerShell y Git Bash; .NET SDK 10, Node 22 con pnpm, Python 3.12, Docker Desktop (para MongoDB local).
- MongoDB de desarrollo: `docker compose -f docker-compose.dev.yml up -d` y la guía `docs/operacion/base-de-datos-desarrollo.md`.
- Secretos de usuario de `paginaWeb` (sin valores aquí): `MongoDB:*` (solo si usas una base de desarrollo remota), `Storage:Provider`, `CloudflareR2:*`, `LocalStorage:*`.
- Si `dotnet watch` está en marcha, compila y prueba en `Release` para no chocar con los archivos bloqueados de `Debug`.
- Las pruebas de integración descargan `mongod` la primera vez (EphemeralMongo) en `%LOCALAPPDATA%\ephemeral-mongo`; en Windows usan MongoDB 7 porque los binarios de MongoDB 8 no arrancan en Windows 10.
