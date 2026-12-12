# ADR-009 Base de datos de desarrollo separada y guardián de entorno

| Estado | Aceptada (decisión D6) |
|---|---|
| Fecha | 2026-12-09 |
| Referencias | Plan actual, sección 9; `docs/operacion/base-de-datos-desarrollo.md` |

## Contexto
El entorno local apuntaba a la base de producción, y al arrancar la aplicación crea índices, migra y siembra datos: un error en local modifica contenido real.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Marca de entorno en la base + bloqueo al arrancar | No expone nombres de servidores; funciona con cualquier clúster | Hay que reclamar una copia restaurada una vez | Bajo |
| Lista de servidores de producción en configuración | Simple | Nombres de servidores en el repositorio; falla al cambiar de clúster | Medio |
| Solo documentarlo | Nada que programar | Depende de que nadie se equivoque | Alto |

## Decisión
Colección `_environment` con la marca `production` o `development`. Producción marca su base al arrancar; fuera de producción se bloquea el arranque, sin escribir, si la base es de producción o tiene datos sin marca (salvo `MongoDB:ClaimAsDevelopment=true` sobre una base sin marca). MongoDB local con `docker-compose.dev.yml`; pruebas con MongoDB efímero.

## Consecuencias
- Tras desplegar, el entorno local no arranca contra producción: cada persona configura su base de desarrollo.
- Recomendado también `Storage:Provider=Local` en desarrollo para no escribir en el bucket R2 de producción.
