namespace MiniShop.Core.Entities;

public enum NotificationType
{
    OrderStatusChanged = 1,
    NewOrderCreated = 2,
    LowStockAlert = 3,
    ProductCreatedOrUpdated = 4
}

public class Notification
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string? TargetRole { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }

    // Navigation
    public User? User { get; set; }
}
