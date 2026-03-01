using MediatR;

namespace MiniShop.Application.Features.Notifications.Commands;

public class MarkAllNotificationsReadCommand : IRequest<int>
{
    public int UserId { get; set; }
    public string UserRole { get; set; } = string.Empty;
}
