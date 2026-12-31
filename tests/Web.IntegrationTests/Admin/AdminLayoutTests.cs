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

        // El menú tiene su propio scroll. Sin «relative», sus textos solo para lectores de pantalla se colocan respecto a la página y la
        // alargan: al bajar aparecía un hueco vacío bajo el panel.
        var nav = menu.QuerySelector("nav")!;
        Assert.Contains("overflow-y-auto", nav.ClassList);
        Assert.Contains("relative", nav.ClassList);
    }

    [Fact]
    public async Task El_menu_agrupa_las_pantallas_y_marca_la_actual_con_sus_migas()
    {
        using var admin = await AdminClient.SignInAsync(factory, AdminRole.Administrador);
        using var page = new HtmlParser().ParseDocument(await admin.GetStringAsync("/admin/articulos"));

        var headings = page.QuerySelectorAll("nav[aria-label='Menú del panel'] .admin-nav-heading").Select(h => h.TextContent.Trim());
        Assert.Equal(["General", "Contenido", "Operación", "Sitio público"], headings);
        foreach (var url in new[] { "/admin/secciones", "/admin/imagenes", "/admin/documentos", "/admin/autores", "/admin/redirecciones",
                     "/admin/publicidad", "/admin/claves-api", "/admin/usuarios", "/admin/auditoria", "/admin/trabajos", "/admin/ajustes", "/admin/seo" })
            Assert.NotNull(page.QuerySelector($"nav a[href='{url}']"));

        Assert.Equal("/admin/articulos", page.QuerySelector("nav a[aria-current='page']")?.GetAttribute("href"));
        Assert.Equal("Panel/Artículos", string.Concat(page.QuerySelectorAll("nav[aria-label='Migas'] li").Select(li => li.TextContent.Trim())));
        Assert.Null(page.QuerySelector("aside select")); // «Sitio activo» es un texto fijo
    }

    [Fact]
    public async Task El_editor_va_a_pantalla_completa_con_el_token_para_subir_imagenes()
    {
        using var admin = await AdminClient.SignInAsync(factory, AdminRole.Administrador);
        using var page = new HtmlParser().ParseDocument(await admin.GetStringAsync("/admin/articulos/nuevo"));

        Assert.Null(page.QuerySelector("aside nav"));
        Assert.NotNull(page.QuerySelector("input[name='__RequestVerificationToken']"));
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
