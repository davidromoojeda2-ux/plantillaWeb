using Application.Solar;
using Application.Solar.Presentation;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.UniversalAccessibility;

namespace Infrastructure.Solar.Report;

/// <summary>Maqueta el informe con PDFsharp (ADR-012). Las frases y las cifras le llegan escritas.</summary>
public sealed class SolarReportRenderer : ISolarReportRenderer
{
    private const double Gap = 14;
    private const int FirstYearsColumn = 13;

    // Colores de paginaWeb/Styles/tailwind.css.
    private static readonly XColor Ink = XColor.FromArgb(0x1F, 0x29, 0x33);
    private static readonly XColor Muted = XColor.FromArgb(0x54, 0x65, 0x78);
    private static readonly XColor Rule = XColor.FromArgb(0xE2, 0xE5, 0xEA);
    private static readonly XColor Axis = XColor.FromArgb(0x7B, 0x8A, 0x9C);
    private static readonly XColor Brand = XColor.FromArgb(0x00, 0x35, 0x66);
    private static readonly XColor BrandLink = XColor.FromArgb(0x00, 0x4F, 0x99);
    private static readonly XColor BrandLight = XColor.FromArgb(0xCC, 0xE6, 0xFF);
    private static readonly XColor Accent = XColor.FromArgb(0xFF, 0xC3, 0x00);
    private static readonly XColor AccentInk = XColor.FromArgb(0x66, 0x4E, 0x00);

    static SolarReportRenderer() => GlobalFontSettings.FontResolver ??= new InterFontResolver();

    public byte[] Render(SolarReportContent content)
    {
        // El pie dice «Página 1 de 2»: si el total supuesto no acierta, se dibuja otra vez con el bueno.
        const int usualPages = 2;
        var (file, pages) = Draw(content, usualPages);
        return pages == usualPages ? file : Draw(content, pages).File;
    }

    private static (byte[] File, int Pages) Draw(SolarReportContent content, int totalPages)
    {
        var styles = new Styles();
        using var canvas = new SolarReportCanvas(
            $"Estimación solar de {SolarTexts.SiteName}", SolarTexts.SiteName, (c, page) => Footer(c, styles, content, page, totalPages));
        var proposals = content.Estimate.Proposals;

        Header(canvas, styles, content);
        Answers(canvas, styles, content.Answers);
        Result(canvas, styles, proposals);
        Months(canvas, styles, proposals);
        Questions(canvas, styles, content);
        Balance(canvas, styles, proposals);
        Assumptions(canvas, styles, content);

        return (canvas.Save(), canvas.PageCount);
    }

    private static void Header(SolarReportCanvas canvas, Styles styles, SolarReportContent content)
    {
        canvas.Rectangle(Accent, SolarReportCanvas.Left, canvas.Y, 36, 3);
        canvas.Space(9);
        canvas.Text($"Estimación solar de {SolarTexts.SiteName}", styles.Title, tag: PdfBlockLevelElementTag.Heading1);
        canvas.Space(3);
        canvas.Text(content.Estimate.Intro, styles.Body);
        canvas.Text($"Emitida el {content.IssuedOn} con los parámetros {content.ParametersVersion}. {content.Review ?? "Cifras sin revisar: es una vista previa."}", styles.Note);
    }

    private static void Answers(SolarReportCanvas canvas, Styles styles, IReadOnlyList<SolarReportAnswer> answers)
    {
        Heading(canvas, styles, "Tus respuestas", 60);

        // Dos tablas, una al lado de la otra, para que ocupe la mitad.
        var half = (answers.Count + 1) / 2;
        const double width = (SolarReportCanvas.ContentWidth - Gap) / 2;
        SideBySide(canvas,
            () => Column(SolarReportCanvas.Left, answers.Take(half)),
            () => Column(SolarReportCanvas.Left + width + Gap, answers.Skip(half)));

        void Column(double x, IEnumerable<SolarReportAnswer> part) => canvas.Table(
            x, [width * 0.54, width * 0.46],
            [new("Dato", styles.Head), new("Respuesta", styles.Head)],
            part.Select(a => new TableCell[] { new(a.Label, styles.Body), new(a.Value, styles.Strong) }).ToList(),
            styles.Note, Rule);
    }

