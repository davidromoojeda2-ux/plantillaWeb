# Datos solares de la calculadora

`generar_produccion.py` descarga de [PVGIS 5.3](https://joint-research-centre.ec.europa.eu/photovoltaic-geographical-information-system-pvgis_en) la producción de 52 localidades en 11 superficies y escribe `Infrastructure/Solar/Data/produccion-solar.json`. La aplicación no llama a PVGIS: solo lee ese archivo.

## Uso

Desde la raíz del repositorio, con Python 3.12 (en Windows, además, `pip install tzdata`):

```bash
python tools/solar/generar_produccion.py
```

- Son 572 combinaciones y tarda alrededor de una hora. Va de cuatro en cuatro, lejos del límite de PVGIS (30 peticiones por segundo).
- Guarda cada superficie en `tools/solar/.cache/`, que git ignora. Si se corta, vuelve a lanzarlo: sigue donde estaba.
- Para rehacer los datos desde cero, borra antes esa carpeta.
- Para probar con pocas localidades: `python tools/solar/generar_produccion.py madrid las-palmas --salida prueba.json`.

Después ejecuta `dotnet test tests/Solar.Tests -c Release`: comprueba cobertura, días, totales de PVGIS, horas locales, tamaño y precisión.

## Cuándo regenerarlos

Cuando PVGIS publique una versión nueva o cambien las localidades o superficies. No hace falta cada año: son medias de muchos años.

## Condiciones de uso

Comprobadas el 10-12-2026 en la [página de condiciones de PVGIS](https://joint-research-centre.ec.europa.eu/photovoltaic-geographical-information-system-pvgis/general-information/usage-conditions-data-protection_en): uso gratuito, también comercial, citando la fuente y sin dar a entender que la Comisión Europea respalda el resultado. **La atribución debe verse donde se muestren los resultados, incluido el PDF.** Va en el campo `fuente.atribucion` del archivo.

Sin comprobar: las condiciones propias de las bases SARAH3 (radiación) y ERA5 (temperatura) que PVGIS usa por debajo.
