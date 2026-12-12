using Application.Common;
using Application.DTOs;
using Application.PublicSite;
using Application.Services;
using Moq;

namespace CasosDeUso.Tests.PaginasPublicas;

public sealed class EnviarComentarioTests
{
    private readonly Mock<ICommentService> _comments = new();

    [Fact]
    public async Task Un_comentario_valido_queda_pendiente_de_moderacion()
    {
        var dto = new CommentSubmissionDto { Name = "Lucía", Email = "lucia@example.com", Content = "Muy útil, gracias por la guía.", ArticleId = "a1" };

        var result = await new SubmitCommentHandler(_comments.Object).HandleAsync(new SubmitCommentCommand(dto, "10.0.0.1"));

        Assert.True(result.IsSuccess);
        _comments.Verify(c => c.SubmitAsync(dto, "10.0.0.1"), Times.Once);
    }

    [Fact]
    public async Task Un_comentario_incompleto_no_se_guarda()
    {
        var dto = new CommentSubmissionDto { Name = "L", Email = "no-es-correo", Content = "corto", ArticleId = "a1" };

        var result = await new SubmitCommentHandler(_comments.Object).HandleAsync(new SubmitCommentCommand(dto, "10.0.0.1"));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        _comments.Verify(c => c.SubmitAsync(It.IsAny<CommentSubmissionDto>(), It.IsAny<string>()), Times.Never);
    }
}