    private static void Result(SolarReportCanvas canvas, Styles styles, IReadOnlyList<SolarProposalResponse> proposals)
    {
        Heading(canvas, styles, "El resultado", 170);

        (string Label, Func<SolarProposalResponse, (string Value, string Note)> Read)[] figures =
        [
            ("Ahorro al año", p => (p.Saving, p.SavingNote)),
            ("Amortización", p => (p.Payback, p.PaybackNote)),
            ("Inversión", p => (p.Investment, p.InvestmentNote)),
            ("Instalación", p => (p.Size, p.Panels))
        ];

        const double labelWidth = 92;
        const double valueWidth = 160;
        if (proposals is [var only])
            canvas.Table(
                SolarReportCanvas.Left, [labelWidth, valueWidth, SolarReportCanvas.ContentWidth - labelWidth - valueWidth],
                [new("Cifra", styles.Head), new(only.Title, styles.Head), new("Detalle", styles.Head)],
                figures.Select(f => (f.Label, Figure: f.Read(only))).Select(f => new TableCell[]
                {
                    new(f.Label, styles.Body), new(f.Figure.Value, styles.Figure), new(f.Figure.Note, styles.Note)
                }).ToList(),
                styles.Note, Rule);
        else
            canvas.Table(
                SolarReportCanvas.Left,
                [labelWidth, .. proposals.Select(_ => (SolarReportCanvas.ContentWidth - labelWidth) / proposals.Count)],
                [new("Cifra", styles.Head), .. proposals.Select(p => new TableCell(p.Title, styles.Head))],
                figures.Select(f => (TableCell[])
                [
                    new(f.Label, styles.Body),
                    .. proposals.Select(p => new TableCell(f.Read(p).Value, styles.Figure, Note: f.Read(p).Note))
                ]).ToList(),
                styles.Note, Rule);

        canvas.Space(6);
        canvas.List(proposals.SelectMany(p => Notes(p).Select(text => Named(p, text))).Distinct().ToList(), styles.Body);

        foreach (var (proposal, aid) in proposals.Where(p => p.Aid is not null).Select(p => (p, p.Aid!)))
        {
            canvas.Space(3);
            canvas.Text(Named(proposal, $"Ayuda que no está incluida en las cifras: {aid.Name}. {aid.Amount}. {aid.Payback} {aid.Validity}"), styles.Body);
        }

        string Named(SolarProposalResponse proposal, string text) => proposals.Count > 1 ? $"{proposal.Title}: {text}" : text;

        // Las mismas frases que la página; la tabla de qué pesa más no cabe y queda solo su frase.
        static IEnumerable<string> Notes(SolarProposalResponse proposal) => new[]
        {
            $"{proposal.Coverage}.",
            proposal.PaybackDelay,
            proposal.Sensitivity?.Headline,
            proposal.Quote is { } quote ? $"{quote.Price} {quote.Reference} {quote.Verdict}" : null,
            proposal.BatteryBreakEven
        }.OfType<string>().Concat(proposal.Warnings);
    }

    private static void Months(SolarReportCanvas canvas, Styles styles, IReadOnlyList<SolarProposalResponse> proposals)
    {
        const double height = 195;
        Heading(canvas, styles, "Producción y consumo por mes", height + 14);

        var months = proposals[0].Months;
        var highest = proposals.SelectMany(p => p.Months).Max(m => Math.Max(m.Production, m.Consumption));
        double[] widths = proposals.Count == 1 ? [68, 72, 72] : [64, 62, 62, 62];
        var chartWidth = SolarReportCanvas.ContentWidth - widths.Sum() - Gap;

        Charts(canvas, styles, proposals, chartWidth, height - 14, (proposal, area) => canvas.BarChart(
            $"Gráfico de barras{Of(proposals, proposal)}: producción y consumo de cada mes. Los datos están en la tabla siguiente.",
            area,
            proposal.Months.Select(m => ((string?)m.Name[..3], new[] { m.Production, m.Consumption })).ToList(),
            (series, _) => series == 0 ? new ChartBar(Accent, AccentInk) : new ChartBar(Brand, Brand),
            highest, 0, styles.Axis, Axis),
            [(Accent, "Producción"), (Brand, "Consumo")],
            () => canvas.Table(
                SolarReportCanvas.Left + chartWidth + Gap, widths,
                [
                    new("Mes", styles.Head), new("Consumo", styles.Head, true),
                    .. proposals.Select(p => new TableCell(proposals.Count == 1 ? "Producción" : $"Prod. {p.Title.ToLowerInvariant()}", styles.Head, true))
                ],
                months.Select((m, i) => (TableCell[])
                [
                    new(m.Name, styles.Body), new(m.ConsumptionText, styles.Body, true),
                    .. proposals.Select(p => new TableCell(p.Months[i].ProductionText, styles.Body, true))
                ]).ToList(),
                styles.Note, Rule));
    }

