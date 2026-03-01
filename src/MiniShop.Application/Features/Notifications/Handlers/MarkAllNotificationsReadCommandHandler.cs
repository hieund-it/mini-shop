using MediatR;
using Microsoft.EntityFrameworkCore;
using MiniShop.Application.Features.Notifications.Commands;
using MiniShop.Core.Constants;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Notifications.Handlers;

public class MarkAllNotificationsReadCommandHandler : IRequestHandler<MarkAllNotificationsReadCommand, int>
{
    private readonly MiniShopContext _context;

    public MarkAllNotificationsReadCommandHandler(MiniShopContext context)
    {
        _context = context;
    }

    public async Task<int> Handle(MarkAllNotificationsReadCommand request, CancellationToken ct)
    {
        var query = _context.Notifications.Where(n => !n.IsRead);

        if (request.UserRole == Roles.Admin)
        {
            // Admin marks their own role-targeted notifications + personal ones as read
            // Must not mark other users' private notifications as read
            query = query.Where(n => n.TargetRole == Roles.Admin || n.UserId == request.UserId);
        }
        else
        {
            query = query.Where(n => n.UserId == request.UserId);
        }

        return await query.ExecuteUpdateAsync(s => s
            .SetProperty(n => n.IsRead, true)
            .SetProperty(n => n.ReadAt, DateTime.UtcNow), ct);
    }
}
