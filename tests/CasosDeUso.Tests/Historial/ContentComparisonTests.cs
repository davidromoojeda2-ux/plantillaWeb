using Application.History;
using Domain.ContentBlocks;
using Domain.ValueObjects;

namespace CasosDeUso.Tests.Historial;

public class ContentComparisonTests
{
    private static ContentParagraphBlock P(string text, string? html = null) => new() { Text = RichText.Create(html ?? text, text) };

    private static ContentHeadingBlock H(string text) => new() { Text = PlainText.Create(text) };

    private static string Summary(IReadOnlyList<BlockChange> changes) =>
        string.Join(' ', changes.Select(c => c.Kind switch
        {
            ChangeKind.Igual => "=", ChangeKind.Anadido => "+", ChangeKind.Quitado => "-", ChangeKind.Formato => "f", _ => "~"
        }));

    [Fact]
    public void Señala_las_palabras_que_cambian_dentro_de_un_parrafo()
    {
        var change = Assert.Single(ContentComparison.Compare(
            [P("La batería dura diez años de media")], [P("La batería dura quince años de media")]));

        Assert.Equal(ChangeKind.Modificado, change.Kind);
        Assert.Equal(
            [("La batería dura ", ChangeKind.Igual), ("diez", ChangeKind.Quitado), ("quince", ChangeKind.Anadido), (" años de media", ChangeKind.Igual)],
            change.Parts.Select(p => (p.Text, p.Kind)));
    }

    [Fact]
    public void Un_bloque_insertado_no_marca_los_demas()
    {
        var changes = ContentComparison.Compare([H("Uno"), P("Dos"), P("Tres")], [H("Uno"), P("Nuevo del todo"), P("Dos"), P("Tres")]);
        Assert.Equal("= + = =", Summary(changes));
    }

    [Fact]
    public void Lo_que_no_se_parece_sale_quitado_y_añadido()
    {
        var changes = ContentComparison.Compare([P("Ayudas autonómicas"), P("Final")], [P("Mantenimiento de inversores"), H("Final")]);
        Assert.Equal("- - + +", Summary(changes));
    }

    [Fact]
    public void Un_enlace_distinto_con_el_mismo_texto_es_un_cambio_de_formato()
    {
        var changes = ContentComparison.Compare(
            [P("Mira la guía", "Mira la <a href=\"/a\">guía</a>")], [P("Mira la guía", "Mira la <a href=\"/b\">guía</a>")]);
        Assert.Equal("f", Summary(changes));
    }

    [Fact]
    public void Reconstruye_los_dos_textos_con_muchos_cambios()
    {
        var random = new Random(7);
        string[] words = ["sol", "placa", "red", "casa", "luz", "kilovatio"];
        string Sentence() => string.Join(' ', Enumerable.Range(0, 12).Select(_ => words[random.Next(words.Length)]));
        for (var round = 0; round < 200; round++)
        {
            string[] before = [.. Enumerable.Range(0, random.Next(6)).Select(_ => Sentence())];
            string[] after = [.. before.Where(_ => random.Next(3) > 0).Concat([Sentence()]).OrderBy(_ => random.Next())];

            var changes = ContentComparison.Compare([.. before.Select(t => P(t))], [.. after.Select(t => P(t))]);

            Assert.Equal(before, Side(changes, ChangeKind.Quitado));
            Assert.Equal(after, Side(changes, ChangeKind.Anadido));
        }

        // Cada lado se obtiene con lo igual y lo suyo; un bloque entero del otro lado no cuenta.
        static string[] Side(IReadOnlyList<BlockChange> changes, ChangeKind own) =>
        [
            .. changes.Where(c => c.Kind is ChangeKind.Igual or ChangeKind.Modificado or ChangeKind.Formato || c.Kind == own)
                .Select(c => string.Concat(c.Parts.Where(p => p.Kind == ChangeKind.Igual || p.Kind == own).Select(p => p.Text)))
        ];
    }
}
