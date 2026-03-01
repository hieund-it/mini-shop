using MiniShop.Core.Entities;

namespace MiniShop.Core.Interfaces;

/// <summary>
/// Cross-cutting notification contract. Defined in Core so both Application handlers
/// and Infrastructure implementations can reference it without circular dependencies.
/// </summary>
public interface INotificationService
{
    // Order notifications (DB-persisting)
    Task NotifyNewOrderCreatedAsync(int orderId, int? userId, string customerName, CancellationToken ct = default);
    Task NotifyOrderStatusChangedAsync(int orderId, int? userId, OrderStatus newStatus, CancellationToken ct = default);
    Task NotifyOrderDeletedAsync(int orderId);

    // Product notifications (DB-persisting)
    Task NotifyProductCreatedOrUpdatedAsync(int productId, string productName, bool isNew, CancellationToken ct = default);
    Task NotifyLowStockAsync(int productId, string productName, int currentQuantity, CancellationToken ct = default);

    // Promotion broadcast (no DB persistence)
    Task BroadcastPromotionAsync(string title, string description, decimal discountPercent, DateTime endDate);
}
