# ADR-003 Eventos de dominio con outbox en MongoDB

| Estado | Aceptada |
|---|---|
| Fecha | 2026-12-09 |
| Referencias | Plan actual, secciones 3 y 6 |

## Contexto
`CmsChangeBus` es un bus en memoria: si el proceso se reinicia o el trabajo pasa a otro proceso, los eventos se pierden. La invalidación de caché, el sitemap, IndexNow y el tiempo real del admin dependen de ellos.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Outbox en MongoDB despachado por el worker | Sin infraestructura nueva; no se pierden eventos | Latencia de segundos; hay que limpiar la colección | Bajo |
| Broker (RabbitMQ, Redis Streams) | Entrega rápida | Un servicio más que operar | Medio |
| Bus en memoria (como hoy) | Simple | Pierde eventos; no cruza procesos | Alto |

## Decisión
Los eventos se guardan en una colección outbox junto al cambio y el worker los despacha. La web refresca el admin con *change streams* de Atlas.

## Consecuencias
- Los consumidores deben ser idempotentes.
- En el plan futuro, el outbox alimenta los webhooks hacia las webs.
