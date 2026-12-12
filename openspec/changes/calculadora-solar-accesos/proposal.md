# Proposal

## Why

La fase 6 (D8) dejó fuera los paneles, la tarjeta y el enlace de la calculadora de la maqueta porque la página no existía. `calculadora-solar-pagina` la creó, pero solo la enlazó desde el menú. Quien lee la portada, una categoría o un artículo no la encuentra.

## What Changes

**Cambia a propósito el HTML público, solo con la calculadora disponible.** Apagada, ninguna página ni instantánea cambia.

| Sitio | Acceso | Maqueta |
|---|---|---|
| Portada | Panel blanco junto a «Más leídos» | `Portada`, `MovilPortada` |
| Categoría | El mismo panel, en la primera página | `Categoria`, `MovilCategoria` |
| Artículo | Tarjeta amarilla: bajo el índice en escritorio, al final del texto en móvil | `Articulo`, `MovilArticulo` |
| Pie | Retirado el 12 de diciembre de 2026: el pie nuevo de `filtros-listados-y-pie` no repite el menú, que ya la enlaza | — |

**Diferencia con la maqueta**: el panel prometía «Capacidad de batería recomendada» y los años para amortizar la batería. La calculadora no recomienda capacidad (usa una batería fija) y da la amortización de la instalación completa. El texto dice lo que sí se obtiene.

No cambian las URL, canonical, JSON-LD, Consent Mode, GTM, AdSense ni `ads.txt`.

## Capabilities

### New Capabilities

- `solar-calculator-entry-points`: accesos a la calculadora desde las demás páginas públicas.

## Impact

- **Fuera de alcance**: el bloque «calculadora» para insertar en el texto (entrega 4) y lo que `fase-6-diseno-publico` (D8) descartó por otros motivos: «En resumen» y el selector «Ordenar».
- **Archivos nuevos**: `paginaWeb/Views/Shared/Partials/{_CalculatorPanel,_CalculatorCard}.cshtml`.
- **Archivos modificados**: `paginaWeb/PublicSite/SiteRequestContext.cs`, `paginaWeb/Views/Home/{Index,Articulo}.cshtml`, `paginaWeb/Views/Category/Categoria.cshtml`, `paginaWeb/Views/Shared/Components/SiteFooter/Default.cshtml`, `paginaWeb/Styles/components/public-pages.css`, `paginaWeb/wwwroot/css/tailwind.css`, `tests/Web.IntegrationTests/SolarCalculatorTests.cs`, la instantánea `calculadora-solar` (enlace del pie) y los documentos de la calculadora.
