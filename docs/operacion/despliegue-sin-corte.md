# Despliegue sin corte y monitor de disponibilidad

AdSense llegó a ver el sitio caído durante un despliegue. Con esta configuración el contenedor
anterior sigue atendiendo hasta que el nuevo está sano, y un monitor externo avisa si el sitio cae.

## Endpoints de salud

| URL | Qué comprueba | Uso |
|---|---|---|
| `/health/live` | Que la aplicación atiende peticiones (no consulta MongoDB) | `HEALTHCHECK` de Docker y de Dokploy |
| `/health/ready` | Lo anterior y que MongoDB responde a un `ping` | Monitor externo y *smoke test* del despliegue por SSH |

Responden `200 Healthy` o `503 Unhealthy`, sin detalles internos.

Docker usa `/health/live` a propósito: el arranque ya falla si MongoDB no está disponible, y vigilar
MongoDB desde Docker reiniciaría el contenedor ante un corte breve de Atlas.

## Lo que ya hace la imagen

El `Dockerfile` instala `curl` y declara:

```dockerfile
HEALTHCHECK --interval=15s --timeout=5s --start-period=60s --retries=3 \
    CMD curl -fsS http://localhost:8080/health/live || exit 1
```

## Configuración en Dokploy (una vez)

Fuente: documentación de Dokploy, páginas *Zero Downtime* y *Advanced*.

1. En la aplicación, abre **Advanced → Cluster Settings → Swarm Settings**.
2. En **Health Check** pega (tiempos en nanosegundos, como pide Docker):

   ```json
   {
     "Test": ["CMD", "curl", "-f", "http://localhost:8080/health/live"],
     "Interval": 15000000000,
     "Timeout": 5000000000,
     "StartPeriod": 60000000000,
     "Retries": 3
   }
   ```

3. En **Update Config** pega (arranca el contenedor nuevo antes de parar el viejo y vuelve atrás si
   falla):

   ```json
   {
     "Parallelism": 1,
     "Delay": 10000000000,
     "FailureAction": "rollback",
     "Monitor": 30000000000,
     "Order": "start-first"
   }
   ```

   Dokploy documenta estos campos pero no da valores de ejemplo; son los nombres de la API de
   Docker Swarm (`UpdateConfig`).

4. Guarda y pulsa **Redeploy** (Dokploy indica que los cambios de clúster solo se aplican al
   volver a desplegar).

Dokploy advierte que una configuración de Swarm incorrecta puede afectar a toda la orquestación:
haz el cambio con calma y comprueba el primer despliegue.

### Cómo comprobarlo

Durante un despliegue, abre la portada y recarga varias veces: no debe aparecer ningún error. En
Dokploy, el contenedor nuevo debe pasar a `healthy` antes de que se detenga el anterior.

### Volumen de imágenes y documentos

Con `start-first` conviven dos contenedores unos segundos. Si las imágenes o los documentos se
guardan en disco (`Storage:Provider=Local`), los dos deben montar el mismo volumen. Con R2 no
hay nada que hacer.

## Monitor de disponibilidad (a cargo del usuario)

Crea una cuenta en un servicio de monitorización (por ejemplo UptimeRobot o Better Stack, con plan
gratuito) o instala Uptime Kuma como aplicación en Dokploy, y añade estas comprobaciones cada 1–5
minutos con aviso por correo:

| URL | Esperado |
|---|---|
| `https://unautonomo.com/health/ready` | `200` |
| `https://unautonomo.com/` | `200` |
| `https://unautonomo.com/ads.txt` | `200` y que contenga `pub-6449877021454477` |
| `https://unautonomo.com/robots.txt` | `200` |

Si el monitor avisa durante un despliegue, revisa los registros del contenedor en Dokploy antes de
volver a desplegar.
