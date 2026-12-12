## ADDED Requirements

### Requirement: Configuración de publicidad
El sistema SHALL permitir solo a administradores cambiar la publicidad y las etiquetas de Google desde el panel, SHALL validar cada dato antes de guardarlo y SHALL conservar las 50 últimas versiones con quién y cuándo.

#### Scenario: Sin configuración guardada
- **WHEN** se despliega esta versión y nadie ha guardado nada
- **THEN** el `<head>` y `ads.txt` son idénticos a los anteriores

#### Scenario: Identificador no válido
- **WHEN** se guarda un editor de AdSense que no es `pub-` y 16 dígitos
- **THEN** no se guarda y el error dice qué dato corregir

#### Scenario: Dos personas a la vez
- **WHEN** alguien guarda sobre una versión que ya no es la vigente
- **THEN** recibe un conflicto y no pisa el cambio anterior

#### Scenario: Otro rol
- **WHEN** una persona con rol Editor intenta abrir o guardar la publicidad
- **THEN** se le deniega

### Requirement: Interruptor de emergencia
El sistema SHALL poder apagar toda la publicidad con una sola acción, sin tocar el resto de la configuración.

#### Scenario: Apagar
- **WHEN** un administrador apaga la publicidad
- **THEN** las páginas dejan de incluir el script de AdSense, las unidades y los scripts de publicidad, y siguen `ads.txt`, la analítica y el consentimiento

#### Scenario: Guardar con la publicidad apagada
- **WHEN** se guarda el formulario con la publicidad apagada
- **THEN** sigue apagada

### Requirement: Unidades de anuncio
El sistema SHALL pintar cada unidad activa en su ubicación, con el espacio reservado y la etiqueta «Publicidad».

#### Scenario: Tras un párrafo
- **WHEN** una unidad va tras el párrafo 3 y el artículo tiene más contenido después
- **THEN** aparece entre ese párrafo y el bloque siguiente

#### Scenario: Artículo corto
- **WHEN** el artículo no llega a ese párrafo o acaba en él
- **THEN** esa unidad no se pinta

#### Scenario: Mismo sitio
- **WHEN** dos unidades activas coinciden en ubicación y dispositivo
- **THEN** no se guarda

### Requirement: ads.txt
El sistema SHALL generar `ads.txt` con la línea del editor de AdSense y las líneas adicionales validadas, y SHALL responder aunque la base de datos no esté disponible.

#### Scenario: Línea no válida
- **WHEN** se añade una línea sin dominio, cuenta o relación `DIRECT` o `RESELLER`
- **THEN** no se guarda y el error dice qué línea es

### Requirement: Scripts y consentimiento
El sistema SHALL admitir scripts adicionales solo como URL `https` de un dominio permitido de Google, SHALL cargarlos según su categoría de consentimiento y SHALL denegar por defecto la publicidad y la analítica en el EEE, Reino Unido y Suiza.

#### Scenario: Dominio no permitido
- **WHEN** se añade un script de otro dominio, sin `https` o con HTML
- **THEN** no se guarda

#### Scenario: Regiones obligatorias
- **WHEN** se cambian las regiones con consentimiento previo
- **THEN** solo se pueden añadir; las del EEE, Reino Unido y Suiza se mantienen

### Requirement: Content-Security-Policy
El sistema SHALL poder enviar en las páginas públicas una CSP con un nonce distinto en cada respuesta, también cuando la página sale de la caché.

#### Scenario: Página en caché
- **WHEN** dos visitas reciben la misma página de la caché con la CSP activa
- **THEN** cada una tiene su propio nonce, igual en la cabecera y en los scripts

#### Scenario: Modo inicial
- **WHEN** la CSP está desactivada
- **THEN** no se envía la cabecera y el HTML no lleva nonce
