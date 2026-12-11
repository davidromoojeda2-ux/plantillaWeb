# ADR-007 Gestor de publicidad y scripts con lista de dominios permitidos y CSP con nonce

| Estado | Aceptada |
|---|---|
| Fecha | 2026-12-09 |
| Referencias | Plan actual, sección 7 |

## Contexto
Se necesita introducir desde el admin el código de AdSense, GTM y scripts de Google autorizados. Hoy están escritos en `_Layout.cshtml` y `ads.txt` es estático. Un campo de HTML libre permitiría inyectar cualquier script.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Campos tipados + URL de dominios permitidos + CSP con nonce | Seguro; validable; auditable | Menos flexible | Bajo |
| Campo de HTML libre | Máxima flexibilidad | Inyección de scripts; rompe la CSP | Alto |
| Mantenerlo en código | Seguro | Cada cambio exige despliegue | Medio |

## Decisión
Configuración tipada (IDs validados de AdSense y GTM, unidades de anuncio, verificaciones, líneas de `ads.txt`, scripts por URL de dominios permitidos); código en línea solo para el administrador principal con hash en la CSP; historial e interruptor de emergencia.

## Consecuencias
- Prueba de instantánea que garantiza el mismo `<head>` y `ads.txt` al migrar.
- La lista de dominios la edita solo el administrador principal.

## Actualización 2026-12-10 (fase 4)
Al implementarla se cierran dos puertas que esta decisión dejaba abiertas:
- **No se admite código en línea**, tampoco para el administrador principal. Nada de lo que se usa lo necesita.
- **La lista de dominios está en el código** (`AdvertisingConfig.ScriptHosts`): ampliarla exige un cambio revisado. Una lista editable se podría abrir con una sesión robada.

La CSP usa un nonce por respuesta, compatible con la caché de salida, y empieza desactivada. Ver `docs/operacion/publicidad.md`.
