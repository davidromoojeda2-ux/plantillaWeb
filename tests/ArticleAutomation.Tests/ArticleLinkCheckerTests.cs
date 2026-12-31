using System.Net;
using System.Net.Sockets;
using System.Text;
using Infrastructure.Links;

namespace ArticleAutomation.Tests;

public class ArticleLinkCheckerTests
{
    [Fact]
    public async Task Marca_los_enlaces_404_como_caidos()
    {
        var handler = new StubHttpMessageHandler(request =>
            request.RequestUri!.AbsolutePath == "/roto"
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : new HttpResponseMessage(HttpStatusCode.OK));

        var checker = new ArticleLinkChecker(new HttpClient(handler));

        var results = await checker.CheckAsync(
            ["https://example.com/roto", "https://example.com/ok"],
            new Uri("https://example.com/"));

        Assert.True(results.Single(r => r.Url.Contains("/roto")).IsBroken);
        Assert.False(results.Single(r => r.Url.Contains("/ok")).IsBroken);
    }

    [Fact]
    public async Task Reintenta_con_GET_cuando_HEAD_no_esta_permitido()
    {
        var handler = new StubHttpMessageHandler(request =>
            request.Method == HttpMethod.Head
                ? new HttpResponseMessage(HttpStatusCode.MethodNotAllowed)
                : new HttpResponseMessage(HttpStatusCode.OK));

        var checker = new ArticleLinkChecker(new HttpClient(handler));

        var results = await checker.CheckAsync(
            ["https://example.com/recurso"],
            new Uri("https://example.com/"));

        var result = Assert.Single(results);
        Assert.False(result.IsBroken);
        Assert.Equal((int)HttpStatusCode.OK, result.StatusCode);
    }

    [Fact]
    public async Task Resuelve_enlaces_relativos_contra_la_url_base()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var checker = new ArticleLinkChecker(new HttpClient(handler));

        var results = await checker.CheckAsync(
            ["/articulos/otro"],
            new Uri("https://midominio.com/"));

