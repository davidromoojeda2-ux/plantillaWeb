---
name: dominio
description: Reglas de negocio, glosario y convenciones de unautonomo.com (portal de divulgación sobre energía solar, baterías y autoconsumo en España, monetizado con AdSense) - estados editoriales, contenido generado con IA, SEO y AdSense, privacidad, textos. Úsala antes de diseñar o implementar cualquier cambio, al revisar código de dominio o cuando dudes del significado de un término.
---

# Dominio de unautonomo.com

Fuentes de verdad: `docs/plan-refactorizacion-proyecto-actual.md` (plan validado), `docs/plan-futuro-cms-api.md` (aplazado), `docs/adr/` y `openspec/`. Si esta skill y esos documentos difieren, ganan los documentos: léelos y avisa de la diferencia.

## Antes de escribir código
1. Ubica el cambio de OpenSpec (`openspec/changes/<id>/`) y la fase del plan a la que pertenece.
2. Ubica el módulo dueño (sección 2.2 del plan). Un módulo no usa los repositorios de otro.
3. Cita el cambio de OpenSpec en el PR y nombra las pruebas por la regla que validan.

## Contexto del negocio
- Qué es: portal de divulgación en español de España sobre energía solar, baterías y autoconsumo para hogares y autónomos. Ingresos por Google AdSense.
- Usuarios: visitantes anónimos (sobre todo móvil, llegan desde Google) y editores en el panel `/admin`.
- Hoy es un solo sitio; el multi-sitio está en el plan futuro.

## Tiempo, dinero y formatos
- Instantes en UTC en la base de datos; se muestran en `Europe/Madrid` con formato `es-ES` (`10 de marzo de 2025`).
- Importes en EUR con dos decimales y formato `es-ES` (`1.234,56 €`); en cálculos, `decimal`, nunca `double`. Indica siempre si el importe lleva IVA.

## Entidades y estados
- **Artículo**: hoy `Borrador`, `Programado`, `Publicado`. Objetivo de la fase 2: Borrador → En revisión → Programado → Publicado → Archivado, con transiciones en métodos de la entidad.
- **Artículo generado con IA**: nunca se publica sin pasar por «En revisión» y la aprobación de una persona. Debe citar fuentes y no inventar cifras de ayudas, precios ni normativa.
- **Comentario**: `Pendiente`, `Aprobado`, `Rechazado`. Solo se muestran los aprobados.
- **Categoría**: jerárquica (padre e hijas); slug único.
- **Página informativa**: páginas legales y del pie (`aviso-legal`, `politica-de-privacidad`, `politica-de-cookies`, `terminos-de-uso`).
- **Slug**: minúsculas, sin tildes, separado por guiones. Cambiar el slug de algo publicado exige una redirección 301.

## SEO y AdSense (reglas que no se negocian)
- No cambies URL públicas sin redirección 301. Mantén canonical absoluta, JSON-LD válido y sitemaps coherentes.
- `ads.txt` debe estar siempre disponible y declarar `pub-6449877021454477`.
- Consent Mode v2: valores por defecto antes de GTM; en EEE, Reino Unido y Suiza todo denegado hasta el consentimiento; mensaje RGPD de Google para publicidad.
- Solo scripts de dominios permitidos (Google: AdSense, GTM, Analytics, Funding Choices); sin HTML libre. Detalle en la sección 7 del plan.
- Contenido YMYL (dinero y energía del hogar): autoría visible, fecha de actualización, fuentes y política editorial (E-E-A-T).
- Las instantáneas HTML de `tests/Web.IntegrationTests` protegen todo esto: un cambio en ellas se justifica en el PR.

## Seguridad y privacidad
- Admin con autenticación por cookie; roles objetivo (fase 7): administrador, editor, autor, revisor. Permisos en la capa de aplicación, no en la vista.
- Datos personales: correo e IP de quienes comentan, visitantes y usuarios del admin. RGPD: no los registres en logs ni los copies fuera de la base.
- El entorno local nunca usa la base de producción (guardián de entorno, `docs/operacion/base-de-datos-desarrollo.md`).
- Acciones que se auditan: publicar, despublicar, borrar, cambiar ajustes de publicidad y scripts, ejecutar la automatización, usar claves MCP.
- Amenazas propias para `security-reviewer`: inyección de scripts por el gestor de publicidad, HTML de artículos generado por IA (se sanea), spam en comentarios, claves MCP con demasiado alcance.

## Textos de interfaz
- Español de España, tuteo (`tus preferencias`, `Configura las cookies`), frases cortas y verbos concretos.
- Sin anglicismos innecesarios en la web pública (`publicación`, no `post`).

## Glosario
| Término | Significado |
|---|---|
| Autoconsumo | Producir y consumir tu propia electricidad, normalmente con paneles solares |
| Bloque | Pieza de contenido tipada de un artículo o página (párrafo, título, imagen, tabla…) |
| Automatización | Generación de borradores con IA a partir de temas descubiertos con Serper |
| Guardián de entorno | Comprobación al arrancar que impide usar la base de producción fuera de producción |
| Instantánea | HTML de referencia de una página pública que las pruebas comparan |
| Línea base | Lista de violaciones de arquitectura conocidas que las fases van eliminando |
| YMYL | *Your Money or Your Life*: contenido que puede afectar a la economía del lector; Google lo evalúa con más exigencia |
