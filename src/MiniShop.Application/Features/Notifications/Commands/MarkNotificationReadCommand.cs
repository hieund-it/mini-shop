using MediatR;

namespace MiniShop.Application.Features.Notifications.Commands;

public class MarkNotificationReadCommand : IRequest<bool>
{
    public int NotificationId { get; set; }
    public int UserId { get; set; }
    public string UserRole { get; set; } = string.Empty;
}
