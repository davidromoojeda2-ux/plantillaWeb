"""Cabecera, pie y colores comunes de los recursos descargables de unautonomo.com."""
from reportlab import rl_config
from reportlab.lib.colors import HexColor
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm

import os
import tempfile

from PIL import Image

LOGO_ORIGINAL = r"D:/proyecto-Web1/worktrees/proyecto-en-desarrollo/paginaWeb/wwwroot/img/logos/logo.png"


def logo_reducido(px=128):
    """El logo de 512 px pesa más que el resto del documento: a 15 mm bastan 128 px (más de 200 ppp)."""
    destino = os.path.join(tempfile.gettempdir(), f"unautonomo-logo-{px}.png")
    if not os.path.exists(destino):
        Image.open(LOGO_ORIGINAL).resize((px, px), Image.LANCZOS).save(destino, optimize=True)
    return destino


LOGO = logo_reducido()
rl_config.useA85 = 0  # flujos binarios: el archivo pesa un 25 % menos
SALIDA = r"D:/proyecto-Web1/worktrees/proyecto-en-desarrollo/docs/auditoria-seo/recursos"
FECHA = "14/12/2026"

# Colores del sitio (paginaWeb/Styles/tailwind.css)
BRAND_900 = HexColor("#003566")
BRAND_700 = HexColor("#00427F")
BRAND_300 = HexColor("#1565C0")
BRAND_100 = HexColor("#CCE6FF")
BRAND_50 = HexColor("#E5F3FF")
ACCENT = HexColor("#FFC300")
ACCENT_LIGHT = HexColor("#FFF3C4")
ACCENT_INK = HexColor("#664E00")
INK = HexColor("#1F2933")
INK_MUTED = HexColor("#546578")
LINE = HexColor("#E2E5EA")
SURFACE = HexColor("#F5F6F8")

ANCHO, ALTO = A4
MARGEN = 18 * mm

ARTICULOS = "https://unautonomo.com/articulos/"


def cabecera(c, etiqueta="Recurso de consulta"):
    """Logo, nombre del sitio y una franja con el color de acento."""
    y = ALTO - 26 * mm
    c.drawImage(LOGO, MARGEN, y, width=15 * mm, height=15 * mm, mask="auto")
    c.setFillColor(BRAND_900)
    c.setFont("Helvetica-Bold", 17)
    c.drawString(MARGEN + 18 * mm, y + 6.2 * mm, "unautonomo")
    c.setFillColor(INK_MUTED)
    c.setFont("Helvetica", 8.5)
    c.drawString(MARGEN + 18 * mm, y + 1.8 * mm, "Energía solar, baterías y autoconsumo")
    c.setFillColor(BRAND_700)
    c.setFont("Helvetica-Bold", 8)
    c.drawRightString(ANCHO - MARGEN, y + 6.5 * mm, etiqueta.upper())
    c.setFillColor(INK_MUTED)
    c.setFont("Helvetica", 8)
    c.drawRightString(ANCHO - MARGEN, y + 2.2 * mm, f"Versión del {FECHA}")
    c.setFillColor(ACCENT)
    c.rect(MARGEN, y - 4 * mm, ANCHO - 2 * MARGEN, 1.4 * mm, stroke=0, fill=1)
    return y - 4 * mm


def pie(c, pagina=None, total=None):
    """Aviso de que es material de consulta y dirección del sitio."""
    y = 12 * mm
    c.setStrokeColor(LINE)
    c.setLineWidth(0.6)
    c.line(MARGEN, y + 5 * mm, ANCHO - MARGEN, y + 5 * mm)
    c.setFillColor(INK_MUTED)
    c.setFont("Helvetica", 7.5)
    c.drawString(MARGEN, y + 1.5 * mm,
                 "Material de consulta y orientativo. No sustituye el asesoramiento del administrador de fincas ni de un profesional.")
    c.setFillColor(BRAND_700)
    c.setFont("Helvetica-Bold", 7.5)
    c.drawString(MARGEN, y - 2 * mm, "unautonomo.com")
    c.linkURL("https://unautonomo.com", (MARGEN, y - 3 * mm, MARGEN + 25 * mm, y + 1 * mm), relative=0)
    if pagina:
        c.setFillColor(INK_MUTED)
        c.setFont("Helvetica", 7.5)
        texto = f"Página {pagina}" + (f" de {total}" if total else "")
        c.drawRightString(ANCHO - MARGEN, y - 2 * mm, texto)
