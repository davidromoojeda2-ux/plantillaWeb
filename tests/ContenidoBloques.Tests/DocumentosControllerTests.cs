using System.Text;
using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Application.Media;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using paginaWeb.Areas.Admin.Controllers;

namespace ContenidoBloques.Tests;

public class DocumentosControllerTests
{
    [Fact]
    public async Task UploadAjax_WithEmptyFile_ReturnsBadRequest()
    {
        var controller = BuildController();
        var file = new Mock<IFormFile>();
        file.SetupGet(f => f.Length).Returns(0);

        var result = await controller.UploadAjax(file.Object, null, null, false);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task UploadAjax_WithValidFile_ReturnsDocumentJson()
    {
        var documentService = new Mock<IDocumentService>();
        documentService.Setup(service => service.UploadAsync(
                It.IsAny<DocumentUploadRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentResponseDto
            {
                Id = "doc-1",
                DisplayName = "Informe",
                OriginalFileName = "informe.pdf",
                Extension = ".pdf",
                ContentType = "application/pdf",
                SizeBytes = 100,
                Storage = "local",
                IsPublic = false
            });

        var controller = BuildController(documentService);
        var file = new Mock<IFormFile>();
        file.SetupGet(f => f.Length).Returns(100);
        file.SetupGet(f => f.FileName).Returns("informe.pdf");
        file.Setup(f => f.OpenReadStream()).Returns(() => new MemoryStream(Encoding.UTF8.GetBytes("%PDF-1.7")));

        var result = await controller.UploadAjax(file.Object, "Informe", "Descripción", false);

        var json = Assert.IsType<JsonResult>(result);
        var serialized = System.Text.Json.JsonSerializer.Serialize(json.Value);
        Assert.Contains("\"success\":true", serialized);
        Assert.Contains("doc-1", serialized);
        documentService.Verify(service => service.UploadAsync(
            It.Is<DocumentUploadRequest>(request => request.OriginalFileName == "informe.pdf"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Un_fallo_inesperado_al_subir_no_enseña_el_detalle_interno()
    {
        var documentService = new Mock<IDocumentService>();
        documentService.Setup(service => service.UploadAsync(It.IsAny<DocumentUploadRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("A timeout occurred after 30000ms selecting a server: mongodb://interno:27017"));
        var file = new Mock<IFormFile>();
        file.SetupGet(f => f.Length).Returns(100);
        file.SetupGet(f => f.FileName).Returns("informe.pdf");
        file.Setup(f => f.OpenReadStream()).Returns(() => new MemoryStream([1]));

        var result = await BuildController(documentService).UploadAjax(file.Object, null, null, false);

        var body = System.Text.Json.JsonSerializer.Serialize(Assert.IsType<BadRequestObjectResult>(result).Value);
        Assert.Contains("No se pudo procesar el documento", body);
        Assert.DoesNotContain("mongodb", body);
    }

    private static DocumentosController BuildController(Mock<IDocumentService>? documentService = null)
    {
        documentService ??= new Mock<IDocumentService>();

        return new DocumentosController(
            documentService.Object,
            new Mock<IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>>>().Object,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<DocumentosController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }
}