        var result = Assert.Single(results);
        Assert.Equal("https://midominio.com/articulos/otro", result.Url);
    }

    [Fact]
    public async Task No_comprueba_hosts_privados_ajenos_al_sitio()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var checker = new ArticleLinkChecker(new HttpClient(handler));

        var results = await checker.CheckAsync(
            ["http://192.168.1.10/panel", "http://localhost:9999/otro"],
            new Uri("https://midominio.com/"));

        Assert.Empty(results);
    }

    [Theory]
    [InlineData("http://0.0.0.0/")]
    [InlineData("http://127.0.0.2/")]
    [InlineData("http://100.64.0.1/")]
    [InlineData("http://[::1]/")]
    [InlineData("http://[::ffff:10.0.0.1]/")]
    [InlineData("http://[fd00::1]/")]
    public async Task No_comprueba_direcciones_reservadas(string url)
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));

        Assert.Empty(await new ArticleLinkChecker(new HttpClient(handler)).CheckAsync([url], new Uri("https://midominio.com/")));
    }

    [Fact]
    public async Task Un_nombre_que_apunta_a_la_red_interna_no_recibe_la_peticion()
    {
        // El nombre de este equipo apunta a una dirección suya, como lo haría un dominio preparado para llegar a la red interna.
        using var listener = new TcpListener(IPAddress.Any, 0);
        listener.Start();
        using var http = new HttpClient(ArticleLinkChecker.CreateHandler(allowLoopback: false));

        var result = Assert.Single(await new ArticleLinkChecker(http).CheckAsync(
            [$"http://{Dns.GetHostName()}:{Port(listener)}/"], new Uri("https://midominio.com/")));

        Assert.False(listener.Pending());
        Assert.Equal("sin-respuesta", result.Status);
    }

    [Fact]
    public async Task En_desarrollo_el_sitio_de_este_equipo_se_comprueba()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var served = ServeOnceAsync(listener, "HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        using var http = new HttpClient(ArticleLinkChecker.CreateHandler(allowLoopback: true));

        var result = Assert.Single(await new ArticleLinkChecker(http).CheckAsync(
            ["/articulos/uno"], new Uri($"http://localhost:{Port(listener)}/")));

        await served;
        Assert.Equal(200, result.StatusCode);
    }

    [Fact]
    public async Task La_direccion_del_sitio_no_abre_la_red_interna()
    {
        // La dirección del sitio la dice el navegador al abrir el panel: quien la cambie no puede llegar así a otro servicio.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var http = new HttpClient(ArticleLinkChecker.CreateHandler(allowLoopback: false));

        var result = Assert.Single(await new ArticleLinkChecker(http).CheckAsync(
            ["/panel"], new Uri($"http://127.0.0.1:{Port(listener)}/")));

        Assert.False(listener.Pending());
        Assert.Equal("sin-respuesta", result.Status);
    }

    [Fact]
    public async Task Una_cookie_de_una_web_no_pasa_a_la_siguiente_comprobacion()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        const string response = "HTTP/1.1 200 OK\r\nSet-Cookie: quien=ana\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";
        using var http = new HttpClient(ArticleLinkChecker.CreateHandler(allowLoopback: true));
        var site = new Uri($"http://localhost:{Port(listener)}/");

        List<string> requests = [];
        foreach (var path in new[] { "/uno", "/dos" })
        {
            var served = ServeOnceAsync(listener, response);
            await new ArticleLinkChecker(http).CheckAsync([path], site);
            requests.Add(await served);
        }

        Assert.DoesNotContain("quien=ana", requests[1]);
    }

    [Theory]
    [InlineData("//")]
    [InlineData("//[")]
    [InlineData("https://\u200D.example/")]
    [InlineData("https://\uFFFD.example/")]
    public async Task Una_redireccion_ilegible_no_impide_comprobar_los_demas_enlaces(string location)
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath != "/a") return new HttpResponseMessage(HttpStatusCode.OK);
            var response = new HttpResponseMessage(HttpStatusCode.Found);
            if (Uri.TryCreate(location, UriKind.Absolute, out var uri)) response.Headers.Location = uri;
            else response.Headers.TryAddWithoutValidation("Location", location);
            return response;
        });

        var results = await new ArticleLinkChecker(new HttpClient(handler)).CheckAsync(
            ["https://example.com/a", "http://\u00AD.es/", "https://example.com/b"], new Uri("https://midominio.com/"));

        Assert.Equal("ok", results.Single(r => r.Url.EndsWith("/b", StringComparison.Ordinal)).Status);
    }

    [Theory]
    [InlineData("http://10.0.0.5/panel")]
    [InlineData("http://localhost:9999/panel")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    [InlineData("file:///etc/passwd")]
    public async Task No_sigue_una_redireccion_a_la_red_interna(string target)
    {
        var requested = new List<string>();
        var handler = new StubHttpMessageHandler(request =>
        {
            requested.Add(request.RequestUri!.ToString());
            return Redirect(target);
        });

        var result = Assert.Single(await new ArticleLinkChecker(new HttpClient(handler)).CheckAsync(
            ["http://example.com/a"], new Uri("https://midominio.com/")));

        Assert.All(requested, url => Assert.Equal("http://example.com/a", url));
        Assert.Equal(("http://example.com/a", "sin-respuesta"), (result.Url, result.Status));
    }

    [Fact]
    public async Task Sigue_las_redirecciones_y_dice_como_acaban()
    {
        var handler = new StubHttpMessageHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/a" => Redirect("/b"),
            "/b" => Redirect("https://www.example.org/c"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        });

        var result = Assert.Single(await new ArticleLinkChecker(new HttpClient(handler)).CheckAsync(
            ["https://example.com/a"], new Uri("https://midominio.com/")));

        Assert.True(result.IsBroken);
        Assert.Equal(("https://example.com/a", 404), (result.Url, result.StatusCode));
    }

    [Fact]
    public async Task Una_cadena_de_redirecciones_sin_fin_se_corta()
    {
        var requests = 0;
        var handler = new StubHttpMessageHandler(_ => { Interlocked.Increment(ref requests); return Redirect("/otra"); });

        var result = Assert.Single(await new ArticleLinkChecker(new HttpClient(handler)).CheckAsync(
            ["https://example.com/a"], new Uri("https://midominio.com/")));

        Assert.False(result.IsBroken);
        Assert.InRange(requests, 2, 20);
    }

    private static HttpResponseMessage Redirect(string location) =>
        new(HttpStatusCode.Found) { Headers = { Location = new Uri(location, UriKind.RelativeOrAbsolute) } };

    private static int Port(TcpListener listener) => ((IPEndPoint)listener.LocalEndpoint).Port;

    private static async Task<string> ServeOnceAsync(TcpListener listener, string response)
    {
        using var client = await listener.AcceptTcpClientAsync();
        var stream = client.GetStream();
        var buffer = new byte[4096];
        var read = await stream.ReadAsync(buffer);
        await stream.WriteAsync(Encoding.ASCII.GetBytes(response));
        return Encoding.ASCII.GetString(buffer, 0, read);
    }
}
