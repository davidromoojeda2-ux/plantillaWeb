"""G2. Guía: cómo llevar la instalación solar a la junta de propietarios.

Todo el texto sale de artículos publicados en unautonomo.com:
- como-aprobar-placas-solares-en-junta-de-propietarios-mayorias-necesarias (64, 66, 76, 90): pasos, orden del día
- placas-solares-en-urbanizaciones-y-casas-adosadas-que-permiten-los-estatutos (40, 133, 141): estatutos, seguro
- placas-solares-para-zonas-comunes-como-ahorrar-en-ascensor-escaleras-y-garaje (92, 110, 126): comisión, presupuestos
- modelo-de-acta-para-aprobar-una-instalacion-solar-en-la-comunidad-que-debe-incluir-y-como-redactarla (resumen)
- autoconsumo-colectivo-en-comunidad-de-vecinos-como-funciona (34, 48): coeficientes y distribuidora
- es-posible-instalar-placas-solares-en-pisos-y-aticos (44-56): qué valorar de la cubierta
No da mayorías ni plazos de convocatoria: los artículos se contradicen (ver propuestas-articulos.md).
"""
import os

from reportlab.graphics.shapes import Drawing, Rect
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.units import mm
from reportlab.platypus import (BaseDocTemplate, Frame, KeepTogether, PageTemplate, Paragraph, Spacer, Table,
                                TableStyle)

import marca as m

ARCHIVO = os.path.join(m.SALIDA, "guia-llevar-instalacion-solar-a-la-junta.pdf")
A = m.ARTICULOS

S_TITULO = ParagraphStyle("t", fontName="Helvetica-Bold", fontSize=19, leading=23, textColor=m.BRAND_900)
S_INTRO = ParagraphStyle("i", fontName="Helvetica", fontSize=10.2, leading=14, textColor=m.INK)
S_PASO = ParagraphStyle("p", fontName="Helvetica-Bold", fontSize=11.5, leading=14, textColor=m.BRAND_900)
S_TEXTO = ParagraphStyle("x", fontName="Helvetica", fontSize=9.6, leading=13.2, textColor=m.INK)
S_LISTA = ParagraphStyle("l", parent=S_TEXTO, leftIndent=11, bulletIndent=1, spaceBefore=1.5)
S_AVISO =ParagraphStyle("a", parent=S_TEXTO, textColor=m.ACCENT_INK)
S_NOTA = ParagraphStyle("n", fontName="Helvetica", fontSize=8.2, leading=11, textColor=m.INK_MUTED)
S_NUM = ParagraphStyle("num", fontName="Helvetica-Bold", fontSize=13, leading=15, textColor=m.BRAND_900,
                       alignment=1)


def enlace(slug, texto):
    return f"<link href='{A}{slug}' color='#00427F'><u>{texto}</u></link>"


def lista(puntos, casilla=False):
    if not casilla:
        return [Paragraph(p, S_LISTA, bulletText="•") for p in puntos]
    # Casilla vacía dibujada: Helvetica no tiene el carácter ☐
    filas = []
    for p in puntos:
        d = Drawing(3.4 * mm, 3.4 * mm)
        d.add(Rect(0, 0, 3.1 * mm, 3.1 * mm, strokeColor=m.BRAND_700, strokeWidth=0.9, fillColor=None))
        filas.append([d, Paragraph(p, S_TEXTO)])
    t = Table(filas, colWidths=[6 * mm, None])
    t.setStyle(TableStyle([
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 0), ("RIGHTPADDING", (0, 0), (-1, -1), 0),
        ("TOPPADDING", (0, 0), (0, -1), 3.4), ("TOPPADDING", (1, 0), (1, -1), 1.5),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 1.2),
    ]))
    return [t]


