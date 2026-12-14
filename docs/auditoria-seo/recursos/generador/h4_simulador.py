"""H4. Simulador de coeficientes de reparto (hoja de cálculo).

Criterios tomados de los artículos publicados:
- placas-solares-en-una-comunidad-costes-y-reparto-entre-vecinos (50-58): partes iguales, cuota de participación,
  consumo y mixto (una parte a partes iguales y otra según consumo o coeficiente); ejemplo de 12 viviendas (70-72)
- autoconsumo-colectivo-en-comunidad-de-vecinos-como-funciona (34-40): coeficientes fijos; superficie o número de
  personas como criterio; se comunican a la distribuidora
Solo calcula coeficientes fijos. Los dinámicos y los de tramos horarios quedan fuera, y la hoja lo dice.
"""
import os

from openpyxl import Workbook
from openpyxl.drawing.image import Image as XLImage
from openpyxl.formatting.rule import FormulaRule
from openpyxl.styles import Alignment, Border, Font, PatternFill, Side
from openpyxl.utils import get_column_letter
from openpyxl.worksheet.datavalidation import DataValidation

import marca as m

ARCHIVO = os.path.join(m.SALIDA, "simulador-coeficientes-de-reparto.xlsx")
A = m.ARTICULOS

AZUL = "003566"
AZUL_CLARO = "E5F3FF"
ACENTO = "FFC300"
ENTRADA = "FFF3C4"     # celdas que edita el lector
GRIS = "546578"
LINEA = "E2E5EA"
FUENTE = "Arial"

CRITERIOS = ["Partes iguales", "Cuota de participación", "Superficie", "Personas", "Consumo anual", "Mixto"]
RESTO_MIXTO = ["Cuota de participación", "Consumo anual"]
PRIMERA, ULTIMA = 20, 59          # filas de viviendas (40)
fino = Side(style="thin", color=LINEA)
BORDE = Border(left=fino, right=fino, top=fino, bottom=fino)


def f(bold=False, size=10, color="1F2933", italic=False, underline=None):
    return Font(name=FUENTE, bold=bold, size=size, color=color, italic=italic, underline=underline)


def relleno(color):
    return PatternFill("solid", start_color=color, end_color=color)


def cabecera(ws, titulo, ancho_cols):
    img = XLImage(m.logo_reducido(112))
    img.width, img.height = 56, 56
    ws.add_image(img, "A1")
    ws.row_dimensions[1].height = 24
    ws.row_dimensions[2].height = 20
    ws.row_dimensions[3].height = 6
    ws["B1"] = "unautonomo"
    ws["B1"].font = f(True, 16, AZUL)
    ws["B1"].alignment = Alignment(vertical="bottom")
    ws["B2"] = f"{titulo} · Hoja de consulta · Versión del {m.FECHA}"
    ws["B2"].font = f(size=9, color=GRIS)
    for col in range(1, ancho_cols + 1):
        ws.cell(row=4, column=col).fill = relleno(ACENTO)
    ws.row_dimensions[4].height = 4


def hoja_listas(wb):
    ws = wb.create_sheet("Listas")
    ws["A1"], ws["B1"] = "Criterio", "Resto del mixto"
    for i, c in enumerate(CRITERIOS, start=2):
        ws.cell(row=i, column=1, value=c)
    for i, c in enumerate(RESTO_MIXTO, start=2):
        ws.cell(row=i, column=2, value=c)
    # Columna de datos que necesita el criterio elegido: 1 = B (cuota) … 4 = E (consumo); 0 = ninguna
    ws["C1"], ws["D1"] = "Columna de datos", "Columna necesaria"
    for i, c in enumerate(["Cuota de participación", "Superficie", "Personas", "Consumo anual"], start=2):
        ws.cell(row=i, column=3, value=c)
    ws["D2"] = ('=IF(Simulador!$D$10="Partes iguales",0,IFERROR(MATCH(IF(Simulador!$D$10="Mixto",'
                'Simulador!$D$12,Simulador!$D$10),$C$2:$C$5,0),0))')
    ws.sheet_state = "hidden"


