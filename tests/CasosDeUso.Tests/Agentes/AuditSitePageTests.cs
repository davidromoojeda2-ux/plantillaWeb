using Application.Agents;
using Application.Common;
using Moq;

namespace CasosDeUso.Tests.Agentes;

public class AuditSitePageTests
{
    private readonly Mock<ISitePageAuditor> _auditor = new();

    private Task<Result<SeoPageAudit>> AuditAsync(string? url)
    {
        _auditor.Setup(a => a.AuditAsync(It.IsAny<Uri>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Uri u, CancellationToken _) => new SeoPageAudit(u.ToString(), 200, null, []));
        return new AuditSitePageHandler(_auditor.Object).HandleAsync(new AuditSitePageQuery(url, "https://unautonomo.com"));
    }

    [Theory]
    [InlineData("/articulos/uno")]
    [InlineData("https://unautonomo.com/articulos/uno")]
    public async Task Acepta_rutas_y_direcciones_del_sitio(string url) =>
        Assert.Equal("https://unautonomo.com/articulos/uno", (await AuditAsync(url)).Value.Url);

    [Theory]
    [InlineData(null)]
    [InlineData("https://example.com/")]
    [InlineData("//example.com/")]
    [InlineData("http://unautonomo.com/")]
    [InlineData("https://unautonomo.com:8443/")]
    [InlineData("https://usuario@unautonomo.com/")]
    [InlineData("https://unautonomo.com.example.com/")]
    [InlineData("/admin")]
    [InlineData("/ADMIN/articulos")]
    [InlineData("/%61dmin/articulos")]
    [InlineData("/x/../admin")]
    [InlineData("/mcp")]
    [InlineData("file:///etc/passwd")]
    public async Task Rechaza_lo_demas_sin_hacer_peticiones(string? url)
    {
        Assert.True((await AuditAsync(url)).IsFailure);
        _auditor.Verify(a => a.AuditAsync(It.IsAny<Uri>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
