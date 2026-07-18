using FluentValidation;
using MediatR;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Workspaces;

namespace NetNotion.Application.Workspaces;

public sealed record CreateWorkspaceCommand(string Name) : IRequest<IdResponse>;

public sealed class CreateWorkspaceCommandValidator : AbstractValidator<CreateWorkspaceCommand>
{
    public CreateWorkspaceCommandValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
}

public sealed class CreateWorkspaceCommandHandler(IAppDbContext db, ICurrentUser currentUser) : IRequestHandler<CreateWorkspaceCommand, IdResponse>
{
    public async Task<IdResponse> Handle(CreateWorkspaceCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        var workspace = new Workspace(request.Name, userId);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync(cancellationToken);
        return new IdResponse(workspace.Id);
    }
}