def paso(numero, titulo, contenido):
    """Un paso numerado: círculo con el número y, a la derecha, título y contenido."""
    num = Paragraph(str(numero), S_NUM)
    cuerpo = [Paragraph(titulo, S_PASO), Spacer(1, 1.5 * mm)] + contenido
    t = Table([[num, cuerpo]], colWidths=[11 * mm, None])
    t.setStyle(TableStyle([
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("BACKGROUND", (0, 0), (0, 0), m.ACCENT),
        ("LEFTPADDING", (0, 0), (0, 0), 0), ("RIGHTPADDING", (0, 0), (0, 0), 0),
        ("TOPPADDING", (0, 0), (0, 0), 2.2 * mm), ("BOTTOMPADDING", (0, 0), (0, 0), 2.2 * mm),
        ("LEFTPADDING", (1, 0), (1, 0), 4.5 * mm), ("TOPPADDING", (1, 0), (1, 0), 0.6 * mm),
        ("BOTTOMPADDING", (1, 0), (1, 0), 0),
        ("ROUNDEDCORNERS", [2 * mm, 2 * mm, 2 * mm, 2 * mm]),
    ]))
    return KeepTogether([t, Spacer(1, 5 * mm)])


def recuadro(contenido, fondo, borde, ancho):
    t = Table([[contenido]], colWidths=[ancho])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), fondo),
        ("BOX", (0, 0), (-1, -1), 0.8, borde),
        ("LEFTPADDING", (0, 0), (-1, -1), 4.5 * mm), ("RIGHTPADDING", (0, 0), (-1, -1), 4.5 * mm),
        ("TOPPADDING", (0, 0), (-1, -1), 3.2 * mm), ("BOTTOMPADDING", (0, 0), (-1, -1), 3.5 * mm),
        ("ROUNDEDCORNERS", [2 * mm, 2 * mm, 2 * mm, 2 * mm]),
    ]))
    return t


class Documento(BaseDocTemplate):
    def __init__(self, ruta):
        super().__init__(ruta, pagesize=m.A4, title="Cómo llevar la instalación solar a la junta de propietarios",
                         author="unautonomo.com",
                         subject="Guía de consulta con los pasos para que la comunidad vote una instalación solar")
        self.total = 0
        alto_cab = 34 * mm
        marco = Frame(m.MARGEN, 24 * mm, m.ANCHO - 2 * m.MARGEN, m.ALTO - alto_cab - 24 * mm - 4 * mm,
                      leftPadding=0, rightPadding=0, topPadding=0, bottomPadding=0)
        self.addPageTemplates([PageTemplate(id="p", frames=[marco], onPage=self.decorar)])

    def decorar(self, c, doc):
        m.cabecera(c, "Guía de consulta")
        m.pie(c, doc.page, self.total or None)


