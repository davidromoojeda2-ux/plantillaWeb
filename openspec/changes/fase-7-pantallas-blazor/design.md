# Design

- **Alojamiento**: `PantallasController` sirve todas las pantallas con la vista `Pantalla.cshtml`. Admite un enlace de acción en la cabecera («Nuevo artículo»). Los controladores que se quedan solo con formularios o JSON pierden su `Index`.
- **Un componente raíz por pantalla**. Antes, el panel de automatización montaba cuatro raíces y serializaba las corridas enteras en la página.
- **Tiempo real por composición**: `CmsChangeListener` avisa a una pantalla de los cambios de un módulo. Así `AdminScreenBase` (carga, mensajes, confirmación) no tiene que heredar también de `RealtimeComponentBase`.
- **Casos de uso nuevos**:
  - `Application/Automation/AutomationConfiguration.cs`: leer, guardar y pausar. Las claves no salen nunca de la aplicación: la pantalla solo sabe si existen y, en blanco, se conservan.
  - `Application/Categories/CategoryUseCases.cs`: guardar y borrar. Dirección única generada a partir del nombre, dos niveles como máximo e invalidación del menú. Los usa también la ventana de categorías del formulario de artículos.
  - `Application/Dashboard/DashboardQuery.cs`: una consulta. Los comentarios pendientes y los ajustes de comunidad solo se incluyen si el rol puede verlos.
- **Servicios anteriores a ADR-002**: las pantallas los siguen usando a través de sus envoltorios con permisos. `AdminScreenBase` muestra el mensaje de las excepciones de negocio; las técnicas van al log con un mensaje genérico.
- **Recarga automática**: `admin-live-fallback.js` recargaba cualquier página del panel sin conexión en vivo cuando cambiaba algo. Ahora solo recarga las pantallas de `Pantalla.cshtml`; en un formulario MVC se perdía lo escrito.
- **Configuración avanzada** en un `<details>`: ya no recuerda si estaba abierta.
- **Fechas**: todas las pantallas migradas usan `PortalTime`, como el resto de las de Blazor.
