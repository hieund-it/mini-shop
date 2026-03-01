using MediatR;
using MiniShop.Application.DTOs;

namespace MiniShop.Application.Features.Orders.Queries;

public class GetOrderByIdQuery : IRequest<OrderDTO>
{
    public int Id { get; set; }
    public int? RequestingUserId { get; set; }
    public bool IsAdmin { get; set; }
}
