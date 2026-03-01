using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Orders.Commands;
using MiniShop.Core.Entities;
using MiniShop.Core.Exceptions;
using MiniShop.Core.Interfaces;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Orders.Handlers;

public class UpdateOrderCommandHandler : IRequestHandler<UpdateOrderCommand, OrderDTO>
{
    private readonly MiniShopContext _context;
    private readonly INotificationService _notifications;
    private readonly ILogger<UpdateOrderCommandHandler> _logger;

    // M5: ILogger required (always registered by DI — no need for nullable/optional)
    public UpdateOrderCommandHandler(MiniShopContext context, INotificationService notifications, ILogger<UpdateOrderCommandHandler> logger)
    {
        _context = context;
        _notifications = notifications;
        _logger = logger;
    }

    public async Task<OrderDTO> Handle(UpdateOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.Include(o => o.OrderItems)
                                         .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);
        if (order == null)
            throw new NotFoundException(nameof(Order), request.Id);

        // Ownership check — admin bypasses
        if (!request.IsAdmin && order.UserId != request.RequestingUserId)
            throw new ForbiddenException("You do not have access to this order.");

        order.CustomerName = request.CustomerName;
        order.CustomerEmail = request.CustomerEmail;
        order.CustomerPhone = request.CustomerPhone;
        // TotalAmount not updated — server-calculated at creation
        order.Status = request.Status;
        order.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        // Notify admins and order owner after DB commit — failure is non-critical
        try
        {
            await _notifications.NotifyOrderStatusChangedAsync(order.Id, order.UserId, order.Status, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Notification failed for order status change {OrderId}", order.Id);
        }

        return OrderDtoMapper.ToDTO(order);
    }
}
