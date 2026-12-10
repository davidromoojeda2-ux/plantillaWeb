using System.ComponentModel.DataAnnotations;
using Application.Common;
using Application.Security;
using Application.DTOs;
using Application.Services;

namespace Application.PublicSite;

/// <summary>Comentario de un visitante; queda pendiente de moderación.</summary>
[NoPermissionRequired("Lo envían los visitantes; queda pendiente de moderación.")]
public sealed record SubmitCommentCommand(CommentSubmissionDto Comment, string VisitorIp) : ICommand<Unit>;

public sealed class SubmitCommentHandler(ICommentService comments) : ICommandHandler<SubmitCommentCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(SubmitCommentCommand command, CancellationToken ct = default)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(command.Comment, new ValidationContext(command.Comment), errors, validateAllProperties: true))
            return Error.Validation(errors[0].ErrorMessage ?? "El comentario no es válido.", errors[0].MemberNames.FirstOrDefault());

        await comments.SubmitAsync(command.Comment, command.VisitorIp);
        return Unit.Value;
    }
}
