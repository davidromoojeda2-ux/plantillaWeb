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

## Precisión (fase 2, 2026-12-09)
- Implementación: `Infrastructure/Persistence/Outbox.cs` (`MongoOutbox`, `OutboxDispatcherService`) y `Application/Common/DomainEventing.cs` (puerto, manejadores, nombres de evento y despachador).
- Hasta la fase 5 el despachador corre en la web (`AddOutboxDispatcher()` en `Program.cs`); al llegar el worker se mueve allí y la web deja de registrarlo. Reclamar con `findOneAndUpdate` y `LockedUntil` lo hace seguro con varias réplicas.
- Nombre estable derivado del tipo: `ArticleSentToReview` → `article.sent-to-review`. Un tipo desconocido se registra en el log y se marca como procesado para no bloquear la cola.
- Un fallo suma un intento y aplaza el siguiente 30 s × intentos; a los 5 intentos el evento se queda sin procesar con `LastError` para revisarlo. Los procesados se borran a los 7 días (índice TTL).
- Limitación aceptada: guardar la entidad y sus eventos no es atómico (no hay transacción). Si el proceso cae entre ambos, se pierde el aviso, no el cambio; los manejadores actuales (tiempo real del admin e invalidación del menú) toleran esa pérdida.
- Los *change streams* para el admin quedan para cuando el despacho salga de la web.
