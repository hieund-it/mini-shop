using MediatR;
using Microsoft.EntityFrameworkCore;
using MiniShop.Application.Features.Notifications.Commands;
using MiniShop.Core.Constants;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Notifications.Handlers;

public class MarkNotificationReadCommandHandler : IRequestHandler<MarkNotificationReadCommand, bool>
{
    private readonly MiniShopContext _context;

    public MarkNotificationReadCommandHandler(MiniShopContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(MarkNotificationReadCommand request, CancellationToken ct)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == request.NotificationId, ct);

        if (notification == null) return false;

        // Authorization: non-admin users can only mark their own notifications
        if (request.UserRole != Roles.Admin && notification.UserId != request.UserId)
            return false;

        notification.IsRead = true;
        notification.ReadAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);
        return true;
    }
}
