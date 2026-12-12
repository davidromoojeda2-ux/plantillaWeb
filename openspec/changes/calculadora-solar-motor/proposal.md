# Proposal

## Why

Entrega 1 de `docs/plan-calculadora-solar.md`, pedida por la persona el 10 de diciembre de 2026. La maqueta de la calculadora solar usa cuatro zonas y porcentajes fijos de autoconsumo: no sirve para publicar una estimación de dinero (contenido YMYL). Antes de construir la página hace falta un motor explicable, probado y con datos trazables.

## What Changes

- **Motor de cálculo** en el dominio: consumo, balance horario, batería, compensación mensual de excedentes, inversión y flujo a 25 años.
- **Caso de uso** que valida las respuestas, elige el tamaño más rentable y devuelve tres escenarios (prudente, central y favorable), el desglose mensual y los supuestos usados.
- **Datos solares de PVGIS 5.3** para 52 localidades, generados una vez por una herramienta de desarrollo y guardados en el repositorio. La aplicación no llama a PVGIS.
- **Parámetros con fuente y vigencia** (precios, costes, ayudas y curvas de consumo), marcados como pendientes hasta que una persona los revise.
- **Ayudas fuera del resultado central**, como importe aparte y solo si están vigentes.

Nada de esto es visible: no hay página, ruta, menú ni pantalla.

## Capabilities

### New Capabilities

- `solar-savings-estimate`: estimación de ahorro, inversión y amortización a partir de las respuestas.
- `solar-reference-data`: datos solares y parámetros con fuente, vigencia y revisión humana.

### Modified Capabilities

<!-- Ninguna especificación vigente cubre estos comportamientos. -->

## Impact

- **HTML público, URL, SEO, AdSense y admin**: sin cambios. Ninguna instantánea debe cambiar.
- **MongoDB, R2 y servicios externos**: sin cambios en ejecución. La herramienta de datos llama a PVGIS solo cuando una persona la lanza.
- **Dependencias**: ninguna nueva en la aplicación.
- **Contenedor**: el ensamblado de infraestructura crece unos megabytes por los datos incrustados (máximo fijado: 3 MB).
- **Fuera de alcance**: página, endpoint, TypeScript y SEO (entregas 2a y 2b); PDF (2c); edición de parámetros en el admin (3); bloque de artículos (4); MCP (5); tarifas con precio por horas; 3.0TD y más de 15 kW.
- **Trabajo en paralelo**: `feature/fase-7-autores` toca admin y artículos. Este cambio solo comparte tres archivos: `paginaWeb.slnx`, `Infrastructure/DependencyInjection.cs` y `docs/adr/README.md`.

### Lista cerrada de archivos

**Nuevos**
- `Domain/Solar/**`
- `Application/Solar/**`
- `Infrastructure/Solar/**` (adaptadores, `Data/produccion-solar.json` y `Data/parametros-solares.json`)
- `tools/solar/generar_produccion.py`, `tools/solar/README.md`
- `tests/Solar.Tests/**`
- `docs/operacion/calculadora-solar.md` (ficha de cifras y cómo regenerar los datos)
- Dos ADR en `docs/adr/`, con el siguiente número libre al integrar

**Modificados**
- `Infrastructure/DependencyInjection.cs` e `Infrastructure/Infrastructure.csproj`
- `paginaWeb.slnx`
- `.gitignore` (caché de la herramienta de datos)
- `docs/adr/README.md`, `docs/plan-calculadora-solar.md`, `docs/plan-refactorizacion-proyecto-actual.md`
