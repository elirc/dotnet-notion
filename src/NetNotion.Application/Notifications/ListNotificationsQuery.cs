using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;

namespace NetNotion.Application.Notifications;

public sealed record NotificationDto(Guid Id, string Kind, string Title, string Body, Guid? PageId, bool Read, DateTimeOffset CreatedAt);
public sealed record ListNotificationsQuery : IRequest<IReadOnlyList<NotificationDto>>;

public sealed class ListNotificationsQueryHandler(IAppDbContext db, ICurrentUser currentUser) : IRequestHandler<ListNotificationsQuery, IReadOnlyList<NotificationDto>>
{
    public async Task<IReadOnlyList<NotificationDto>> Handle(ListNotificationsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        return await db.Notifications
            .Where(x => x.RecipientId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(50)
            .Select(x => new NotificationDto(x.Id, x.Kind, x.Title, x.Body, x.PageId, x.Read, x.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
