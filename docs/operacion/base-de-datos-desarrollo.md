# Base de datos de desarrollo

El entorno local **no puede usar la base de datos de producción**. Al arrancar, la aplicación crea
índices, aplica migraciones y siembra datos; contra producción, un error en local modificaría
contenido real. Esta guía explica cómo trabajar con una base propia.

## Cómo funciona la protección

Cada base de datos guarda su entorno en la colección `_environment`. La comprobación se hace al
arrancar, **antes de escribir nada** (`DatabaseEnvironmentGuard`, llamado desde `Program.cs`).

| Entorno de la aplicación | Estado de la base | Resultado |
|---|---|---|
| `Production` | Cualquiera | La marca como `production` y arranca |
| Otro (`Development`, `Testing`…) | Marcada `development` | Arranca |
| Otro | Vacía | La marca como `development` y arranca |
| Otro | Marcada `production` | **No arranca** y no escribe nada |
| Otro | Sin marca y con datos | **No arranca** y no escribe nada (podría ser producción) |
| Otro | Sin marca y con datos + `MongoDB:ClaimAsDevelopment=true` | La marca como `development` y arranca |

La base de producción queda marcada en su primer arranque con esta versión. Hasta entonces la
protege la regla «sin marca y con datos».

## Puesta en marcha con MongoDB local (recomendado)

1. Abre Docker Desktop y levanta MongoDB (solo escucha en `127.0.0.1:27017`):

   ```powershell
   docker compose -f docker-compose.dev.yml up -d
   ```

2. Quita de los secretos de usuario la conexión a producción. Así se aplica
   `appsettings.Development.json`, que apunta a `mongodb://localhost:27017` y a la base
   `portal_noticias_dev`:

   ```powershell
   dotnet user-secrets remove "MongoDB:ConnectionString" --project paginaWeb
   ```

   ```powershell
   dotnet user-secrets remove "MongoDB:DatabaseName" --project paginaWeb
   ```

3. Arranca la aplicación como siempre. En el primer arranque la base está vacía: se crean los
   índices y el usuario administrador inicial (`MongoDbIndexer.EnsureSeedDataAsync`) y la base se
   marca como `development`.

4. Recomendado: guarda las imágenes y documentos en disco en vez de en el bucket R2 de producción:

   ```powershell
   dotnet user-secrets set "Storage:Provider" "Local" --project paginaWeb
   ```

## Alternativa: base de desarrollo en Atlas

Crea en Atlas una base o un clúster solo para desarrollo, con un usuario distinto del de
producción, y guarda su cadena en los secretos de usuario:

```powershell
dotnet user-secrets set "MongoDB:ConnectionString" "<cadena de la base de desarrollo>" --project paginaWeb
```

## Copiar datos de producción (opcional)

Útil para probar con contenido real. Solo **lee** de producción. La copia contiene datos personales
(comentarios, visitantes) y los hashes de las contraseñas del admin: guárdala solo en tu equipo y
bórrala cuando no la necesites.

1. Exporta sin la colección de marca ni las claves de la sesión del admin (necesitas las MongoDB
   Database Tools). Las claves de producción no sirven en tu equipo y no deben salir del servidor
   (ADR-015):

   ```powershell
   mongodump --uri "<cadena de producción>" --db portal_noticias --excludeCollection=_environment --excludeCollection=data_protection_keys --archive=prod.archive
   ```

2. Restaura en la base local con el nombre de desarrollo:

   ```powershell
   mongorestore --uri "mongodb://localhost:27017" --nsFrom "portal_noticias.*" --nsTo "portal_noticias_dev.*" --archive=prod.archive
   ```

3. Arranca **una vez** reclamando la copia como desarrollo (la base tiene datos y no tiene marca):

   ```powershell
   $env:MongoDB__ClaimAsDevelopment = "true"; dotnet run --project paginaWeb
   ```

   A partir de ahí la base ya está marcada y no hace falta repetirlo. Borra la variable al terminar:

   ```powershell
   Remove-Item Env:MongoDB__ClaimAsDevelopment
   ```

`ClaimAsDevelopment` no tiene efecto sobre una base marcada como producción.

## Pruebas

Las pruebas de integración (`tests/Web.IntegrationTests`) arrancan su propio MongoDB efímero; no
necesitan Docker ni ninguna de estas configuraciones.

## Mensajes de error al arrancar

| Mensaje | Qué hacer |
|---|---|
| «…está marcada como PRODUCCIÓN…» | Estás apuntando a producción. Sigue los pasos de «Puesta en marcha». |
| «…contiene datos y no está marcada…» | Si es producción, igual que arriba. Si es una copia tuya, arranca una vez con `ClaimAsDevelopment`. |
| «…marca de entorno desconocida…» | Revisa el documento `environment` de la colección `_environment`. |
