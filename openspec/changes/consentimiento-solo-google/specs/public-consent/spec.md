# Spec Delta

## Purpose

Que el sitio público tenga un solo aviso de consentimiento, el mensaje RGPD certificado de Google, y que
retirar el consentimiento siga estando a un clic.

## ADDED Requirements

### Requirement: Un solo aviso de consentimiento

El sitio público MUST NOT pintar el aviso ni el panel de preferencias de cookies propios, ni cargar
`site-preferences.js`. El código del aviso propio MUST quedarse en el repositorio, comentado, sin dejar
rastro en el HTML público.

#### Scenario: Primera visita desde España

- **WHEN** alguien abre la portada por primera vez desde España con el mensaje de Google publicado
- **THEN** solo ve el mensaje de Google, sin el aviso «Tu privacidad, bajo control»

#### Scenario: HTML público

- **WHEN** se pide cualquier página pública
- **THEN** el HTML no contiene `siteNotice`, `sitePreferences`, `site-preferences.js` ni `unautonomo_cookie_consent_v1`

### Requirement: Consent Mode por defecto

El sitio MUST denegar por defecto la publicidad y la analítica en las regiones con consentimiento previo (EEE,
Reino Unido, Suiza y las que se añadan en el admin) y MUST permitir por defecto la publicidad y la analítica
fuera de ellas. Solo el mensaje de Google MUST actualizar el consentimiento.

#### Scenario: Valores por defecto

- **WHEN** se pide cualquier página pública
- **THEN** el primer `consent default` deniega `ad_storage`, `ad_user_data`, `ad_personalization` y
  `analytics_storage` en las regiones con consentimiento previo
- **AND** el segundo `consent default` concede esos cuatro fuera de ellas

#### Scenario: Elección antigua del aviso propio

- **WHEN** quien visita tiene guardada en su navegador una elección del aviso propio
- **THEN** la página no la lee ni cambia el consentimiento por ella

### Requirement: Scripts de analítica del admin

Los scripts de categoría «Analítica» añadidos en `/admin/publicidad` MUST cargarse como los de categoría
«Necesaria», y sus cookies MUST depender de Consent Mode. Los de «Publicidad» MUST seguir esperando al
mensaje de Google.

#### Scenario: Script de analítica activo

- **WHEN** hay un script de analítica activo de `www.googletagmanager.com`
- **THEN** la página lo carga con `<script async src="…">`, sin `type="text/plain"`

### Requirement: Retirar el consentimiento

Los enlaces «Configurar cookies» del pie, de la política de cookies y del aviso de publicidad MUST reabrir el
mensaje de Google. MUST estar ocultos hasta que Google informe de que el RGPD se aplica a quien visita.

#### Scenario: Visita desde la UE

- **WHEN** Google carga su mensaje e informa `gdprApplies: true`
- **THEN** los enlaces «Configurar cookies» se muestran
- **AND** al pulsar uno se abre el mensaje de Google para revisar o retirar el consentimiento, sin cambiar de página

#### Scenario: Visita desde fuera de Europa

- **WHEN** Google no carga su mensaje o informa `gdprApplies: false`
- **THEN** los enlaces «Configurar cookies» siguen ocultos
- **AND** la política de cookies explica cómo borrar o bloquear las cookies desde el navegador
