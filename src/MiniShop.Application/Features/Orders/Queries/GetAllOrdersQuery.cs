using MediatR;
using MiniShop.Application.DTOs;

namespace MiniShop.Application.Features.Orders.Queries;

public class GetAllOrdersQuery : IRequest<IEnumerable<OrderDTO>>
{
    public int? RequestingUserId { get; set; }
    public bool IsAdmin { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
