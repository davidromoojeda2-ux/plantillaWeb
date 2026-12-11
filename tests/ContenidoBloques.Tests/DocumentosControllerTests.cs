using System.Text;
using Application.Common;
using Application.Configuration;
using Application.DTOs;
using Application.Interfaces;
using Application.Media;
using Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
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
    public async Task Rename_WhenTheUseCaseRejects_ReturnsBadRequest()
    {
        var update = new Mock<ICommandHandler<UpdateDocumentDetailsCommand, DocumentResponseDto>>();
        update.Setup(handler => handler.HandleAsync(It.IsAny<UpdateDocumentDetailsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Validation("El nombre visible es obligatorio.", "DisplayName"));

        var controller = BuildController(update: update);

        var result = await controller.Rename("doc-1", "", null, false);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task DeleteAjax_WhenTheDocumentIsInUse_ReturnsConflictWithWhereItIs()
    {
        var delete = new Mock<ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>>>();
        var uses = new[] { new MediaUse(MediaOwner.Articulo, "a1", "Guía solar", "Publicado", MediaPlace.Adjunto) };
        delete.Setup(handler => handler.HandleAsync(It.IsAny<DeleteMediaCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<IReadOnlyList<MediaDeleteResult>>.Success([new MediaDeleteResult("doc-1", "Informe", MediaDeleteStatus.InUse, uses)]));

        var controller = BuildController(delete: delete);

        var result = await controller.DeleteAjax("doc-1");

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var body = conflict.Value!.GetType();
        Assert.Equal(false, body.GetProperty("success")!.GetValue(conflict.Value));
        Assert.Contains("Guía solar", (string)body.GetProperty("message")!.GetValue(conflict.Value)!);
    }

    private static DocumentosController BuildController(
        Mock<IDocumentService>? documentService = null,
        Mock<ICommandHandler<UpdateDocumentDetailsCommand, DocumentResponseDto>>? update = null,
        Mock<ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>>>? delete = null)
    {
        documentService ??= new Mock<IDocumentService>();
        var articleService = new Mock<IArticleService>();

        return new DocumentosController(
            documentService.Object,
            articleService.Object,
            Options.Create(new DocumentsOptions()),
            new Mock<IQueryHandler<GetMediaUsesQuery, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>>>().Object,
            new Mock<IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>>>().Object,
            (update ?? new Mock<ICommandHandler<UpdateDocumentDetailsCommand, DocumentResponseDto>>()).Object,
            (delete ?? new Mock<ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>>>()).Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }
}
