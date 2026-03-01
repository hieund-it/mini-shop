using MediatR;
using MiniShop.Application.DTOs;

namespace MiniShop.Application.Features.Notifications.Queries;

public class GetNotificationsQuery : IRequest<PagedNotificationDTO>
{
    public int UserId { get; set; }
    public string UserRole { get; set; } = string.Empty;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
