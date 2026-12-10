# Tasks

Rama: `feature/calculadora-solar-motor`, desde `proyecto-en-desarrollo`. Cada tarea de código empieza por su prueba. Orden de verificación rápida: `dotnet test tests/Solar.Tests -c Release`.

## 1. Preparación

- [x] 1.1 Ejecutar `python tools/git/revisar_paralelo.py` y confirmar que ninguna rama toca los archivos compartidos de la propuesta.
- [x] 1.2 Crear `tests/Solar.Tests` y añadirlo a `paginaWeb.slnx`; verificar que `dotnet test paginaWeb.slnx -c Release` lo ejecuta.
- [x] 1.3 Redactar los dos ADR (motor en el dominio con datos incrustados y tres días tipo; parámetros con vigencia y firma) y enlazarlos en `docs/adr/README.md`.

## 2. Dominio

- [x] 2.1 Tipos de entrada, salida y parámetros en `Domain/Solar`; verificar que pasa `Architecture.Tests`.
- [x] 2.2 Consumo anual; verificar los escenarios de «Consumo anual».
- [x] 2.3 Balance horario sin batería; verificar que la energía cuadra con entradas variadas.
- [x] 2.4 Batería con carga final igual a la inicial; verificar los escenarios de «Balance de energía».
- [x] 2.5 Liquidación mensual en `decimal`; verificar 26,00 € y 30,00 € en los dos escenarios de compensación.
- [x] 2.6 Inversión, flujo a 25 años y amortización; verificar los tres escenarios de «Amortización».
- [x] 2.7 Ayudas separadas y con vigencia; verificar el cambio de día del 31 de diciembre.
- [x] 2.8 Elección de tamaño, escenarios y avisos; verificar «Tamaño propuesto», «Tres escenarios» y «Comparación con y sin batería».

## 3. Datos solares

- [x] 3.1 Comprobar las condiciones de reutilización de PVGIS y dejar el enlace en `tools/solar/README.md`. Si no permiten redistribuir, parar y avisar.
- [x] 3.2 Herramienta `tools/solar/generar_produccion.py` con caché ignorada por git, reintentos y reanudación; verificar con Madrid y Las Palmas contra los totales anuales del plan (1.610 y 1.609 kWh/kWp, ±1 %).
- [x] 3.3 Generar `produccion-solar.json` con las 52 localidades; verificar cobertura, días por mes y tamaño inferior a 3 MB con una prueba.
- [x] 3.4 `EmbeddedSolarProductionCatalog`; verificar los escenarios de «Cobertura de los datos solares».

## 4. Parámetros

- [x] 4.1 `parametros-solares.json` con los puntos de partida del plan, sus fuentes y `revisadoPor` vacío.
- [x] 4.2 `EmbeddedSolarParametersSource` con validación; verificar que faltan fuente, unidad o vigencia y la carga falla con el nombre del valor.
- [x] 4.3 Ficha de cifras en `docs/operacion/calculadora-solar.md`: valor, fuente, qué confirmar y dónde, y cómo regenerar los datos. Verificar que aparecen todos los parámetros del JSON.

## 5. Caso de uso

- [x] 5.1 `EstimateSolarSavingsQuery` con validación por campo; verificar «Validación de respuestas».
- [x] 5.2 Redondeo, supuestos, versiones y estado de revisión; verificar 480 € y 7,5 años.
- [x] 5.3 Registro en `AddInfrastructure`; verificar que el contenedor resuelve la consulta y que los registros no contienen las respuestas.

## 6. Precisión y cierre

- [x] 6.1 Simulación hora a hora solo en las pruebas, con las series de Madrid y Bilbao comprimidas; verificar una desviación máxima del 5 %.
- [x] 6.2 Cuatro hogares resueltos aparte con fracciones exactas (`hogares.py`); verificar que coinciden con el motor antes de redondear, con un margen de 0,01 €.
- [x] 6.3 Medir la estimación más costosa (15 kW y comparación); verificar menos de 100 ms en Release y anotar la medida en el ADR.
- [x] 6.4 `dotnet build paginaWeb.slnx -c Release -p:SkipTailwind=true` y `dotnet test paginaWeb.slnx -c Release` en verde, sin cambios en las instantáneas ni en la línea base de arquitectura.
- [x] 6.5 Actualizar el estado en `docs/plan-calculadora-solar.md` y `docs/plan-refactorizacion-proyecto-actual.md`.
