using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Annotations;
using PdfSharp.UniversalAccessibility;

namespace Infrastructure.Solar.Report;

internal readonly record struct TextStyle(XFont Font, XColor Color)
{
    public double LineHeight => Font.Size * 1.36;
}

internal readonly record struct TableCell(string Text, TextStyle Style, bool RightAligned = false, string? Url = null, string? Note = null);

internal readonly record struct ChartBar(XColor Fill, XColor Border);

/// <summary>
/// Hojas A4 etiquetadas: coloca textos, tablas y gráficos de arriba abajo y pasa de página cuando no caben.
/// Los adornos se marcan como artefactos para que el lector de pantalla los salte.
/// </summary>
internal sealed class SolarReportCanvas : IDisposable
{
    public const double Left = 42;
    public const double ContentWidth = PageWidth - 2 * Left;

    private const double PageWidth = 595;
    private const double PageHeight = 842;
    private const double ContentTop = 36;
    private const double ContentBottom = PageHeight - 52;
    private const double CellPadding = 1.5;
    private const double ItemGap = 1;

    private static readonly XPdfFontOptions Embedded = new(PdfFontEncoding.Unicode);

    private readonly PdfDocument _document = new();
    private readonly UAManager _accessibility;
    private readonly Action<SolarReportCanvas, int> _footer;
    private XGraphics _graphics = null!;

    public SolarReportCanvas(string title, string author, Action<SolarReportCanvas, int> footer)
    {
        _footer = footer;
        _document.Info.Title = title;
        _document.Info.Author = author;
        _document.ViewerPreferences.DisplayDocTitle = true;
        _accessibility = UAManager.ForDocument(_document);
        _accessibility.SetDocumentLanguage("es-ES");
        AddPage();
    }

    public double Y { get; private set; }

    public int PageCount { get; private set; }

    private StructureBuilder Structure => _accessibility.StructureBuilder;

    public static TextStyle Style(double size, XColor color, bool bold = false) =>
        new(new XFont(InterFontResolver.Family, size, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular, Embedded), color);

    public byte[] Save()
    {
        _graphics.Dispose();
        using var output = new MemoryStream();
        _document.Save(output, closeStream: false);
        return output.ToArray();
    }

    public void Dispose()
    {
        _graphics.Dispose();
        _document.Dispose();
    }

    public void MoveTo(double y) => Y = y;

    public void Space(double height) => Y += height;

    /// <summary>Pasa de página si lo siguiente no cabe entero.</summary>
    public void Reserve(double height)
    {
        if (Y + height > ContentBottom && Y > ContentTop)
            AddPage();
    }

    public void Artifact(Action draw)
    {
        Structure.BeginArtifact();
        draw();
        Structure.End();
    }

    public void Rectangle(XColor color, double x, double y, double width, double height) =>
        Artifact(() => _graphics.DrawRectangle(new XSolidBrush(color), x, y, width, height));

    public void Line(XColor color, double x1, double x2, double y) =>
        Artifact(() => _graphics.DrawLine(new XPen(color, 0.6), x1, y, x2, y));

    /// <summary>Texto suelto, sin etiquetar ni mover la posición: solo dentro de un artefacto o de una figura.</summary>
    public void DrawText(string text, TextStyle style, double x, double top, XStringAlignment alignment = XStringAlignment.Near) =>
        _graphics.DrawString(text, style.Font, new XSolidBrush(style.Color), x, top + style.Font.Size * 1.02,
            new XStringFormat { Alignment = alignment, LineAlignment = XLineAlignment.BaseLine });

    public void Text(string text, TextStyle style, double x = Left, double width = ContentWidth,
        PdfBlockLevelElementTag tag = PdfBlockLevelElementTag.Paragraph)
    {
        var lines = Wrap(text, style, width);
        Reserve(lines.Count * style.LineHeight);
        Structure.BeginElement(tag);
        Y = DrawLines(lines, style, x, width, Y);
        Structure.End();
    }

