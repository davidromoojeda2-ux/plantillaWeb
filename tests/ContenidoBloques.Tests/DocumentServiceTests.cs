using System.Text;
using Application.Configuration;
using Application.DTOs;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using Moq;

namespace ContenidoBloques.Tests;

public class DocumentServiceTests
{
    private readonly DocumentsOptions _options = new()
    {
        MaxSizeBytes = 1024 * 1024,
        MaxPerArticle = 10
    };

    [Fact]
    public async Task Upload_ValidPdf_StoresBinaryAndMetadata()
    {
        var storage = LocalStorage();
        var repo = Repository();
        DocumentMetadata? inserted = null;
        repo.Setup(r => r.InsertAsync(It.IsAny<DocumentMetadata>()))
            .Callback<DocumentMetadata>(document => inserted = document)
            .Returns(Task.CompletedTask);

        var service = BuildService(storage, repo, Articles());

        var result = await service.UploadAsync(new DocumentUploadRequest
        {
            Content = PdfStream(),
            OriginalFileName = "informe.pdf",
            DisplayName = "Informe anual",
            Description = "Memoria del ejercicio",
            IsPublic = true
        });

        Assert.NotNull(inserted);
        Assert.Equal("Informe anual", inserted!.DisplayName);
        Assert.Equal(".pdf", inserted.Extension);
        Assert.Equal("application/pdf", inserted.ContentType);
        Assert.Equal("local", inserted.Storage);
        Assert.True(inserted.IsPublic);
        Assert.StartsWith("documents/", inserted.Key);
        Assert.Equal(inserted.Id, result.Id);
        storage.Verify(s => s.UploadAsync(
            It.Is<string>(key => key.StartsWith("documents/")),
            It.IsAny<Stream>(),
            "application/pdf",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Upload_WhenCloudFails_FallsBackToLocalStorage()
    {
        var cloud = new Mock<IDocumentStorage>();
        cloud.SetupGet(s => s.StorageType).Returns("s3");
        cloud.Setup(s => s.IsAvailableAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        cloud.Setup(s => s.UploadAsync(
                It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("S3 caído"));

        var local = LocalStorage();
        var repo = Repository();
        DocumentMetadata? inserted = null;
        repo.Setup(r => r.InsertAsync(It.IsAny<DocumentMetadata>()))
            .Callback<DocumentMetadata>(document => inserted = document)
            .Returns(Task.CompletedTask);

        var service = BuildService(new[] { cloud.Object, local.Object }, repo, Articles());

        await service.UploadAsync(new DocumentUploadRequest
        {
            Content = PdfStream(),
            OriginalFileName = "informe.pdf"
        });

        Assert.Equal("local", inserted!.Storage);
        local.Verify(s => s.UploadAsync(
            It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Upload_WhenPersistenceFails_CompensatesStoredObject()
    {
        var storage = LocalStorage();
        var repo = Repository();
        repo.Setup(r => r.InsertAsync(It.IsAny<DocumentMetadata>()))
            .ThrowsAsync(new InvalidOperationException("Mongo caído"));

        var service = BuildService(storage, repo, Articles());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UploadAsync(new DocumentUploadRequest
            {
                Content = PdfStream(),
                OriginalFileName = "informe.pdf"
            }));

        storage.Verify(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Upload_FileOverLimit_IsRejectedWithoutStoring()
    {
        var storage = LocalStorage();
        var repo = Repository();
        var service = BuildService(storage, repo, Articles());

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            service.UploadAsync(new DocumentUploadRequest
            {
                Content = new MemoryStream(Encoding.UTF8.GetBytes(new string('x', (int)_options.MaxSizeBytes + 1))),
                OriginalFileName = "grande.txt"
            }));

        storage.Verify(s => s.UploadAsync(
            It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task InvalidDocumentId_ReturnsNotFoundWithoutQueryingRepository()
    {
        var repo = Repository();
        var service = BuildService(LocalStorage(), repo, Articles());

        Assert.Null(await service.GetByIdAsync("no-existe"));
        Assert.False(await service.CanDownloadPublicAsync("no-existe"));
        Assert.Null(await service.OpenDownloadAsync("no-existe", requirePublic: true));

        repo.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetPaged_PassesFiltersToRepository()
    {
        var repo = Repository();
        repo.Setup(r => r.CountAsync("informe", "local", ".pdf", "linked", It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);
        repo.Setup(r => r.GetPagedAsync(10, 10, "informe", "local", ".pdf", "linked", It.IsAny<CancellationToken>()))
            .ReturnsAsync([new DocumentMetadata { DisplayName = "A" }, new DocumentMetadata { DisplayName = "B" }]);

        var service = BuildService(LocalStorage(), repo, Articles());

        var (items, total) = await service.GetPagedAsync(2, 10, "informe", "local", ".pdf", "linked");

        Assert.Equal(2, total);
        Assert.Equal(2, items.Count);
    }

    [Fact]
    public async Task DeleteFile_RemovesOnlyTheObjectAndLeavesMetadataAndArticlesToTheUseCase()
    {
        var document = new DocumentMetadata
        {
            DisplayName = "Informe",
            OriginalFileName = "informe.pdf",
            Extension = ".pdf",
            Key = "documents/2026/11/informe.pdf",
            Storage = "local"
        };

        var storage = LocalStorage();
        var repo = Repository();
        var articles = Articles();

        var service = BuildService(storage, repo, articles);

        await service.DeleteFileAsync(document);

        storage.Verify(s => s.DeleteAsync(document.Key, It.IsAny<CancellationToken>()), Times.Once);
        repo.Verify(r => r.DeleteAsync(It.IsAny<string>()), Times.Never);
        articles.Verify(r => r.UpdateAsync(It.IsAny<Article>()), Times.Never);
    }

    [Fact]
    public async Task DeleteFile_WhenStorageFails_DoesNotThrow()
    {
        var document = new DocumentMetadata { Key = "documents/2026/11/informe.pdf", Storage = "local" };
        var storage = LocalStorage();
        storage.Setup(s => s.DeleteAsync(document.Key, It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("disco lleno"));

        var service = BuildService(storage, Repository(), Articles());

        await service.DeleteFileAsync(document);
    }

    [Fact]
    public async Task CanDownloadPublic_AllowsPublicAndPublishedArticleDocuments()
    {
        var publicId = ObjectId.GenerateNewId().ToString();
        var linkedId = ObjectId.GenerateNewId().ToString();
        var draftId = ObjectId.GenerateNewId().ToString();
        var missingId = ObjectId.GenerateNewId().ToString();

        var publicDocument = new DocumentMetadata { Id = publicId, IsPublic = true };
        var linkedDocument = new DocumentMetadata { Id = linkedId, IsPublic = false };
        var draftDocument = new DocumentMetadata { Id = draftId, IsPublic = false };

        var repo = Repository();
        repo.Setup(r => r.GetByIdAsync(publicId)).ReturnsAsync(publicDocument);
        repo.Setup(r => r.GetByIdAsync(linkedId)).ReturnsAsync(linkedDocument);
        repo.Setup(r => r.GetByIdAsync(draftId)).ReturnsAsync(draftDocument);
        repo.Setup(r => r.GetByIdAsync(missingId)).ReturnsAsync((DocumentMetadata?)null);

        var articles = Articles();
        articles.Setup(r => r.IsDocumentReferencedByPublishedArticleAsync(linkedId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        articles.Setup(r => r.IsDocumentReferencedByPublishedArticleAsync(draftId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var service = BuildService(LocalStorage(), repo, articles);

        Assert.True(await service.CanDownloadPublicAsync(publicId));
        Assert.True(await service.CanDownloadPublicAsync(linkedId));
        Assert.False(await service.CanDownloadPublicAsync(draftId));
        Assert.False(await service.CanDownloadPublicAsync(missingId));
    }

    [Fact]
    public async Task OpenDownload_UsesRangeAndReturnsSafeFileName()
    {
        var document = new DocumentMetadata
        {
            DisplayName = "Informe anual",
            OriginalFileName = "informe.pdf",
            Extension = ".pdf",
            ContentType = "application/pdf",
            Key = "documents/2026/11/informe.pdf",
            Storage = "local",
            SizeBytes = 100,
            Sha256 = "hash",
            IsPublic = true
        };

        var storage = LocalStorage();
        storage.Setup(s => s.OpenReadAsync(document.Key, 10, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream([1, 2, 3]));

        var repo = Repository();
        repo.Setup(r => r.GetByIdAsync(document.Id)).ReturnsAsync(document);

        var service = BuildService(storage, repo, Articles());
        var result = await service.OpenDownloadAsync(document.Id, requirePublic: true, offset: 10, length: 20);

        Assert.NotNull(result);
        Assert.Equal("Informe anual.pdf", result!.FileName);
        Assert.Equal("application/pdf", result.ContentType);
        storage.Verify(s => s.OpenReadAsync(document.Key, 10, 20, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("Ayudas autoconsumo 2025/2026", "Ayudas autoconsumo 2025-2026.pdf")]
    [InlineData("RD 244/2019", "RD 244-2019.pdf")]
    [InlineData("Precio en €/kWh", "Precio en €-kWh.pdf")]
    [InlineData("RD-ley 15/2018, art. 4", "RD-ley 15-2018, art. 4.pdf")]
    [InlineData("Guía v1.2", "Guía v1.2.pdf")]
    [InlineData("informe.PDF", "informe.PDF")]
    public async Task OpenDownload_ConservaLoQueHayTrasUnaBarraDelNombreVisible(string displayName, string expected)
    {
        var document = new DocumentMetadata
        {
            DisplayName = displayName,
            OriginalFileName = "informe.pdf",
            Extension = ".pdf",
            ContentType = "application/pdf",
            Key = "documents/2026/11/informe.pdf",
            Storage = "local",
            SizeBytes = 100,
            Sha256 = "hash",
            IsPublic = true
        };

        var storage = LocalStorage();
        storage.Setup(s => s.OpenReadAsync(document.Key, It.IsAny<long?>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream([1]));
        var repo = Repository();
        repo.Setup(r => r.GetByIdAsync(document.Id)).ReturnsAsync(document);

        var result = await BuildService(storage, repo, Articles()).OpenDownloadAsync(document.Id, requirePublic: true);

        Assert.Equal(expected, result!.FileName);
    }

    private DocumentService BuildService(
        Mock<IDocumentStorage> storage,
        Mock<IDocumentRepository> repo,
        Mock<IArticleRepository> articles) =>
        BuildService([storage.Object], repo, articles);

    private DocumentService BuildService(
        IEnumerable<IDocumentStorage> storages,
        Mock<IDocumentRepository> repo,
        Mock<IArticleRepository> articles) =>
        new(
            storages,
            repo.Object,
            articles.Object,
            new DocumentValidator(_options),
            Options.Create(_options),
            NullLogger<DocumentService>.Instance);

    private static Mock<IDocumentStorage> LocalStorage()
    {
        var storage = new Mock<IDocumentStorage>();
        storage.SetupGet(s => s.StorageType).Returns("local");
        storage.Setup(s => s.IsAvailableAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        storage.Setup(s => s.UploadAsync(
                It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        storage.Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return storage;
    }

    private static Mock<IDocumentRepository> Repository()
    {
        var repo = new Mock<IDocumentRepository>();
        repo.Setup(r => r.InsertAsync(It.IsAny<DocumentMetadata>())).Returns(Task.CompletedTask);
        repo.Setup(r => r.UpdateDetailsAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<bool>(),
                It.IsAny<IReadOnlyList<string>?>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        repo.Setup(r => r.IncrementDownloadCountAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
        repo.Setup(r => r.DeleteAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
        return repo;
    }

    private static Mock<IArticleRepository> Articles()
    {
        var articles = new Mock<IArticleRepository>();
        articles.Setup(r => r.GetAllAsync(It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync([]);
        articles.Setup(r => r.UpdateAsync(It.IsAny<Article>())).Returns(Task.CompletedTask);
        articles.Setup(r => r.IsDocumentReferencedByPublishedArticleAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        return articles;
    }

    private static MemoryStream PdfStream() =>
        new(Encoding.UTF8.GetBytes("%PDF-1.7\n1 0 obj\n<<>>\nendobj\n"));
}