def hoja_simulador(wb):
    ws = wb.active
    ws.title = "Simulador"
    ws.sheet_view.showGridLines = False
    anchos = {"A": 20, "B": 15, "C": 13, "D": 12, "E": 15, "F": 16, "G": 15, "H": 17, "I": 3, "J": 10, "K": 10}
    for col, w in anchos.items():
        ws.column_dimensions[col].width = w
    cabecera(ws, "Simulador de coeficientes de reparto", 8)

    ws["A6"] = "Simulador de coeficientes de reparto"
    ws["A6"].font = f(True, 15, AZUL)
    ws["A7"] = ("Calcula qué porcentaje de la energía de una instalación compartida corresponde a cada vivienda. "
                "Solo se editan las celdas amarillas.")
    ws["A7"].font = f(size=10, color=GRIS)

    def seccion(fila, texto):
        ws.cell(row=fila, column=1, value=texto).font = f(True, 11, AZUL)

    def entrada(celda, valor, formato=None):
        c = ws[celda]
        c.value = valor
        c.fill = relleno(ENTRADA)
        c.border = BORDE
        c.font = f(True, 10)
        c.alignment = Alignment(horizontal="left")
        if formato:
            c.number_format = formato

    seccion(9, "1. Elige cómo repartir")
    ws["A10"] = "Criterio de reparto"
    entrada("D10", "Cuota de participación")
    ws["A11"] = "Parte que se reparte a partes iguales (solo «Mixto»)"
    entrada("D11", 0.5, "0%")
    ws["A12"] = "Criterio para el resto (solo «Mixto»)"
    entrada("D12", "Cuota de participación")
    for celda in ("D10", "D12"):
        ws.merge_cells(f"{celda}:F{celda[1:]}")
    seccion(14, "2. Opcional: producción e inversión, para ver cuánto toca a cada vivienda")
    ws["A15"] = "Producción anual estimada de la instalación (kWh)"
    entrada("D15", 15000, "#,##0")
    ws["A16"] = "Inversión neta a repartir (€)"
    entrada("D16", 10500, '#,##0 "€"')
    for fila in (10, 11, 12, 15, 16):
        ws[f"A{fila}"].font = f()

    dv = DataValidation(type="list", formula1="=Listas!$A$2:$A$7", allow_blank=False,
                        error="Elige un criterio de la lista.", errorTitle="Criterio no válido")
    dv2 = DataValidation(type="list", formula1="=Listas!$B$2:$B$3", allow_blank=False,
                         error="Elige un criterio de la lista.", errorTitle="Criterio no válido")
    dv3 = DataValidation(type="decimal", operator="between", formula1="0", formula2="1",
                         error="Escribe un porcentaje entre 0 % y 100 %.", errorTitle="Porcentaje no válido")
    for d in (dv, dv2, dv3):
        ws.add_data_validation(d)
    dv.add("D10")
    dv2.add("D12")
    dv3.add("D11")

    # Tabla de viviendas
    fila_t = PRIMERA - 1
    seccion(fila_t - 1, "3. Una fila por vivienda o participante (hasta 40). Rellena solo la columna del criterio elegido")
    ws.row_dimensions[fila_t - 1].height = 18
    encabezados = ["Vivienda", "Cuota de participación (%)", "Superficie (m²)", "Personas", "Consumo anual (kWh)",
                   "Coeficiente de reparto", "Energía al año (kWh)", "Parte de la inversión (€)"]
    for col, texto in enumerate(encabezados, start=1):
        c = ws.cell(row=fila_t, column=col, value=texto)
        c.font = f(True, 9.5, "FFFFFF")
        c.fill = relleno(AZUL)
        c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
        c.border = BORDE
    ws.row_dimensions[fila_t].height = 30
    ws["J" + str(fila_t)], ws["K" + str(fila_t)] = "Peso", "Peso mixto"
    for col in ("J", "K"):
        ws[col + str(fila_t)].font = f(size=8, color=GRIS)

    rango = lambda col: f"${col}${PRIMERA}:${col}${ULTIMA}"
    for r in range(PRIMERA, ULTIMA + 1):
        for col in range(1, 6):
            c = ws.cell(row=r, column=col)
            c.fill = relleno(ENTRADA)
            c.border = BORDE
            c.font = f()
        ws.cell(row=r, column=2).number_format = "0.00"
        ws.cell(row=r, column=3).number_format = "#,##0.0"
        ws.cell(row=r, column=4).number_format = "0"
        ws.cell(row=r, column=5).number_format = "#,##0"
        # Pesos auxiliares (columnas J y K, ocultas)
        ws[f"J{r}"] = (f'=IF($A{r}="","",CHOOSE(MATCH($D$10,Listas!$A$2:$A$7,0),'
                       f"1,N(B{r}),N(C{r}),N(D{r}),N(E{r}),0))")
        ws[f"K{r}"] = (f'=IF($A{r}="","",CHOOSE(MATCH($D$12,Listas!$B$2:$B$3,0),N(B{r}),N(E{r})))')
        # «Faltan datos» si la vivienda no tiene el dato que pide el criterio, o si no hay ninguno
        ws[f"F{r}"] = (f'=IF($A{r}="","",IF(AND(Listas!$D$2>0,INDEX($B{r}:$E{r},1,MAX(1,Listas!$D$2))=""),'
                       f'"Faltan datos",IFERROR(IF($D$10="Mixto",'
                       f'$D$11/COUNTA({rango("A")})+(1-$D$11)*K{r}/SUM({rango("K")}),'
                       f'J{r}/SUM({rango("J")})),"Faltan datos")))')
        ws[f"G{r}"] = f'=IF(OR($A{r}="",NOT(ISNUMBER(F{r})),$D$15=""),"",F{r}*$D$15)'
        ws[f"H{r}"] = f'=IF(OR($A{r}="",NOT(ISNUMBER(F{r})),$D$16=""),"",F{r}*$D$16)'
        ws[f"F{r}"].number_format = "0.00%"
        ws[f"G{r}"].number_format = "#,##0"
        ws[f"H{r}"].number_format = '#,##0.00 "€"'
        for col in "FGH":
            ws[f"{col}{r}"].border = BORDE
            ws[f"{col}{r}"].font = f(True if col == "F" else False)
            ws[f"{col}{r}"].alignment = Alignment(horizontal="right")
        for col in "JK":
            ws[f"{col}{r}"].font = f(size=8, color=GRIS)

    # Ejemplo del artículo: 12 viviendas con la misma cuota
    for i in range(12):
        r = PRIMERA + i
        ws.cell(row=r, column=1, value=f"Vivienda {i + 1}")
        ws.cell(row=r, column=2, value=8.33)

    total = ULTIMA + 1
    ws[f"A{total}"] = "Total"
    for col in "BCDE":
        ws[f"{col}{total}"] = f"=SUM({col}{PRIMERA}:{col}{ULTIMA})"
    ws[f"F{total}"] = f"=SUM(F{PRIMERA}:F{ULTIMA})"
    ws[f"G{total}"] = f"=SUM(G{PRIMERA}:G{ULTIMA})"
    ws[f"H{total}"] = f"=SUM(H{PRIMERA}:H{ULTIMA})"
    formatos = {"B": "0.00", "C": "#,##0.0", "D": "0", "E": "#,##0", "F": "0.00%", "G": "#,##0",
                "H": '#,##0.00 "€"'}
    for col in "ABCDEFGH":
        c = ws[f"{col}{total}"]
        c.font = f(True)
        c.fill = relleno(AZUL_CLARO)
        c.border = BORDE
        if col in formatos:
            c.number_format = formatos[col]

    comp = total + 1
    ws[f"A{comp}"] = "Comprobación"
    ws[f"A{comp}"].font = f(True)
    ws[f"B{comp}"] = (f'=IF(COUNTA(A{PRIMERA}:A{ULTIMA})=0,"Escribe al menos una vivienda",'
                      f'IF(COUNTIF(F{PRIMERA}:F{ULTIMA},"Faltan datos")>0,'
                      f'"Faltan datos en la columna del criterio elegido",'
                      f'IF(ABS(F{total}-1)<0.000001,"Correcto: los coeficientes suman 100 %",'
                      f'"Revisa los datos: los coeficientes no suman 100 %")))')
    ws.merge_cells(f"B{comp}:H{comp}")
    ws[f"B{comp}"].font = f(True)
    ok = PatternFill("solid", start_color="DFF3E4", end_color="DFF3E4")
    mal = PatternFill("solid", start_color="FDE2E1", end_color="FDE2E1")
    ws.conditional_formatting.add(f"B{comp}", FormulaRule(formula=[f'LEFT($B${comp},8)="Correcto"'], fill=ok,
                                                          font=Font(name=FUENTE, bold=True, color="1E6B34")))
    ws.conditional_formatting.add(f"B{comp}", FormulaRule(formula=[f'LEFT($B${comp},8)<>"Correcto"'], fill=mal,
                                                          font=Font(name=FUENTE, bold=True, color="9B1C1C")))
    ws.conditional_formatting.add(f"F{PRIMERA}:F{ULTIMA}",
                                  FormulaRule(formula=[f'F{PRIMERA}="Faltan datos"'],
                                              font=Font(name=FUENTE, bold=True, color="9B1C1C")))

    nota = comp + 2
    notas = [
        "Es una simulación. El reparto que vale es el que acuerden los participantes y se comunique a la "
        "distribuidora eléctrica, que es quien lo aplica en las facturas.",
        "Calcula coeficientes fijos. Los coeficientes variables según el consumo o por tramos horarios no "
        "se calculan aquí.",
        "Datos de ejemplo: 12 viviendas con la misma cuota, 15.000 kWh al año y 10.500 € de inversión neta. "
        "No son datos de tu comunidad: sustitúyelos por los tuyos.",
        "Las instrucciones están en la hoja «Cómo se usa».",
    ]
    for i, t in enumerate(notas):
        c = ws.cell(row=nota + i, column=1, value="• " + t)
        c.font = f(size=9, color=GRIS)
        ws.merge_cells(start_row=nota + i, start_column=1, end_row=nota + i, end_column=8)
        c.alignment = Alignment(wrap_text=True, vertical="top")
        ws.row_dimensions[nota + i].height = 13 * max(1, -(-len(t) // 150))

    ws.column_dimensions["J"].hidden = True
    ws.column_dimensions["K"].hidden = True
    ws.freeze_panes = f"A{PRIMERA}"
    ws.print_area = f"A1:H{nota + len(notas) - 1}"
    ws.page_setup.orientation = "portrait"
    ws.page_setup.fitToWidth = 1
    ws.page_setup.fitToHeight = 0
    ws.sheet_properties.pageSetUpPr.fitToPage = True
    ws.oddFooter.left.text = "unautonomo.com · Material de consulta y orientativo"
    ws.oddFooter.right.text = "Página &P de &N"
    return ws


def hoja_instrucciones(wb):
    ws = wb.create_sheet("Cómo se usa", 1)
    ws.sheet_view.showGridLines = False
    ws.column_dimensions["A"].width = 10
    ws.column_dimensions["B"].width = 100
    cabecera(ws, "Simulador de coeficientes de reparto", 2)
    fila = 6
    ws.cell(row=fila, column=2, value="Cómo se usa el simulador").font = f(True, 15, AZUL)
    fila += 2

    bloques = [
        ("Para qué sirve", [
            "En el autoconsumo colectivo, cada vecino recibe un porcentaje de la energía de la instalación: su "
            "coeficiente de reparto. Esta hoja te ayuda a ver cómo quedaría ese reparto con distintos criterios, "
            "antes de proponerlo a la comunidad.",
        ]),
        ("Pasos", [
            "1. En «Simulador», elige el criterio en la celda amarilla «Criterio de reparto».",
            "2. Escribe una fila por vivienda. Solo hace falta la columna del criterio elegido: la cuota de "
            "participación, la superficie, las personas o el consumo anual.",
            "3. Si eliges «Mixto», indica qué parte se reparte a partes iguales y con qué criterio se reparte el resto.",
            "4. Si quieres, escribe la producción anual estimada y la inversión neta para ver la energía y el coste "
            "que corresponden a cada vivienda.",
            "5. Mira la fila «Comprobación»: los coeficientes tienen que sumar 100 %.",
        ]),
        ("Los criterios", [
            "Partes iguales: todas las viviendas reciben lo mismo. Es sencillo, pero puede resultar injusto si "
            "unas consumen mucho más que otras.",
            "Cuota de participación: el mismo porcentaje que se usa en los gastos de la comunidad. Es el más "
            "habitual. Si las cuotas no suman exactamente 100 (en el ejemplo, 12 × 8,33 = 99,96), la hoja las "
            "ajusta para que el reparto sí sume 100 %.",
            "Superficie o personas: en proporción a los metros de cada vivienda o al número de personas que viven en ella.",
            "Consumo anual: en proporción al consumo de cada vivienda. Necesita datos fiables, por ejemplo, las "
            "facturas de un año.",
            "Mixto: una parte a partes iguales (por ejemplo, para los servicios comunes) y el resto según la cuota "
            "o el consumo.",
        ]),
        ("Antes de usar el resultado", [
            "Es una simulación. El reparto que vale es el que acuerden los participantes, que se recoge en el acta "
            "o en el acuerdo de reparto y se comunica a la distribuidora eléctrica.",
            "La hoja solo calcula coeficientes fijos. Los variables según el consumo instantáneo o por tramos "
            "horarios necesitan contadores inteligentes y los gestiona la distribuidora o una empresa especializada.",
            "Pregunta a la distribuidora, o a la empresa que tramite la instalación, en qué formato necesita los "
            "coeficientes.",
            "Los datos de ejemplo (12 viviendas con la misma cuota) son ilustrativos. No son datos de tu comunidad.",
            "Cada comunidad tiene sus estatutos: si dudas, consulta con el administrador de fincas o con un abogado.",
        ]),
    ]
    for titulo, lineas in bloques:
        ws.cell(row=fila, column=2, value=titulo).font = f(True, 11, AZUL)
        fila += 1
        for t in lineas:
            c = ws.cell(row=fila, column=2, value=t)
            c.font = f(size=10)
            c.alignment = Alignment(wrap_text=True, vertical="top")
            ws.row_dimensions[fila].height = 15 * max(1, -(-len(t) // 125))
            fila += 1
        fila += 1

    c = ws.cell(row=fila, column=2,
                value="Material de consulta y orientativo. No sustituye el asesoramiento del administrador de "
                      "fincas ni de un profesional.")
    c.font = f(size=9, color=GRIS, italic=True)
    c.alignment = Alignment(wrap_text=True)
    ws.page_setup.fitToWidth = 1
    ws.sheet_properties.pageSetUpPr.fitToPage = True
    ws.page_setup.fitToHeight = 0


def main():
    os.makedirs(m.SALIDA, exist_ok=True)
    wb = Workbook()
    hoja_simulador(wb)
    hoja_instrucciones(wb)
    hoja_listas(wb)
    wb.properties.title = "Simulador de coeficientes de reparto"
    wb.properties.creator = "unautonomo.com"
    wb.properties.subject = "Hoja de consulta para simular el reparto de la energía en el autoconsumo colectivo"
    wb.active = 0
    wb.save(ARCHIVO)
    print(ARCHIVO)


if __name__ == "__main__":
    main()
