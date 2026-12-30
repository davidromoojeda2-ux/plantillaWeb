# ADR-015 Las claves de Data Protection se guardan en MongoDB, cifradas con un certificado

| Estado | Aceptada |
|---|---|
| Fecha | 2026-12-14 |
| Referencias | `docs/operacion/despliegue-sin-corte.md`; `docs/operacion/base-de-datos-desarrollo.md`; [ADR-009](ADR-009-base-de-datos-desarrollo-separada.md) |

## Contexto
ASP.NET Core cifra con Data Protection la cookie de sesión del admin, los tokens antifalsificación de los
formularios y el estado que Blazor Server deja en el navegador. La solución no configuraba Data Protection,
así que cada contenedor creaba sus propias claves en su disco y las perdía al desaparecer.

El 14/12/2026, el despliegue del PR #39 invalidó la cookie y cerró la sesión de la persona que editaba una
página legal. El circuito de Blazor cayó y no pudo volver a unirse. Solo la copia local del editor salvó el
trabajo. Además, Dokploy despliega con `start-first` (ver `docs/operacion/despliegue-sin-corte.md`): durante
unos segundos atienden dos contenedores con claves distintas, y un formulario que pinta uno y recibe el otro
falla la validación antifalsificación.

Restricciones: un solo VPS con Dokploy (Docker Swarm). MongoDB Atlas ya es obligatorio: sin él la aplicación
no arranca. Los secretos van fuera del repositorio y una sola persona opera el servidor.

## Opciones
Dónde guardar las claves:

| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Colección `data_protection_keys` en MongoDB, tras un `IXmlRepository` propio | Sin volumen ni pasos en Dokploy. La leen los dos contenedores. Entra en las copias de seguridad de Atlas | Quien lea la base lee las claves (se mitiga cifrándolas). Viaja con `mongodump` | Bajo: un adaptador pequeño en `Infrastructure` |
| Volumen de Docker compartido (`PersistKeysToFileSystem`) | Proveedor incluido en ASP.NET Core | Hay que crear y montar el volumen a mano en Dokploy. En Swarm, un volumen local solo existe en su nodo. Se pierde si se borra el volumen | Medio: depende de configuración manual del servidor |
| Bucket de R2, tras un `IXmlRepository` propio | Fuera de la base | Otra dependencia en el arranque, y R2 es opcional (`Storage:Provider=Local`) | Medio |

Cifrado en reposo:

| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Sin cifrar | Nada que configurar | Con una copia, un volcado o un usuario de solo lectura de la base se pueden falsificar sesiones de producción | Alto |
| Certificado X.509 propio (`ProtectKeysWithCertificate`), guardado como secreto en Dokploy | Incluido en ASP.NET Core y funciona en Linux. Las claves de una copia no sirven sin el certificado | Un secreto más. Si se pierde o se cambia, las sesiones se cierran una vez | Bajo |
| DPAPI o Azure Key Vault | Gestión de la clave ajena a la aplicación | DPAPI solo existe en Windows. Key Vault es otro proveedor, de pago | Descartado |

## Decisión
- Las claves se guardan en la colección `data_protection_keys` de MongoDB, con `MongoXmlRepository`
  (`Infrastructure/Security`). `Program` lo registra con `AddSharedDataProtection`.
- El nombre de aplicación es fijo: `SetApplicationName("unautonomo.com")`. Así, las claves no dependen de la
  ruta del contenido.
- En reposo, las claves se cifran con un certificado cuando están configurados `DataProtection:Certificate`
  (PFX en base64) y `DataProtection:CertificatePassword`, que en producción son secretos de Dokploy. En
  producción son obligatorios: si faltan, o el certificado no sirve, el arranque se detiene y Swarm mantiene el
  contenedor anterior. Antes de este cambio, leer la base no bastaba para falsificar una sesión, y sin
  certificado sí bastaría. Para un apuro, `DataProtection:AllowPlainKeys=true` deja arrancar con las claves en
  claro y un aviso en cada arranque. Fuera de producción el certificado es opcional.
- Con certificado no se cargan las claves guardadas en claro. Una clave antigua sigue leyendo cookies, así que,
  si se configura el certificado después del primer despliegue, la clave en claro dejaría falsificar sesiones.
- El volcado de producción para desarrollo excluye `data_protection_keys`.
- Solo la web registra Data Protection. El worker no emite cookies ni formularios.

## Consecuencias
- Un despliegue ya no cierra la sesión del admin ni invalida los formularios abiertos, porque los dos
  contenedores leen las mismas claves.
- El primer despliegue con este cambio todavía cierra la sesión una vez: el contenedor anterior usa claves
  propias.
- El circuito de Blazor sigue en la memoria del contenedor. Al desplegar, la pantalla pide recargar, pero la
  sesión sigue abierta. Conservar el circuito sería otro cambio (el estado persistente de circuitos de .NET 10,
  que también necesita estas claves).
- ASP.NET Core crea una clave nueva cada 90 días y la activa dos días después. Las anteriores se conservan
  para leer cookies antiguas. La colección crece en pocos documentos al año.
- Si se cambia o se pierde el certificado, las claves guardadas quedan ilegibles. La aplicación crea otra y
  todas las sesiones se cierran una vez, sin caída.
- Con la colección vacía, dos contenedores que arrancan a la vez pueden crear una clave cada uno. Solo puede
  pasar la primera vez.
- Quitar el certificado más tarde exige `AllowPlainKeys` y vuelve a cargar las claves que se hubieran guardado
  en claro. Por eso hay que configurarlo antes del primer despliegue y no quitarlo.
- Un despliegue ya no invalida las cookies copiadas, que era un efecto secundario útil. Lo cubre el cambio
  `salir-invalida-copias-de-sesion`: cerrar sesión renueva el sello de seguridad de la cuenta e invalida todas
  las copias de la cookie. Si nadie cierra sesión, una cookie robada vale hasta que caduca (8 horas, que se
  renuevan con el uso).
- Aceptada el 30/12/2026: el certificado está configurado, el PR está fusionado y la persona responsable ha
  confirmado que un despliegue posterior al primero conserva las sesiones.
