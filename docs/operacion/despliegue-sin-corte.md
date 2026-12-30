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

Deja también el admin abierto durante el despliegue. Al terminar, recarga: debes seguir dentro sin
volver a iniciar sesión (salvo en el primer despliegue con el ADR-015).

### Volumen de imágenes y documentos

Con `start-first` conviven dos contenedores unos segundos. Si las imágenes o los documentos se
guardan en disco (`Storage:Provider=Local`), los dos deben montar el mismo volumen. Con R2 no
hay nada que hacer.

### Sesión del admin y formularios abiertos

La cookie de sesión del admin, los tokens antifalsificación de los formularios y el estado de Blazor
van cifrados con las claves de Data Protection de ASP.NET Core. Esas claves están en la colección
`data_protection_keys` de MongoDB (ADR-015). Los dos contenedores de un despliegue usan las mismas
claves, así que desplegar no cierra la sesión ni invalida un formulario abierto. No hace falta ningún
volumen.

Lo que sigue pasando al desplegar: el circuito de Blazor vive en la memoria del contenedor anterior.
Cuando este se detiene, la pantalla del admin pide recargar, y al recargar la sesión sigue abierta. Lo
que no se haya guardado lo conserva la copia local del editor.

El primer despliegue con este cambio todavía cierra la sesión una vez, porque el contenedor anterior
tiene sus propias claves. Hazlo cuando nadie esté editando.

No borres ni edites a mano la colección `data_protection_keys`: se cerrarían todas las sesiones.

#### Certificado de las claves (una vez, antes de desplegar)

En producción las claves se guardan cifradas con un certificado propio, y **sin él la aplicación no
arranca**: con las claves en claro, quien pueda leer la base (una copia, un usuario de solo lectura)
podría falsificar una sesión del admin. Si falta, el contenedor nuevo se detiene, Swarm mantiene el
anterior y el despliegue falla. Configúralo antes de desplegar el ADR-015.

1. En tu equipo, en PowerShell, crea el certificado, expórtalo con una contraseña, copia su base64 al
   portapapeles y retira del almacén de Windows el certificado y su clave privada:

   ```powershell
   $cert = New-SelfSignedCertificate -Subject "CN=unautonomo.com Data Protection" -KeyAlgorithm RSA -KeyLength 3072 -KeyExportPolicy Exportable -KeyUsage KeyEncipherment -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddYears(30)
   Export-PfxCertificate -Cert $cert -FilePath "$HOME\data-protection.pfx" -Password (Read-Host "Contraseña del PFX" -AsSecureString) -CryptoAlgorithmOption AES256_SHA256
   [Convert]::ToBase64String([IO.File]::ReadAllBytes("$HOME\data-protection.pfx")) | Set-Clipboard
   Remove-Item $cert.PSPath -DeleteKey
   ```

2. En Dokploy, en la pestaña **Environment** de la aplicación web, añade estas dos variables y guarda:

   ```env
   DataProtection__Certificate=<el base64 copiado>
   DataProtection__CertificatePassword=<la contraseña del PFX>
   ```

   Después, vacía el portapapeles (`Set-Clipboard -Value $null`) y, si usas el historial del
   portapapeles de Windows (Win+V), borra también la entrada.
3. Guarda `data-protection.pfx` y su contraseña en tu gestor de contraseñas y borra el archivo del
   equipo. No va al repositorio.
4. Despliega y comprueba en Dokploy que el contenedor nuevo pasa a `healthy`.

Si falta el certificado, el base64 o la contraseña no son válidos, o el PFX no lleva la clave privada,
el contenedor nuevo no arranca y su registro dice por qué. Corrige las variables y vuelve a desplegar.

Solo para salir de un apuro (por ejemplo, el certificado se perdió y hay que desplegar ya),
`DataProtection__AllowPlainKeys=true` deja arrancar sin certificado: las claves nuevas se guardan en
claro y el registro lo avisa en cada arranque. Quítala en cuanto vuelva a haber certificado. Mientras
esté puesta y sin certificado, se cargan otra vez las claves que se hubieran guardado en claro.

Cambiar el certificado no tira el sitio: la aplicación deja de usar las claves que ya no puede
descifrar (con certificado, también las que se guardaron en claro), crea una nueva y todas las sesiones
se cierran una vez.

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
