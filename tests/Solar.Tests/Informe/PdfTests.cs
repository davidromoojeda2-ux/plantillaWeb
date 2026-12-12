using Application.Solar;
using Domain.Solar;
using Infrastructure.Solar.Report;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Tokens;
using static Solar.Tests.Informe.InformeDePrueba;

namespace Solar.Tests.Informe;

/// <summary>El PDF tal como se entrega: se abre y se lee de nuevo (cambio calculadora-solar-pdf).</summary>
public class PdfTests
{
    private const double Margen = 36;

    private static async Task<(PdfDocument Pdf, SolarReportContent Contenido)> Abrir(EstimateSolarSavingsQuery respuestas, bool firmadas = true)
    {
        var espia = new GeneradorEspia();
        await Generar(respuestas, espia, firmadas: firmadas, exigeFirma: firmadas);
        return (PdfDocument.Open(new SolarReportRenderer().Render(espia.Contenido!)), espia.Contenido!);
    }

    public static TheoryData<string, EstimateSolarSavingsQuery, int> Informes() => new()
    {
        { "corriente", Corriente, 2 },
        { "con batería", Corriente with { Battery = BatteryChoice.With }, 2 },
        { "con presupuesto", Corriente with { Panels = 5, Quote = 7_250.5m, RoofAreaM2 = 20, ShadePercent = 10, MeetsAidRequirements = true }, 2 },
        { "comparación", Corriente with { Battery = BatteryChoice.Compare }, 3 },
        { "peor caso", PeorCaso, 3 }
    };

    [Theory]
    [MemberData(nameof(Informes))]
    public async Task Cabe_en_sus_paginas_sin_salirse_ni_solaparse(string caso, EstimateSolarSavingsQuery respuestas, int maximo)
    {
        using var pdf = (await Abrir(respuestas)).Pdf;

        Assert.InRange(pdf.NumberOfPages, 2, maximo);
        foreach (var pagina in pdf.GetPages())
        {
            Assert.Equal((595, 842), ((int)pagina.Width, (int)pagina.Height));
            var palabras = pagina.GetWords().ToList();
            Assert.All(palabras, p => Assert.True(
                p.BoundingBox.Left >= Margen && p.BoundingBox.Right <= pagina.Width - Margen
                && p.BoundingBox.Bottom >= 20 && p.BoundingBox.Top <= pagina.Height - 20,
                $"{caso}, página {pagina.Number}: «{p.Text}» se sale."));

            for (var i = 0; i < palabras.Count; i++)
                for (var j = i + 1; j < palabras.Count; j++)
                    Assert.False(SeSolapan(palabras[i].BoundingBox, palabras[j].BoundingBox),
                        $"{caso}, página {pagina.Number}: «{palabras[i].Text}» pisa «{palabras[j].Text}».");
        }
    }

