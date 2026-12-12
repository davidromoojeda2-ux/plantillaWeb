using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using Infrastructure.Agents;
using Microsoft.Extensions.Logging.Abstractions;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Mcp;

[Collection(SiteCollection.Name)]
public class OutgoingRequestsTests(SiteFactory factory)
{
    [Theory]
    [InlineData("8.8.8.8", true)]
    [InlineData("2606:4700:4700::1111", true)]
    [InlineData("127.0.0.1", false)]
    [InlineData("10.1.2.3", false)]
    [InlineData("172.20.0.5", false)]
    [InlineData("192.168.1.1", false)]
    [InlineData("169.254.169.254", false)]
    [InlineData("100.64.0.1", false)]
    [InlineData("0.0.0.0", false)]
    [InlineData("255.255.255.255", false)]
    [InlineData("::1", false)]
    [InlineData("::ffff:10.0.0.1", false)]
    [InlineData("64:ff9b::a00:1", false)]
    [InlineData("2002:a00:1::", false)]
    [InlineData("fc00::1", false)]
    [InlineData("fe80::1", false)]
    public void Solo_son_publicas_las_direcciones_de_internet(string address, bool expected) =>
        Assert.Equal(expected, PublicAddress.IsPublic(IPAddress.Parse(address)));

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("localhost")]
    public async Task No_llega_a_conectar_con_una_direccion_interna(string host)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var http = new HttpClient(SafeImageDownloader.CreateHandler());

        var result = await Downloader(http).DownloadAsync(new Uri($"https://{host}:{port}/a.png"));

        Assert.True(result.IsFailure);
        Assert.False(listener.Pending());
    }

    [Theory]
    [InlineData("http://example.com/a.png")]
    [InlineData("https://usuario:clave@example.com/a.png")]
    public async Task Rechaza_direcciones_sin_https_o_con_credenciales(string url)
    {
        using var http = new HttpClient(new Stub(_ => throw new InvalidOperationException("No debía pedirse.")));
        Assert.True((await Downloader(http).DownloadAsync(new Uri(url))).IsFailure);
    }

    [Fact]
    public async Task Vuelve_a_comprobar_la_direccion_tras_una_redireccion()
    {
        using var http = new HttpClient(new Stub(_ => Redirect("http://example.com/a.png")));
        Assert.Contains("https", (await Downloader(http).DownloadAsync(new Uri("https://example.com/a.png"))).Error!.Message);
    }

    [Fact]
    public async Task Corta_las_redirecciones_sin_fin()
    {
        var requests = 0;
        using var http = new HttpClient(new Stub(_ => { requests++; return Redirect("/otra.png"); }));

        Assert.True((await Downloader(http).DownloadAsync(new Uri("https://example.com/a.png"))).IsFailure);
        Assert.Equal(4, requests);
    }

    [Fact]
    public async Task Corta_una_descarga_demasiado_grande_aunque_no_declare_su_tamano()
    {
        using var http = new HttpClient(new Stub(_ => Image(new StreamContent(new Endless()))));
        Assert.Contains("supera", (await Downloader(http).DownloadAsync(new Uri("https://example.com/a.png"))).Error!.Message);
    }

    [Fact]
    public async Task Descarga_una_imagen_con_un_nombre_de_archivo_limpio()
    {
        using var http = new HttpClient(new Stub(_ => Image(new ByteArrayContent([1, 2, 3]))));

        var image = (await Downloader(http).DownloadAsync(new Uri("https://example.com/fotos/panel%20solar%2F..%2Fx.png?v=1"))).Value;

        Assert.Equal([1, 2, 3], image.Content);
        Assert.Equal("x.png", image.FileName);
    }

    [Fact]
    public async Task Audita_una_pagina_real_del_sitio()
    {
        var auditor = new SitePageAuditor(factory.CreatePublicClient(followRedirects: false), NullLogger<SitePageAuditor>.Instance);

        var audit = (await auditor.AuditAsync(new Uri($"{SiteFactory.BaseUrl}/articulos/{TestData.ArticuloSlug}"))).Value;

        Assert.Equal(200, audit.StatusCode);
        foreach (var name in new[] { "canonical", "indexable", "h1", "idioma", "json-ld" })
            Assert.True(audit.Checks.Single(c => c.Name == name).Passed, audit.Checks.Single(c => c.Name == name).ToString());
    }

    [Fact]
    public void Detecta_los_problemas_de_una_pagina()
    {
        var checks = SitePageAuditor.Check(
            """<html><head><title>X</title><meta name="robots" content="noindex"><script type="application/ld+json">{mal</script></head><body><img src="a"></body></html>""",
            new Uri("https://unautonomo.com/"));

        Assert.All(checks, c => Assert.False(c.Passed, c.Name));
    }

    private static SafeImageDownloader Downloader(HttpClient http) => new(http, NullLogger<SafeImageDownloader>.Instance);

    private static HttpResponseMessage Redirect(string location) =>
        new(HttpStatusCode.Found) { Headers = { Location = new Uri(location, UriKind.RelativeOrAbsolute) } };

    private static HttpResponseMessage Image(HttpContent content)
    {
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
    }

    private sealed class Stub(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(respond(request));
    }

    private sealed class Endless : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => count;
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
