"""G1. Esquema: ¿basta con comunicarlo o hace falta la junta?

Todo el texto sale de dos artículos publicados:
- placas-solares-en-urbanizaciones-y-casas-adosadas-que-permiten-los-estatutos (líneas 11, 40-42, 50, 129, 133, 141)
- es-posible-instalar-placas-solares-en-pisos-y-aticos (líneas 36, 40, 44-56, 108)
No da mayorías ni plazos: los artículos se contradicen en eso (ver propuestas-articulos.md, artículo 10).
"""
import os

from reportlab.lib.enums import TA_CENTER, TA_LEFT
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.units import mm
from reportlab.pdfgen import canvas
from reportlab.platypus import Paragraph

import marca as m

ARCHIVO = os.path.join(m.SALIDA, "esquema-comunicar-o-junta.pdf")

S_TITULO = ParagraphStyle("t", fontName="Helvetica-Bold", fontSize=19, leading=23, textColor=m.BRAND_900)
S_SUB = ParagraphStyle("s", fontName="Helvetica", fontSize=10, leading=13.5, textColor=m.INK)
S_PREG = ParagraphStyle("p", fontName="Helvetica-Bold", fontSize=9.6, leading=12.4, textColor=m.BRAND_900, alignment=TA_CENTER)
S_OPC = ParagraphStyle("o", fontName="Helvetica", fontSize=9, leading=11.6, textColor=m.INK, alignment=TA_CENTER)
S_RES = ParagraphStyle("r", fontName="Helvetica", fontSize=9, leading=11.6, textColor=m.INK, alignment=TA_CENTER)
S_LISTA = ParagraphStyle("l", fontName="Helvetica", fontSize=9, leading=12, textColor=m.INK, alignment=TA_LEFT,
                         leftIndent=9, bulletIndent=0)
S_NOTA = ParagraphStyle("n", fontName="Helvetica", fontSize=8, leading=10.5, textColor=m.INK_MUTED)

ESTILOS = {
    "pregunta": (m.BRAND_50, m.BRAND_300, S_PREG),
    "opcion": (m.SURFACE, m.LINE, S_OPC),
    "si": (m.ACCENT_LIGHT, m.ACCENT, S_RES),
    "junta": (m.BRAND_900, m.BRAND_900, ParagraphStyle("j", parent=S_RES, textColor=m.BRAND_50)),
}
PAD = 3.2 * mm


def medir(texto, ancho, tipo):
    estilo = ESTILOS[tipo][2]
    p = Paragraph(texto, estilo)
    _, h = p.wrap(ancho - 2 * PAD, 1000)
    return p, h + 2 * PAD


def caja(c, x, y_sup, ancho, texto, tipo, alto=None):
    """Dibuja una caja con su borde superior en y_sup. Devuelve (y_inf, centro_x, centro_y)."""
    fondo, borde, _ = ESTILOS[tipo]
    p, h = medir(texto, ancho, tipo)
    alto = alto or h
    c.setFillColor(fondo)
    c.setStrokeColor(borde)
    c.setLineWidth(1.1 if tipo != "opcion" else 0.8)
    c.roundRect(x, y_sup - alto, ancho, alto, 2.2 * mm, stroke=1, fill=1)
    _, hp = p.wrap(ancho - 2 * PAD, 1000)
    p.drawOn(c, x + PAD, y_sup - alto + (alto - hp) / 2)
    return y_sup - alto, x + ancho / 2, y_sup - alto / 2


def flecha(c, x1, y1, x2, y2, etiqueta=None, lado="dcha"):
    c.setStrokeColor(m.BRAND_700)
    c.setFillColor(m.BRAND_700)
    c.setLineWidth(1.1)
    c.line(x1, y1, x2, y2)
    # punta
    import math
    ang = math.atan2(y2 - y1, x2 - x1)
    L, A = 2.6 * mm, 1.4 * mm
    p = c.beginPath()
    p.moveTo(x2, y2)
    p.lineTo(x2 - L * math.cos(ang) + A * math.sin(ang), y2 - L * math.sin(ang) - A * math.cos(ang))
    p.lineTo(x2 - L * math.cos(ang) - A * math.sin(ang), y2 - L * math.sin(ang) + A * math.cos(ang))
    p.close()
    c.drawPath(p, stroke=0, fill=1)
    if etiqueta:
        c.setFont("Helvetica-Bold", 8.5)
        mx, my = (x1 + x2) / 2, (y1 + y2) / 2
        if y1 == y2:
            c.drawCentredString(mx, my + 1.6 * mm, etiqueta)
        else:
            c.drawString(mx + 1.6 * mm, my - 1 * mm, etiqueta) if lado == "dcha" else \
                c.drawRightString(mx - 1.6 * mm, my - 1 * mm, etiqueta)


