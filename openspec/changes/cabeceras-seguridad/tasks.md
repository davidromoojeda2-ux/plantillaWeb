## 1. Cabeceras

- [x] 1.1 Pruebas de integración en `CabecerasDeSeguridadTests`: páginas, archivos, 404, 500, redirección, caché, panel y HSTS.
- [x] 1.2 `SecurityHeaders` y su registro en `Program.cs`.
- [x] 1.3 Ajustar en `AdvertisingTests` lo que se espera con la CSP desactivada y en el panel.

## 2. Documentación y verificación

- [x] 2.1 `docs/operacion/cabeceras-seguridad.md` y referencias.
- [x] 2.2 Navegador en local, con datos de prueba: sitio público con la CSP activa, pantallas del panel y marco desde otro origen.
- [x] 2.3 `dotnet build` y `dotnet test` de la solución en verde (2427 pruebas; las instantáneas HTML no cambian).

## 3. Tras el despliegue (personas)

- [ ] 3.1 Comprobar las cabeceras en producción y subir HSTS por fases.
- [ ] 3.2 Pasar la CSP pública a «Solo informe» y, sin avisos, a «Activa».
- [ ] 3.3 Aplicar la política del panel cuando no avise con imágenes de R2 y el trabajo diario.
