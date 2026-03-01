namespace MiniShop.Application.DTOs;

public class NotificationDTO
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string? TargetRole { get; set; }
    public int Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
}

public class PagedNotificationDTO
{
    public List<NotificationDTO> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public bool HasMore { get; set; }
}