    private static void Balance(SolarReportCanvas canvas, Styles styles, IReadOnlyList<SolarProposalResponse> proposals)
    {
        const double height = 205;
        Heading(canvas, styles, "Saldo acumulado en 25 años, caso central", height + 14);

        var years = proposals[0].Years;
        var highest = (double)Math.Max(0, proposals.SelectMany(p => p.Years).Max(y => y.Balance));
        var lowest = (double)Math.Min(0, proposals.SelectMany(p => p.Years).Min(y => y.Balance));
        double[] widths = [26, .. proposals.Select(_ => proposals.Count == 1 ? 66.0 : 58.0)];
        const double between = 8;
        var chartWidth = SolarReportCanvas.ContentWidth - 2 * widths.Sum() - between - Gap;
        var tableX = SolarReportCanvas.Left + chartWidth + Gap;

        Charts(canvas, styles, proposals, chartWidth, height - 14, (proposal, area) => canvas.BarChart(
            $"Gráfico de barras{Of(proposals, proposal)}: saldo acumulado de cada año durante 25 años, caso central. Los datos están en las tablas siguientes.",
            area,
            proposal.Years.Select(y => (y.Year % 5 == 0 ? y.Year.ToString() : null, new[] { (double)y.Balance })).ToList(),
            (_, value) => value < 0 ? new ChartBar(BrandLight, BrandLink) : new ChartBar(Brand, Brand),
            highest, lowest, styles.Axis, Axis),
            [(BrandLight, "Por recuperar"), (Brand, "Ganado")],
            () => SideBySide(canvas,
                () => Column(tableX, years.Take(FirstYearsColumn)),
                () => Column(tableX + widths.Sum() + between, years.Skip(FirstYearsColumn))));

        foreach (var proposal in proposals)
        {
            var changes = proposal.Years.Where(y => y is { Year: > 0, Note: not null }).Select(y => $"Año {y.Year}: {y.Note!.ToLowerInvariant()}").ToList();
            if (changes.Count > 0)
                canvas.Text((proposals.Count > 1 ? $"{proposal.Title}. " : string.Empty) + $"{string.Join(". ", changes)}.", styles.Note);
        }

        void Column(double x, IEnumerable<SolarYearResponse> part) => canvas.Table(
            x, widths,
            [new("Año", styles.Head), .. proposals.Select(p => new TableCell(proposals.Count == 1 ? "Saldo" : p.Title, styles.Head, true))],
            part.Select(y => (TableCell[])
            [
                new(y.Year.ToString(), styles.Body),
                .. proposals.Select(p => new TableCell(p.Years[y.Year].BalanceText, styles.Body, true))
            ]).ToList(),
            styles.Note, Rule);
    }

    private static void Assumptions(SolarReportCanvas canvas, Styles styles, SolarReportContent content)
    {
        Heading(canvas, styles, "Supuestos y fuentes", 80);
        canvas.Table(
            SolarReportCanvas.Left, [164, 118, 170, 59],
            [new("Supuesto", styles.Head), new("Valor", styles.Head), new("Fuente", styles.Head), new("Consultado", styles.Head)],
            content.Assumptions.Select(a => new TableCell[]
            {
                new(a.Label, styles.Body), new(a.Value, styles.Body),
                new(a.Source, a.SourceUrl is null ? styles.Body : styles.Link, Url: a.SourceUrl),
                new(a.CheckedOn ?? "—", styles.Body)
            }).ToList(),
            styles.Note, Rule);
        canvas.Space(4);
        canvas.Link(content.Estimate.Attribution, content.Estimate.AttributionUrl, styles.Link);
    }

