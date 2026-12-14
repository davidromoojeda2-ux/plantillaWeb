## 1. Aviso propio comentado

- [x] 1.1 `_Layout.cshtml`: comentar `_CookieConsent` y `site-preferences.js` (D1).
- [x] 1.2 `tailwind.css`: comentar el `@import` de `site-preferences.css` y regenerar la hoja (D1).
- [x] 1.3 `site-preferences.test.ts` sobre `fixtures/portada-con-aviso-cookies.html` (D5).

## 2. Consent Mode y scripts

- [x] 2.1 `_ConsentTags.cshtml`: analítica concedida fuera de las regiones y sin leer la elección del aviso propio (D2).
- [x] 2.2 `_CustomScripts.cshtml`: los de analítica se cargan directamente (D3).

## 3. «Configurar cookies»

- [x] 3.1 `Scripts/consentimiento/main.ts` con sus pruebas (D4).
- [x] 3.2 Cargarlo en `_Layout.cshtml` y cambiar los enlaces del pie, la política de cookies y el aviso de publicidad.

## 4. Textos y documentación

- [x] 4.1 Política de cookies y apartado de cookies de la política de privacidad en `InstitutionalPagesSeed`.
- [x] 4.2 `docs/operacion/publicidad.md`: consentimiento solo con Google, casillas que activar en AdSense y riesgos.
- [x] 4.3 ADR-014 y nota en el plan de refactorización (sección 7).

## 5. Verificación

- [x] 5.1 `pnpm run build:css`, `pnpm run check:js` y `pnpm run test:js` en `paginaWeb/`.
- [x] 5.2 `dotnet build paginaWeb.slnx -c Release -p:SkipTailwind=true` y `dotnet test paginaWeb.slnx -c Release`
  en verde (1942 pruebas; 310 de JavaScript). Instantáneas revisadas: en las diez páginas desaparecen el aviso, la
  lectura de `localStorage` y `site-preferences.js`, y entran la analítica concedida fuera de las regiones, el enlace
  oculto del pie y `js/dist/consentimiento/main.js`; en las dos páginas legales cambia además el texto.
  `SolarCalculatorTests` comprueba ahora que la portada no carga el script de la calculadora, en vez de ninguno de `js/dist`.
- [ ] 5.3 Antes de desplegar: mensaje europeo publicado en AdSense con el modo de consentimiento para publicidad
  y analítica, y la política de cookies de producción actualizada en el admin.