def contenido(ancho):
    h = []
    h.append(Paragraph("Cómo llevar la instalación solar a la junta de propietarios", S_TITULO))
    h.append(Spacer(1, 3 * mm))
    h.append(Paragraph(
        "Los pasos para que la comunidad pueda votar una instalación en la cubierta u otra zona común: qué "
        "preparar, cómo pedir que se trate en la junta y qué queda pendiente después del acuerdo.", S_INTRO))
    h.append(Spacer(1, 5 * mm))
    h.append(recuadro([Paragraph(
        "<b>Lo que esta guía no te dice:</b> qué mayoría hace falta ni con cuánta antelación se convoca. "
        "Depende del tipo de instalación y de los estatutos de tu comunidad. Confírmalo con el administrador de "
        "fincas antes de la junta.", S_AVISO)], m.ACCENT_LIGHT, m.ACCENT, ancho))
    h.append(Spacer(1, 6 * mm))

    h.append(paso(1, "Revisa los estatutos", [
        Paragraph("Pueden poner reglas más restrictivas o facilitar el proceso. En una urbanización, mira también "
                  "sus normas propias. Si las placas van en tu cubierta o terraza privativa, quizá no necesites la "
                  "junta: consulta el esquema «¿Basta con comunicarlo o hace falta la junta?».", S_TEXTO)]))

    h.append(paso(2, "Prepara la propuesta", [
        Paragraph("Los vecinos necesitan documentación técnica y un presupuesto para valorarla. Reúne:", S_TEXTO),
        *lista([
            "Al menos <b>tres presupuestos</b> de instaladores certificados, comparables partida por partida.",
            "<b>Qué se instala</b>: la potencia y dónde va.",
            "La <b>valoración de la cubierta</b> por el instalador: superficie, orientación, estructura, "
            "impermeabilización y punto de conexión.",
            "<b>Cuánto cuesta</b> y cómo se repartiría el coste entre los vecinos.",
            "Si es autoconsumo colectivo, <b>cómo se repartiría la energía</b> (coeficientes de reparto).",
        ], casilla=True),
        Spacer(1, 1.5 * mm),
        Paragraph("Puede ayudar una comisión de vecinos que recopile facturas, pida presupuestos y organice "
                  "reuniones informativas.", S_TEXTO)]))

    h.append(paso(3, "Pide que se incluya en el orden del día", [
        Paragraph("Para que la votación sea válida, el tema tiene que estar en el orden del día de la junta. "
                  "Pídeselo al presidente o al administrador y guarda constancia de la petición.", S_TEXTO)]))

    h.append(paso(4, "La convocatoria", [
        Paragraph("La convoca el presidente o el administrador, con la antelación que exijan la ley y los "
                  "estatutos. Conviene que la convocatoria y el orden del día queden bien documentados: "
                  "reduce el riesgo de que alguien impugne el acuerdo.", S_TEXTO)]))

    h.append(paso(5, "La junta: presentación y votación", [
        Paragraph("Se presenta el proyecto con la documentación del paso 2 y se vota. Si se alcanza la mayoría "
                  "necesaria, el acuerdo obliga a todos los propietarios, también a los que votaron en contra.",
                  S_TEXTO)]))

    h.append(paso(6, "El acta", [
        Paragraph("El resultado tiene que quedar en el acta. Para que sirva después, recoge:", S_TEXTO),
        *lista(["la potencia y la ubicación,", "el presupuesto y el reparto de los costes,",
                "los votos, con sus cuotas,",
                "y, si hay autoconsumo colectivo, el reparto de la energía."]),
        Spacer(1, 1.5 * mm),
        Paragraph("Tienes un ejemplo de redacción en el artículo " + enlace(
            "modelo-de-acta-para-aprobar-una-instalacion-solar-en-la-comunidad-que-debe-incluir-y-como-redactarla",
            "Modelo de acta para aprobar una instalación solar en la comunidad") + ".", S_TEXTO)]))

    h.append(paso(7, "Después del acuerdo", [
        *lista([
            "Contratar al instalador y tramitar la legalización: " + enlace(
                "tramites-para-legalizar-una-instalacion-de-autoconsumo",
                "trámites para legalizar una instalación de autoconsumo") + ".",
            "Si es autoconsumo colectivo, comunicar los coeficientes de reparto a la distribuidora eléctrica.",
            "Avisar a la aseguradora de la comunidad para que la póliza cubra la nueva instalación.",
        ])]))

    h.append(recuadro([
        Paragraph("<b>Si la propuesta no sale adelante</b>", S_PASO),
        Spacer(1, 1.2 * mm),
        Paragraph("No se puede instalar en las zonas comunes. Los vecinos interesados pueden valorar instalar en "
                  "su propio ático o terraza, si es privativo: " + enlace(
                      "es-posible-instalar-placas-solares-en-pisos-y-aticos",
                      "placas solares en pisos y áticos") + ".", S_TEXTO)], m.BRAND_50, m.BRAND_100, ancho))
    h.append(Spacer(1, 6 * mm))

    h.append(Paragraph(
        "Cada comunidad tiene sus estatutos: si dudas, consulta con el administrador de fincas o con un abogado.",
        S_NOTA))
    return h


def main():
    os.makedirs(m.SALIDA, exist_ok=True)
    ancho = m.ANCHO - 2 * m.MARGEN
    # Dos pasadas: la primera cuenta las páginas para poner «Página n de N»
    doc = Documento(ARCHIVO)
    doc.build(contenido(ancho))
    total = doc.page
    doc = Documento(ARCHIVO)
    doc.total = total
    doc.build(contenido(ancho))
    print(ARCHIVO, total, "páginas")


if __name__ == "__main__":
    main()
