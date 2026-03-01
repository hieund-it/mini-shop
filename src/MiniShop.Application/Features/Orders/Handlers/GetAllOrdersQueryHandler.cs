using MediatR;
using Microsoft.EntityFrameworkCore;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Orders.Queries;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Orders.Handlers;

public class GetAllOrdersQueryHandler : IRequestHandler<GetAllOrdersQuery, IEnumerable<OrderDTO>>
{
    private readonly MiniShopContext _context;

    public GetAllOrdersQueryHandler(MiniShopContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<OrderDTO>> Handle(GetAllOrdersQuery request, CancellationToken cancellationToken)
    {
        IQueryable<Core.Entities.Order> query = _context.Orders.Include(o => o.OrderItems).AsNoTracking();

        if (!request.IsAdmin)
        {
            // Non-admins see only their own orders
            if (request.RequestingUserId.HasValue)
                query = query.Where(o => o.UserId == request.RequestingUserId.Value);
            else
                return []; // No user context — return empty for safety
        }

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return orders.Select(OrderDtoMapper.ToDTO).ToList();
    }
}
