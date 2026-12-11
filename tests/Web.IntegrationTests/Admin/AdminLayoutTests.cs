using AngleSharp.Html.Parser;
using Domain.Entities;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>Menú del panel: plegado tras un botón accesible en pantallas estrechas.</summary>
[Collection(SiteCollection.Name)]
public class AdminLayoutTests(SiteFactory factory)
{
    [Theory]
    [InlineData("/admin/articulos")]
    [InlineData("/admin/autores")]
    public async Task El_boton_del_menu_controla_una_navegacion_que_empieza_plegada(string path)
    {
        using var editor = await AdminClient.SignInAsync(factory, AdminRole.Editor);
        using var page = new HtmlParser().ParseDocument(await editor.GetStringAsync(path));

        var toggle = page.QuerySelector("aside button[aria-controls]");
        Assert.NotNull(toggle);
        Assert.Equal("button", toggle.GetAttribute("type"));
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));
        Assert.Equal("Menú", toggle.GetAttribute("aria-label"));
        Assert.Contains("md:hidden", toggle.ClassList);

        var menu = page.GetElementById(toggle.GetAttribute("aria-controls")!);
        Assert.NotNull(menu?.QuerySelector("nav a[href='/admin/autores']"));
        Assert.NotNull(menu.QuerySelector("form[action='/admin/logout']"));
        // Plegado en móvil; en escritorio el contenedor no participa en el diseño.
        Assert.Contains("hidden", menu.ClassList);
        Assert.Contains("md:contents", menu.ClassList);
        Assert.NotNull(page.QuerySelector("script[src*='/js/admin-menu']"));

        // El alto mínimo de pantalla completa dejaba el contenido con altura 0 en móvil.
        var sidebar = page.QuerySelector("aside")!;
        Assert.DoesNotContain("min-h-screen", sidebar.ClassList);
        Assert.Contains("md:min-h-screen", sidebar.ClassList);
    }

    [Theory]
    [InlineData(AdminRole.Editor, true)]
    [InlineData(AdminRole.Autor, false)]
    public async Task Las_bibliotecas_de_medios_estan_en_el_menu_solo_con_permiso(AdminRole role, bool visible)
    {
        using var http = await AdminClient.SignInAsync(factory, role);
        using var page = new HtmlParser().ParseDocument(await http.GetStringAsync("/admin/articulos"));

        Assert.Equal(visible, page.QuerySelector("nav a[href='/admin/imagenes']") is not null);
        Assert.Equal(visible, page.QuerySelector("nav a[href='/admin/documentos']") is not null);
    }
}
