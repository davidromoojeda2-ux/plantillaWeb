# Design

## Context

La página ya calcula en el servidor y recibe los textos formateados. El plan fijaba PDFsharp con MigraDoc por su licencia MIT, sin confirmar si el PDF podía ser accesible. Una prueba desechable del 10-12-2026 ha cambiado los dos supuestos.

## Goals / Non-Goals

**Goals**
- Las mismas cifras y frases que la página, para las mismas respuestas.
- Un PDF legible en móvil, impreso en blanco y negro y con lector de pantalla.
- Sin navegador ni servicios externos en el servidor.

**Non-Goals**
- Guardar, enviar o compartir informes.
- Un generador de documentos genérico.

## Decisions

### D1. Biblioteca: PDFsharp 6.2.4, sin MigraDoc

| Opción | Resultado |
|---|---|
| **PDFsharp 6.2.4** (elegida) | MIT. Genera PDF etiquetado. Hay que colocar cada elemento a mano |
| PDFsharp 6.5.0 o posterior | AGPL-3.0 o licencia comercial. Con AGPL habría que ofrecer el código del sitio a sus visitantes |
| MigraDoc 6.2.4 | MIT y maqueta solo, pero falla al pedirle un PDF etiquetado |
| QuestPDF | Maquetación más cómoda. Gratis por debajo de 1 M USD de ingresos anuales; no es de código abierto |

Medido con 6.2.4, dos páginas, gráfico y tabla de 26 filas: unos 6 ms, 72 KB, sin errores con 40 generaciones repartidas en paralelo e igual resultado en la imagen `aspnet:10.0` de Linux.

- **Versión exacta** `[6.2.4]`, con un comentario en el `csproj`: actualizarla cambia la licencia.
- **Vulnerabilidad**: arrastra `System.Security.Cryptography.Pkcs` 8.0.1, con un aviso de gravedad alta. Se fija la 10.0.16, que lo elimina. Se usa en firmas digitales, que el informe no lleva.
- **Sin garantía de arreglos** para la rama 6.2. El puerto `ISolarReportRenderer` permite cambiar de biblioteca sin tocar lo demás.

Se registra en ADR-012.

### D2. Textos en un solo sitio

`SolarTexts` y `SolarEstimateResponse` pasan a `Application/Solar/Presentation`. El generador vive en infraestructura y no puede usar la web; copiar las frases acabaría en dos versiones. El traslado va en un commit propio. La prueba del ejemplo JSON demuestra que el contrato con TypeScript no cambia.

### D3. Capas

| Capa | Piezas |
|---|---|
| `Application/Solar` | `GenerateSolarReportQuery` (las respuestas) → estimación con el caso de uso actual → `SolarReportContent` (textos y series) → `ISolarReportRenderer` → `SolarReportFile` (nombre y bytes) |
| `Infrastructure/Solar/Report` | Dibuja el contenido. No calcula ni redacta |
| `paginaWeb` | Una acción más en `CalculadoraController` |

### D4. El punto `informe`

Mismas reglas que `estimacion`: JSON de hasta 4 KB, sin antiforgery, 404 si la calculadora no está disponible, errores por campo y `no-store`. Solo acepta respuestas: nadie puede fabricar un informe con la marca del portal y cifras inventadas.

- Respuesta `application/pdf` como adjunto `estimacion-solar-AAAA-MM-DD.pdf`.
- **Límite propio**: 20 informes por minuto e IP (`SolarCalculator:ReportsPerMinute`).
- **Sin tope global de informes a la vez**, que el plan proponía: con unos milisegundos por informe, el límite por IP basta.

### D5. Contenido

| Página | Contenido |
|---|---|
| 1 | Título, provincia y consumo; respuestas del visitante; ahorro, amortización, inversión e instalación; cobertura, avisos y ayuda; producción y consumo por mes con sus cifras; preguntas para el instalador y aviso |
| 2 | Saldo a 25 años con sus cifras; supuestos con fuente y fecha de consulta, en columnas; atribución a PVGIS |

- Al comparar con y sin batería, las dos propuestas van en columnas y el informe puede ocupar tres páginas.
- **En cada página**: fecha de emisión en horario peninsular, versión de los parámetros, dirección de la calculadora y número de página.
- **Cifras sin firmar** (solo fuera de producción): cada página lleva «Cifras sin revisar».
- El presupuesto y los precios del visitante salen como «Dato tuyo».
- **Preguntas para el instalador**, texto fijo: qué producción anual garantiza, qué incluye el precio, qué garantías hay, quién tramita la compensación y las ayudas, y qué mantenimiento hace falta.

### D6. Aspecto y accesibilidad

- Inter Regular y Bold, incrustadas en el ensamblado con su licencia. El contenedor no trae fuentes y el resultado no depende del sistema.
- Cuerpo de 9 puntos como mínimo. Azul y amarillo de la marca, con las series distinguibles también en gris.
- Etiquetas de título, párrafo, tabla con encabezados y figura con texto alternativo; cabeceras y pies, como adorno; idioma `es-ES`.
- Se valida con veraPDF o PAC. **El informe no se anuncia como PDF/UA si no pasa la validación.** La página sigue siendo la versión de referencia.

### D7. Botón

- Mismos campos que la estimación. Durante la espera dice «Preparando el PDF…» y no admite otra pulsación.
- Con un error, el resultado sigue a la vista y hay un mensaje junto al botón. Un error de campo se señala como en la estimación.
- El navegador guarda el archivo desde la memoria; la URL no cambia.
- Sin JavaScript no hay botón, igual que no hay calculadora.

## Risks / Trade-offs

- **Rama sin mantenimiento garantizado** → puerto propio, uso reducido a dibujar texto y barras, y aviso de vulnerabilidades al restaurar paquetes.
- **Actualización automática que cambie la licencia** → versión exacta, comentario y ADR.
- **Maquetación a mano** → una prueba mide el peor caso (comparación, todos los datos, ayuda y todos los avisos) y exige que nada se salga ni se solape.
- **Navegadores dentro de otras aplicaciones** (Instagram, Facebook) que no guardan archivos → queda «Copiar resumen». Se prueba en un móvil real antes de encenderla.
- **Un informe viejo sigue circulando** → fecha y versión en cada página.

## Migration Plan

Se integra con la calculadora apagada. Para retirar solo el informe basta con revertir el cambio: no deja datos.

## Open Questions

Ninguna bloquea la construcción. Las preguntas para el instalador las revisa la misma persona que firme las cifras.
