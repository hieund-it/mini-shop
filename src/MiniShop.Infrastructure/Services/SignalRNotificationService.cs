using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MiniShop.Core.Entities;
using MiniShop.Core.Interfaces;
using MiniShop.Infrastructure.Context;
using MiniShop.Infrastructure.Hubs;

namespace MiniShop.Infrastructure.Services;

public class SignalRNotificationService : INotificationService
{
    private readonly MiniShopContext _context;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<SignalRNotificationService> _logger;
    private readonly int _lowStockThreshold;

    public SignalRNotificationService(
        MiniShopContext context,
        IHubContext<NotificationHub> hubContext,
        ILogger<SignalRNotificationService> logger,
        IConfiguration configuration)
    {
        _context = context;
        _hubContext = hubContext;
        _logger = logger;
        _lowStockThreshold = configuration.GetValue<int>("Notifications:LowStockThreshold", 10);
    }

    public async Task NotifyNewOrderCreatedAsync(int orderId, int? userId, string customerName, CancellationToken ct = default)
    {
        var notification = new Notification
        {
            UserId = null,
            TargetRole = "Admin",
            Type = NotificationType.NewOrderCreated,
            Title = "New Order Created",
            Message = $"Order #{orderId} placed by {customerName}.",
            CreatedAt = DateTime.UtcNow
        };

        await PersistAndPushAsync(notification, ct);
    }

    public async Task NotifyOrderStatusChangedAsync(int orderId, int? userId, OrderStatus newStatus, CancellationToken ct = default)
    {
        // Admin notification
        var adminNotification = new Notification
        {
            UserId = null,
            TargetRole = "Admin",
            Type = NotificationType.OrderStatusChanged,
            Title = "Order Status Changed",
            Message = $"Order #{orderId} status changed to {newStatus}.",
            CreatedAt = DateTime.UtcNow
        };
        await PersistAndPushAsync(adminNotification, ct);

        // User notification (if userId known)
        if (userId.HasValue)
        {
            var userNotification = new Notification
            {
                UserId = userId.Value,
                TargetRole = null,
                Type = NotificationType.OrderStatusChanged,
                Title = "Your Order Updated",
                Message = $"Your order #{orderId} is now {newStatus}.",
                CreatedAt = DateTime.UtcNow
            };
            await PersistAndPushAsync(userNotification, ct);
        }
    }

    public async Task NotifyOrderDeletedAsync(int orderId)
    {
        try
        {
            var payload = new { orderId, timestamp = DateTime.UtcNow };
            await _hubContext.Clients.Group("Admins").SendAsync("OrderDeleted", payload);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send OrderDeleted notification for {OrderId}", orderId);
        }
    }

    public async Task NotifyProductCreatedOrUpdatedAsync(int productId, string productName, bool isNew, CancellationToken ct = default)
    {
        var action = isNew ? "created" : "updated";
        var notification = new Notification
        {
            UserId = null,
            TargetRole = "Admin",
            Type = NotificationType.ProductCreatedOrUpdated,
            Title = $"Product {(isNew ? "Created" : "Updated")}",
            Message = $"Product \"{productName}\" (ID: {productId}) was {action}.",
            CreatedAt = DateTime.UtcNow
        };

        await PersistAndPushAsync(notification, ct);
    }

    public async Task NotifyLowStockAsync(int productId, string productName, int currentQuantity, CancellationToken ct = default)
    {
        if (currentQuantity > _lowStockThreshold) return;

        var notification = new Notification
        {
            UserId = null,
            TargetRole = "Admin",
            Type = NotificationType.LowStockAlert,
            Title = "Low Stock Alert",
            Message = $"Product \"{productName}\" (ID: {productId}) has only {currentQuantity} units left.",
            CreatedAt = DateTime.UtcNow
        };

        await PersistAndPushAsync(notification, ct);
    }

    public async Task BroadcastPromotionAsync(string title, string description, decimal discountPercent, DateTime endDate)
    {
        try
        {
            var payload = new { title, description, discountPercent, endDate };
            await _hubContext.Clients.All.SendAsync("PromotionBroadcast", payload);
            _logger.LogInformation("Broadcast promotion: {Title}", title);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to broadcast promotion {Title}", title);
        }
    }

    private async Task PersistAndPushAsync(Notification notification, CancellationToken ct)
    {
        // 1. Persist to DB
        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync(ct);

        // 2. Push via SignalR (outside transaction; failures are logged and swallowed)
        try
        {
            var dto = MapToDto(notification);

            if (notification.TargetRole == "Admin")
            {
                await _hubContext.Clients.Group("Admins").SendAsync("ReceiveNotification", dto, ct);
            }

            if (notification.UserId.HasValue)
            {
                await _hubContext.Clients.Group($"user-{notification.UserId}")
                    .SendAsync("ReceiveNotification", dto, ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to push notification {NotificationId} via SignalR", notification.Id);
        }
    }

    private static object MapToDto(Notification n) => new
    {
        n.Id, n.UserId, n.TargetRole, Type = (int)n.Type,
        n.Title, n.Message, n.IsRead, n.CreatedAt, n.ReadAt
    };
}
