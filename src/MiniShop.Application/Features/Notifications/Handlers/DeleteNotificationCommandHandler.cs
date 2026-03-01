using MediatR;
using Microsoft.EntityFrameworkCore;
using MiniShop.Application.Features.Notifications.Commands;
using MiniShop.Core.Constants;
using MiniShop.Core.Exceptions;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Notifications.Handlers;

public class DeleteNotificationCommandHandler : IRequestHandler<DeleteNotificationCommand, bool>
{
    private readonly MiniShopContext _context;

    public DeleteNotificationCommandHandler(MiniShopContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteNotificationCommand request, CancellationToken ct)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == request.NotificationId, ct);

        if (notification == null)
            throw new NotFoundException(nameof(notification), request.NotificationId);

        // Authorization: non-admin users can only delete their own notifications
        if (request.UserRole != Roles.Admin && notification.UserId != request.UserId)
            throw new ForbiddenException("You do not have permission to delete this notification.");

        _context.Notifications.Remove(notification);
        await _context.SaveChangesAsync(ct);
        return true;
    }
}
