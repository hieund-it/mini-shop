using MediatR;
using Microsoft.EntityFrameworkCore;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Notifications.Queries;
using MiniShop.Core.Constants;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Notifications.Handlers;

public class GetNotificationsQueryHandler : IRequestHandler<GetNotificationsQuery, PagedNotificationDTO>
{
    private readonly MiniShopContext _context;

    public GetNotificationsQueryHandler(MiniShopContext context)
    {
        _context = context;
    }

    public async Task<PagedNotificationDTO> Handle(GetNotificationsQuery request, CancellationToken ct)
    {
        var query = _context.Notifications.AsQueryable();

        if (request.UserRole == Roles.Admin)
        {
            // Admin sees role-targeted notifications + their own personal notifications only
            // Admin must NOT see private notifications belonging to other users
            query = query.Where(n => n.TargetRole == Roles.Admin || n.UserId == request.UserId);
        }
        else
        {
            // Regular user sees only their own notifications
            query = query.Where(n => n.UserId == request.UserId);
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(n => new NotificationDTO
            {
                Id = n.Id,
                UserId = n.UserId,
                TargetRole = n.TargetRole,
                Type = (int)n.Type,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt,
                ReadAt = n.ReadAt
            })
            .ToListAsync(ct);

        return new PagedNotificationDTO
        {
            Items = items,
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize,
            HasMore = (request.Page * request.PageSize) < totalCount
        };
    }
}
