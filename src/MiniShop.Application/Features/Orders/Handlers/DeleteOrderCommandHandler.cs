using MediatR;
using Microsoft.Extensions.Logging;
using MiniShop.Application.Features.Orders.Commands;
using MiniShop.Core.Entities;
using MiniShop.Core.Exceptions;
using MiniShop.Core.Interfaces;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Orders.Handlers;

public class DeleteOrderCommandHandler : IRequestHandler<DeleteOrderCommand, bool>
{
    private readonly MiniShopContext _context;
    private readonly INotificationService _notifications;
    private readonly ILogger<DeleteOrderCommandHandler> _logger;

    // M5: ILogger required (always registered by DI — no need for nullable/optional)
    public DeleteOrderCommandHandler(MiniShopContext context, INotificationService notifications, ILogger<DeleteOrderCommandHandler> logger)
    {
        _context = context;
        _notifications = notifications;
        _logger = logger;
    }

    public async Task<bool> Handle(DeleteOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.FindAsync(new object[] { request.Id }, cancellationToken);
        if (order == null)
            throw new NotFoundException(nameof(Order), request.Id);

        // Ownership check — admin bypasses
        if (!request.IsAdmin && order.UserId != request.RequestingUserId)
            throw new ForbiddenException("You do not have access to this order.");

        var orderId = order.Id;

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync(cancellationToken);

        // Notify admins after DB commit — failure is non-critical
        try
        {
            await _notifications.NotifyOrderDeletedAsync(orderId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Notification failed for order deletion {OrderId}", orderId);
        }

        return true;
    }
}