    public void List(IReadOnlyList<string> items, TextStyle style)
    {
        const double indent = 12;
        var wrapped = items.Select(i => Wrap(i, style, ContentWidth - indent)).ToList();
        Reserve(wrapped.Sum(l => l.Count) * style.LineHeight + items.Count * ItemGap);

        Structure.BeginElement(PdfBlockLevelElementTag.List);
        foreach (var lines in wrapped)
        {
            Structure.BeginElement(PdfBlockLevelElementTag.ListItem);
            Structure.BeginElement(PdfBlockLevelElementTag.Label);
            DrawText("•", style, Left + 2, Y);
            Structure.End();
            Structure.BeginElement(PdfBlockLevelElementTag.ListBody);
            Y = DrawLines(lines, style, Left + indent, ContentWidth - indent, Y) + ItemGap;
            Structure.End();
            Structure.End();
        }
        Structure.End();
    }

    public void Link(string text, string url, TextStyle style)
    {
        Reserve(style.LineHeight);
        Structure.BeginElement(PdfBlockLevelElementTag.Paragraph);
        Y = DrawLinkedLines(Wrap(text, style, ContentWidth), url, text, style, Left, ContentWidth, Y);
        Structure.End();
    }

    /// <summary>Tabla con encabezados de columna y de fila. Si cambia de página, repite los de columna.</summary>
    public void Table(double x, double[] widths, TableCell[] head, IReadOnlyList<TableCell[]> rows, TextStyle noteStyle, XColor rule)
    {
        Structure.BeginElement(PdfBlockLevelElementTag.Table);
        Row(head, isHead: true);
        foreach (var row in rows)
        {
            if (Y + Height(row) > ContentBottom)
            {
                AddPage();
                Artifact(() => Y = DrawCells(head));
            }
            Row(row, isHead: false);
        }
        Structure.End();

        void Row(TableCell[] cells, bool isHead)
        {
            var bottom = Y + Height(cells);
            Structure.BeginElement(PdfBlockLevelElementTag.TableRow);
            for (var i = 0; i < cells.Length; i++)
            {
                var isHeader = isHead || i == 0;
                Structure.BeginElement(isHeader ? PdfBlockLevelElementTag.TableHeaderCell : PdfBlockLevelElementTag.TableDataCell);
                if (isHeader)
                    SetScope(isHead ? "/Column" : "/Row");
                DrawCell(cells, i);
                Structure.End();
            }
            Structure.End();
            Line(rule, x, x + widths.Sum(), bottom);
            Y = bottom;
        }

        double DrawCells(TableCell[] cells)
        {
            for (var i = 0; i < cells.Length; i++)
                DrawCell(cells, i);
            return Y + Height(cells);
        }

        void DrawCell(TableCell[] cells, int column)
        {
            var cell = cells[column];
            var cellX = x + widths.Take(column).Sum() + CellPadding;
            var width = widths[column] - 2 * CellPadding;
            var lines = Wrap(cell.Text, cell.Style, width);
            var y = cell.Url is { } url
                ? DrawLinkedLines(lines, url, cell.Text, cell.Style, cellX, width, Y + CellPadding)
                : DrawLines(lines, cell.Style, cellX, width, Y + CellPadding, cell.RightAligned, continues: cell.Note is not null);
            if (cell.Note is { } note)
                DrawLines(Wrap(note, noteStyle, width), noteStyle, cellX, width, y);
        }

        double Height(TableCell[] cells) => cells.Select((c, i) =>
            Wrap(c.Text, c.Style, widths[i] - 2 * CellPadding).Count * c.Style.LineHeight
            + (c.Note is { } note ? Wrap(note, noteStyle, widths[i] - 2 * CellPadding).Count * noteStyle.LineHeight : 0)).Max() + 2 * CellPadding;
    }