    private static void Questions(SolarReportCanvas canvas, Styles styles, SolarReportContent content)
    {
        Heading(canvas, styles, "Preguntas para el instalador", 96);
        canvas.List(content.InstallerQuestions, styles.Body);
        canvas.Space(3);
        canvas.Text(content.Estimate.Disclaimer, styles.Strong);
    }

    private static void Footer(SolarReportCanvas canvas, Styles styles, SolarReportContent content, int page, int totalPages)
    {
        const double top = 800;
        const double right = SolarReportCanvas.Left + SolarReportCanvas.ContentWidth;
        var preview = content.IsPreview ? "Cifras sin revisar · " : string.Empty;
        canvas.DrawText($"{preview}Emitido el {content.IssuedOn} · Parámetros {content.ParametersVersion}", styles.Footer, SolarReportCanvas.Left, top);
        canvas.DrawText($"Página {page} de {totalPages}", styles.Footer, right, top, XStringAlignment.Far);
        canvas.DrawText(content.CalculatorUrl, styles.Footer, SolarReportCanvas.Left, top + styles.Footer.LineHeight);
    }

    private static void Heading(SolarReportCanvas canvas, Styles styles, string text, double nextHeight)
    {
        canvas.Space(8);
        canvas.Reserve(styles.Heading.LineHeight + nextHeight);
        canvas.Text(text, styles.Heading, tag: PdfBlockLevelElementTag.Heading2);
        canvas.Space(2);
    }

    /// <summary>Un gráfico por propuesta, apilados a la izquierda, con su leyenda; la tabla va a la derecha.</summary>
    private static void Charts(SolarReportCanvas canvas, Styles styles, IReadOnlyList<SolarProposalResponse> proposals, double width, double height,
        Action<SolarProposalResponse, XRect> draw, (XColor Color, string Text)[] legend, Action table) => SideBySide(canvas,
        () =>
        {
            canvas.Artifact(() =>
            {
                var x = SolarReportCanvas.Left + 9;
                foreach (var (_, text) in legend)
                {
                    canvas.DrawText(text, styles.Axis, x, canvas.Y);
                    x += 76;
                }
            });
            for (var i = 0; i < legend.Length; i++)
                canvas.Rectangle(legend[i].Color, SolarReportCanvas.Left + i * 76, canvas.Y + 2.5, 6, 6);
            canvas.Space(styles.Axis.LineHeight + 3);

            var each = (height - styles.Axis.LineHeight - 3) / proposals.Count;
            foreach (var proposal in proposals)
            {
                var top = canvas.Y;
                if (proposals.Count > 1)
                    canvas.Text(proposal.Title, styles.Strong, width: width);
                draw(proposal, new XRect(SolarReportCanvas.Left, canvas.Y, width, top + each - canvas.Y - 4));
                canvas.MoveTo(top + each);
            }
        },
        table);

    private static void SideBySide(SolarReportCanvas canvas, Action left, Action right)
    {
        var top = canvas.Y;
        left();
        var leftBottom = canvas.Y;
        canvas.MoveTo(top);
        right();
        canvas.MoveTo(Math.Max(leftBottom, canvas.Y));
    }

    private static string Of(IReadOnlyList<SolarProposalResponse> proposals, SolarProposalResponse proposal) =>
        proposals.Count > 1 ? $", {proposal.Title.ToLowerInvariant()}" : string.Empty;

    private sealed class Styles
    {
        public TextStyle Title { get; } = SolarReportCanvas.Style(19, Brand, bold: true);
        public TextStyle Heading { get; } = SolarReportCanvas.Style(12, Brand, bold: true);
        public TextStyle Figure { get; } = SolarReportCanvas.Style(11.5, Brand, bold: true);
        public TextStyle Head { get; } = SolarReportCanvas.Style(9, Muted, bold: true);
        public TextStyle Body { get; } = SolarReportCanvas.Style(9, Ink);
        public TextStyle Strong { get; } = SolarReportCanvas.Style(9, Ink, bold: true);
        public TextStyle Note { get; } = SolarReportCanvas.Style(9, Muted);
        public TextStyle Link { get; } = SolarReportCanvas.Style(9, BrandLink);
        public TextStyle Axis { get; } = SolarReportCanvas.Style(9, Muted);
        public TextStyle Footer { get; } = SolarReportCanvas.Style(8, Muted);
    }
}