def codo(c, x1, y1, xm, y2, etiqueta=None):
    """Línea horizontal desde (x1,y1) hasta xm y luego vertical hacia y2 con flecha."""
    c.setStrokeColor(m.BRAND_700)
    c.setLineWidth(1.1)
    c.line(x1, y1, xm, y1)
    if etiqueta:
        c.setFillColor(m.BRAND_700)
        c.setFont("Helvetica-Bold", 8.5)
        c.drawCentredString((x1 + xm) / 2, y1 + 1.6 * mm, etiqueta)
    flecha(c, xm, y1, xm, y2)


def main():
    os.makedirs(m.SALIDA, exist_ok=True)
    c = canvas.Canvas(ARCHIVO, pagesize=m.A4)
    c.setTitle("¿Basta con comunicarlo o hace falta la junta? Placas solares en tu vivienda")
    c.setAuthor("unautonomo.com")
    c.setSubject("Esquema de consulta para instalar placas solares en un piso, ático, adosado o urbanización")

    y = m.cabecera(c, "Esquema de consulta") - 9 * mm
    ancho_util = m.ANCHO - 2 * m.MARGEN

    t = Paragraph("¿Basta con comunicarlo o hace falta la junta?", S_TITULO)
    _, h = t.wrap(ancho_util, 100)
    t.drawOn(c, m.MARGEN, y - h)
    y -= h + 2.5 * mm
    s = Paragraph("Para orientarte antes de poner placas solares en un piso, un ático, un adosado o una urbanización. "
                  "Sigue las flechas según dónde vayan a ir las placas.", S_SUB)
    _, h = s.wrap(ancho_util, 100)
    s.drawOn(c, m.MARGEN, y - h)
    y -= h + 7 * mm

    # Columnas
    col = 53 * mm
    hueco = (ancho_util - 3 * col) / 2
    xa, xb, xc = m.MARGEN, m.MARGEN + col + hueco, m.MARGEN + 2 * (col + hueco)
    ca, cb, cc = xa + col / 2, xb + col / 2, xc + col / 2

    # Pregunta 1
    ancho_q1 = 100 * mm
    x_q1 = m.MARGEN + (ancho_util - ancho_q1) / 2
    y_inf_q1, _, _ = caja(c, x_q1, y, ancho_q1, "¿Dónde vas a poner las placas?", "pregunta")

    # Reparto hacia las tres columnas
    y_bus = y_inf_q1 - 5 * mm
    c.setStrokeColor(m.BRAND_700)
    c.setLineWidth(1.1)
    c.line(m.ANCHO / 2, y_inf_q1, m.ANCHO / 2, y_bus)
    c.line(ca, y_bus, cc, y_bus)
    y_opc = y_bus - 6 * mm
    for cx in (ca, cb, cc):
        flecha(c, cx, y_bus, cx, y_opc)

    textos_opc = [
        "En <b>tu balcón</b>, con un kit que se enchufa y sin tocar elementos comunes",
        "En <b>tu cubierta o terraza privativa</b> (adosado, ático con terraza propia)",
        "En la <b>cubierta común</b>, la <b>fachada</b> u otro <b>elemento común</b>",
    ]
    alto_opc = max(medir(t, col, "opcion")[1] for t in textos_opc)
    y_inf_opc = min(caja(c, x, y_opc, col, t, "opcion", alto_opc)[0]
                    for x, t in zip((xa, xb, xc), textos_opc))

    paso = 9 * mm
    # Columna A: kit de balcón
    y_a = y_inf_opc - paso
    flecha(c, ca, y_inf_opc, ca, y_a)
    y_inf_a, _, _ = caja(c, xa, y_a,
                         col, "<b>En principio no necesitas permiso de la comunidad.</b> Sí tienes que cumplir la "
                              "normativa eléctrica y la de tu ayuntamiento, que decide si estos kits son legales allí.",
                         "si")

    # Columna B: pregunta 2
    y_q2 = y_inf_opc - paso
    flecha(c, cb, y_inf_opc, cb, y_q2)
    y_inf_q2, _, cy_q2 = caja(c, xb, y_q2, col,
                              "¿Los estatutos o las normas de la urbanización lo prohíben?", "pregunta")

    # Sí -> columna A, debajo del resultado del balcón, por el pasillo entre columnas
    y_prohibe = y_inf_a - 8 * mm
    _, _, cy_prohibe = caja(c, xa, y_prohibe, col,
                            "<b>Habla antes con el administrador de fincas.</b> Los estatutos pueden impedir "
                            "la instalación o poner condiciones.", "si")
    xg = xa + col + hueco / 2
    c.setStrokeColor(m.BRAND_700)
    c.setLineWidth(1.1)
    c.line(xb, cy_q2, xg, cy_q2)
    c.line(xg, cy_q2, xg, cy_prohibe)
    flecha(c, xg, cy_prohibe, xa + col, cy_prohibe)
    c.setFillColor(m.BRAND_700)
    c.setFont("Helvetica-Bold", 8.5)
    c.drawRightString(xg - 1.2 * mm, cy_q2 - 4.5 * mm, "Sí")

    # No -> pregunta 3
    y_q3 = y_inf_q2 - paso
    flecha(c, cb, y_inf_q2, cb, y_q3, "No")
    y_inf_q3, _, cy_q3 = caja(c, xb, y_q3, col,
                              "¿Afecta a elementos comunes, a la fachada o a la estética del conjunto?", "pregunta")

    # Columna C: resultado «junta», alineado con la pregunta 3
    _, h_junta = medir("x", col, "junta")
    texto_junta = ("<b>Necesitas el acuerdo de la junta de propietarios.</b><br/>"
                   "Mira la guía «Cómo llevar la instalación solar a la junta».")
    _, h_junta = medir(texto_junta, col, "junta")
    y_junta = cy_q3 + h_junta / 2
    flecha(c, cc, y_inf_opc, cc, y_junta)
    caja(c, xc, y_junta, col, texto_junta, "junta")
    flecha(c, xb + col, cy_q3, xc, cy_q3, "Sí")

    # No -> comunicarlo
    y_com = y_inf_q3 - paso
    flecha(c, cb, y_inf_q3, cb, y_com, "No")
    y_inf_com, _, _ = caja(c, xb, y_com, col,
                           "<b>Comunícalo a la comunidad antes de instalar.</b> Evita conflictos con los vecinos.",
                           "si")

    # Bloque «Revisa siempre»
    y_rev = min(y_inf_com, y_prohibe - 30 * mm) - 9 * mm
    puntos = [
        "Los <b>estatutos</b> de la comunidad y, en una urbanización, también sus normas propias.",
        "La <b>ordenanza de tu ayuntamiento</b> y si el edificio está en un entorno protegido: puede pedir "
        "licencia de obra o una declaración responsable.",
        "Que un <b>instalador certificado</b> valore la cubierta o la terraza: orientación, estructura, "
        "impermeabilización y punto de conexión.",
        "El <b>seguro</b>: en una instalación individual, asegurar el equipo corresponde al propietario.",
    ]
    parrafos = [Paragraph(p, S_LISTA, bulletText="•") for p in puntos]
    alto_lista = sum(p.wrap(ancho_util - 10 * mm, 1000)[1] + 1.6 * mm for p in parrafos)
    alto_rev = alto_lista + 13 * mm
    c.setFillColor(m.SURFACE)
    c.setStrokeColor(m.LINE)
    c.roundRect(m.MARGEN, y_rev - alto_rev, ancho_util, alto_rev, 2.2 * mm, stroke=1, fill=1)
    c.setFillColor(m.ACCENT)
    c.rect(m.MARGEN, y_rev - alto_rev, 1.6 * mm, alto_rev, stroke=0, fill=1)
    c.setFillColor(m.BRAND_900)
    c.setFont("Helvetica-Bold", 10.5)
    c.drawString(m.MARGEN + 5 * mm, y_rev - 6.5 * mm, "En todos los casos, revisa antes")
    yy = y_rev - 10 * mm
    for p in parrafos:
        _, h = p.wrap(ancho_util - 10 * mm, 1000)
        p.drawOn(c, m.MARGEN + 5 * mm, yy - h)
        yy -= h + 1.6 * mm

    # Fuentes
    y_f = y_rev - alto_rev - 6 * mm
    fuentes = Paragraph(
        "Cada comunidad tiene sus estatutos: si dudas, consulta con el administrador de fincas o con un abogado.",
        S_NOTA)
    _, h = fuentes.wrap(ancho_util, 100)
    fuentes.drawOn(c, m.MARGEN, y_f - h)

    m.pie(c)
    c.showPage()
    c.save()
    print(ARCHIVO)


if __name__ == "__main__":
    main()