    /// <summary>
    /// Barras sobre una línea de cero. Cada grupo reparte su hueco entre las series; los valores negativos bajan.
    /// </summary>
    public void BarChart(string description, XRect area, IReadOnlyList<(string? Label, double[] Values)> groups,
        Func<int, double, ChartBar> look, double highest, double lowest, TextStyle labels, XColor axis)
    {
        var bottom = area.Bottom - labels.LineHeight - 2;
        var scale = (bottom - area.Top) / Math.Max(1, highest - lowest);
        var zero = area.Top + highest * scale;
        var slot = area.Width / groups.Count;

        Structure.BeginElement(PdfIllustrationElementTag.Figure, description, area);
        for (var g = 0; g < groups.Count; g++)
        {
            var (label, values) = groups[g];
            var bar = slot * 0.76 / values.Length;
            for (var s = 0; s < values.Length; s++)
            {
                var size = Math.Abs(values[s]) * scale;
                if (size < 0.1)
                    continue;
                var (fill, border) = look(s, values[s]);
                _graphics.DrawRectangle(new XPen(border, 0.4), new XSolidBrush(fill),
                    area.Left + g * slot + slot * 0.12 + s * bar, values[s] < 0 ? zero : zero - size, bar, size);
            }
        }
        _graphics.DrawLine(new XPen(axis, 0.7), area.Left, zero, area.Right, zero);
        for (var g = 0; g < groups.Count; g++)
            if (groups[g].Label is { } label)
                DrawText(label, labels, area.Left + (g + 0.5) * slot, bottom + 2, XStringAlignment.Center);
        Structure.End();
    }

    private void AddPage()
    {
        _graphics?.Dispose();
        var page = _document.AddPage();
        page.Width = XUnit.FromPoint(PageWidth);
        page.Height = XUnit.FromPoint(PageHeight);
        _graphics = XGraphics.FromPdfPage(page);
        Y = ContentTop;
        PageCount++;
        Artifact(() => _footer(this, PageCount));
    }

    private double DrawLines(
        IReadOnlyList<string> lines, TextStyle style, double x, double width, double y, bool rightAligned = false, bool continues = false)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            // El espacio final evita que al copiar o escuchar el texto se junten las palabras de dos líneas.
            var text = !rightAligned && (continues || i < lines.Count - 1) ? lines[i] + " " : lines[i];
            DrawText(text, style, rightAligned ? x + width : x, y, rightAligned ? XStringAlignment.Far : XStringAlignment.Near);
            y += style.LineHeight;
        }
        return y;
    }

    private double DrawLinkedLines(IReadOnlyList<string> lines, string url, string description, TextStyle style, double x, double width, double y)
    {
        var textWidth = Math.Min(width, lines.Max(l => _graphics.MeasureString(l, style.Font).Width));
        var area = _graphics.Transformer.WorldToDefaultPage(new XRect(x, y, textWidth, lines.Count * style.LineHeight));
        Structure.BeginElement(PdfLinkAnnotation.CreateWebLink(new PdfRectangle(area), url), description);
        y = DrawLines(lines, style, x, width, y);
        Structure.End();
        return y;
    }

    /// <summary>Dice al lector de pantalla si un encabezado vale para su columna o para su fila.</summary>
    private void SetScope(string scope)
    {
        var attributes = new PdfDictionary(_document);
        attributes.Elements.SetName("/O", "/Table");
        attributes.Elements.SetName("/Scope", scope);
        Structure.CurrentStructureElement.Elements["/A"] = attributes;
    }

    private List<string> Wrap(string text, TextStyle style, double width)
    {
        var lines = new List<string>();
        var line = string.Empty;
        foreach (var word in text.Split(' '))
        {
            var candidate = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && _graphics.MeasureString(candidate, style.Font).Width > width)
            {
                lines.Add(line);
                candidate = word;
            }
            line = candidate;
        }
        lines.Add(line);
        return lines;
    }
}