    [Theory]
    [MemberData(nameof(Informes))]
    public async Task Dice_todo_lo_que_dice_la_pagina(string caso, EstimateSolarSavingsQuery respuestas, int maximo)
    {
        var (pdf, contenido) = await Abrir(respuestas);
        using var _ = pdf;
        Assert.InRange(pdf.NumberOfPages, 1, maximo);
        var texto = SinEspacios(string.Concat(pdf.GetPages().SelectMany(p => p.Letters).Select(l => l.Value)));
        var estimacion = contenido.Estimate;

        string[] esperado =
        [
            estimacion.Intro, estimacion.Attribution, estimacion.Disclaimer, contenido.Review!, .. contenido.InstallerQuestions,
            .. contenido.Answers.SelectMany(a => new[] { a.Label, a.Value }),
            .. contenido.Assumptions.SelectMany(a => new[] { a.Label, a.Value, a.Source, a.CheckedOn ?? "" }),
            .. estimacion.Proposals.SelectMany(p => (string[])
            [
                p.Title, p.Saving, p.SavingNote, p.Payback, p.PaybackNote, p.Investment, p.InvestmentNote, p.Size, p.Panels, p.Coverage, .. p.Warnings,
                p.PaybackDelay ?? "", p.Sensitivity?.Headline ?? "", p.BatteryBreakEven ?? "",
                p.Quote?.Price ?? "", p.Quote?.Reference ?? "", p.Quote?.Verdict ?? "",
                .. p.Months.SelectMany(m => new[] { m.Name, m.ProductionText, m.ConsumptionText }),
                .. p.Years.Select(y => y.BalanceText),
                p.Aid?.Name ?? "", p.Aid?.Amount ?? "", p.Aid?.Payback ?? "", p.Aid?.Validity ?? ""
            ])
        ];
        Assert.All(esperado, frase => Assert.True(texto.Contains(SinEspacios(frase)), $"{caso}: falta «{frase}»."));
        Assert.DoesNotContain('�', texto);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cada_pagina_lleva_fecha_version_direccion_y_numero(bool firmadas)
    {
        var (pdf, contenido) = await Abrir(Corriente, firmadas);
        using var _ = pdf;

        foreach (var pagina in pdf.GetPages())
        {
            var texto = SinEspacios(string.Concat(pagina.Letters.Select(l => l.Value)));
            Assert.Contains(SinEspacios(contenido.IssuedOn), texto);
            Assert.Contains(contenido.ParametersVersion, texto);
            Assert.Contains(Direccion, texto);
            Assert.Contains($"Página{pagina.Number}de{pdf.NumberOfPages}", texto);
            Assert.Equal(!firmadas, texto.Contains("Cifrassinrevisar"));
        }
    }

    [Fact]
    public async Task Esta_etiquetado_en_espanol_y_describe_los_graficos()
    {
        using var pdf = (await Abrir(PeorCaso)).Pdf;
        var catalogo = pdf.Structure.Catalog.CatalogDictionary;

        Assert.Equal("es-ES", Texto(pdf, catalogo, "Lang"));
        Assert.Equal("Estimación solar de unautonomo", pdf.Information.Title);
        Assert.True(((BooleanToken)Valor(pdf, (DictionaryToken)Valor(pdf, catalogo, "MarkInfo")!, "Marked")!).Data);
        Assert.True(((BooleanToken)Valor(pdf, (DictionaryToken)Valor(pdf, catalogo, "ViewerPreferences")!, "DisplayDocTitle")!).Data);

        var elementos = Elementos(pdf, Valor(pdf, catalogo, "StructTreeRoot")).ToList();
        var etiquetas = elementos.Select(e => ((NameToken)Valor(pdf, e, "S")!).Data).ToList();
        Assert.Single(etiquetas, "H1");
        Assert.Equal(6, etiquetas.Count(e => e == "H2"));
        Assert.Equal(4, etiquetas.Count(e => e == "Figure"));
        Assert.True(etiquetas.IndexOf("H1") < etiquetas.IndexOf("H2"));
        Assert.All(elementos.Where((_, i) => etiquetas[i] == "Figure"), f => Assert.StartsWith("Gráfico de barras", Texto(pdf, f, "Alt")));
        Assert.Contains("L", etiquetas);

        var encabezados = elementos.Where((_, i) => etiquetas[i] == "TH").ToList();
        Assert.NotEmpty(encabezados);
        Assert.All(encabezados, th =>
            Assert.Contains(((NameToken)Valor(pdf, (DictionaryToken)Valor(pdf, th, "A")!, "Scope")!).Data, new[] { "Column", "Row" }));
    }

    [Fact]
    public async Task Solo_usa_las_fuentes_propias()
    {
        using var pdf = (await Abrir(Corriente)).Pdf;

        Assert.All(pdf.GetPages().SelectMany(p => p.Letters), l => Assert.Contains("Inter", l.FontName));
    }

    [Fact]
    public async Task Es_ligero_y_aguanta_peticiones_simultaneas()
    {
        var espia = new GeneradorEspia();
        await Generar(PeorCaso, espia);
        var generador = new SolarReportRenderer();

        var informes = new byte[40][];
        Parallel.For(0, informes.Length, i => informes[i] = generador.Render(espia.Contenido!));

        Assert.All(informes, i => Assert.InRange(i.Length, 10_000, 300_000));
    }

    private static string SinEspacios(string texto) => string.Concat(texto.Where(c => !char.IsWhiteSpace(c)));

    private static bool SeSolapan(PdfRectangle a, PdfRectangle b) =>
        Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left) > 0.5 && Math.Min(a.Top, b.Top) - Math.Max(a.Bottom, b.Bottom) > 0.5;

    private static IToken? Resuelto(PdfDocument pdf, IToken? token) =>
        token is IndirectReferenceToken referencia ? pdf.Structure.GetObject(referencia.Data).Data : token;

    private static IToken? Valor(PdfDocument pdf, DictionaryToken diccionario, string clave) =>
        diccionario.Data.TryGetValue(clave, out var token) ? Resuelto(pdf, token) : null;

    private static string? Texto(PdfDocument pdf, DictionaryToken diccionario, string clave) => Valor(pdf, diccionario, clave) switch
    {
        StringToken s => s.Data,
        HexToken h => h.Data,
        _ => null
    };

    /// <summary>Elementos de la estructura en orden de lectura.</summary>
    private static IEnumerable<DictionaryToken> Elementos(PdfDocument pdf, IToken? nodo)
    {
        switch (Resuelto(pdf, nodo))
        {
            case ArrayToken lista:
                foreach (var hijo in lista.Data.SelectMany(h => Elementos(pdf, h)))
                    yield return hijo;
                break;
            case DictionaryToken elemento:
                if (elemento.Data.ContainsKey("S"))
                    yield return elemento;
                foreach (var hijo in Elementos(pdf, Valor(pdf, elemento, "K")))
                    yield return hijo;
                break;
        }
    }
}
