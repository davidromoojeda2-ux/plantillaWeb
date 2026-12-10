# Tasks

Rama: `feature/calculadora-solar-pagina`, desde `proyecto-en-desarrollo` con `base-typescript` integrado. Cada tarea de código empieza por su prueba.

## 1. Preparación

- [ ] 1.1 Confirmar que `base-typescript` está integrado y que ninguna rama activa toca los archivos modificados de la propuesta.

## 2. Aplicación

- [ ] 2.1 Opciones y condición de disponibilidad, con la revisión forzada en producción; verificar los cuatro escenarios de «Publicación condicionada» en lo que toca a la aplicación.
- [ ] 2.2 `GetSolarCalculatorPageQuery` con localidades, supuestos, firma, ejemplo y artículos relacionados; verificar que el ejemplo coincide con `EstimateSolarSavingsQuery`.
- [ ] 2.3 Dato del menú en `SiteChromeData`.

## 3. Servidor

- [ ] 3.1 Modelos de entrada y salida y textos de los avisos; verificar con una prueba que todos los códigos de aviso y todas las filas de la tabla de amortización tienen texto.
- [ ] 3.2 `POST /calculadora-solar/estimacion` con errores por campo, límite por IP, tamaño máximo y `no-store`; verificar todos los escenarios de «Punto de cálculo» y que los registros no contienen respuestas.
- [ ] 3.3 `GET /calculadora-solar` con caché de salida y 404 si no está disponible; añadir el controlador a `VistasPublicasTests`.
- [ ] 3.4 Enlace del menú, sitemap, canonical, migas y JSON-LD; verificar que con el interruptor apagado no cambia ninguna instantánea.

## 4. Página

- [ ] 4.1 Vista y parciales con los cinco pasos, método, ejemplo, límites y fuentes, sin JavaScript todavía; verificar que se lee completa con JavaScript desactivado.
- [ ] 4.2 Estilos con los tokens actuales según la maqueta, en escritorio y 390 px; compilar el CSS.

## 5. Interfaz

- [ ] 5.1 `contract.ts` y ejemplo JSON versionado; verificar que cambiar un campo en C# hace fallar una prueba o `check:js`.
- [ ] 5.2 `state`: pasos, vuelta atrás y validación básica.
- [ ] 5.3 `api`: espera, cancelación, tiempo límite, 400, 429 y fallo del servidor.
- [ ] 5.4 `location`: concedido, denegado, agotado, Canarias, Ceuta, Melilla y fuera de España; verificar que ninguna petición lleva coordenadas.
- [ ] 5.5 `charts`: dos SVG con su tabla equivalente.
- [ ] 5.6 Resultado, comparación, «Afinar el cálculo», ayudas y «Copiar resumen».

## 6. Verificación

- [ ] 6.1 Instantánea nueva de la página con la calculadora disponible.
- [ ] 6.2 Navegador real: escritorio, 1.024 y 390 px, solo teclado, sin JavaScript y con el servidor caído; revisión WCAG 2.1 AA con capturas.
- [ ] 6.3 Medir el JavaScript comprimido (menos de 20 KB), los saltos de diseño y la respuesta del punto de cálculo (menos de 100 ms en el servidor).
- [ ] 6.4 Imagen de Docker: la página carga su script con el interruptor encendido en un entorno de prueba.
- [ ] 6.5 `dotnet build` y `dotnet test` de la solución, `check:js` y `test:js` en verde.

## 7. Cierre

- [ ] 7.1 En `docs/operacion/calculadora-solar.md`: cómo encenderla y apagarla, textos para revisar y propuesta para la política de privacidad.
- [ ] 7.2 Actualizar el estado en los dos planes.

## Antes de encenderla en producción

No forman parte del código ni bloquean la integración; las hace una persona:

- Firmar las cifras y revisar los textos de la página.
- Publicar el cambio de la política de privacidad.
- Elegir la categoría de los artículos relacionados.
