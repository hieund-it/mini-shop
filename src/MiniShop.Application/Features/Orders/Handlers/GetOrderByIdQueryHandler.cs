using MediatR;
using Microsoft.EntityFrameworkCore;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Orders.Queries;
using MiniShop.Core.Exceptions;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Orders.Handlers;

public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDTO>
{
    private readonly MiniShopContext _context;

    public GetOrderByIdQueryHandler(MiniShopContext context)
    {
        _context = context;
    }

    public async Task<OrderDTO> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Core.Entities.Order), request.Id);

        // Ownership check — admin bypasses
        if (!request.IsAdmin && order.UserId != request.RequestingUserId)
            throw new ForbiddenException("You do not have access to this order.");

        return OrderDtoMapper.ToDTO(order);
    }
}
