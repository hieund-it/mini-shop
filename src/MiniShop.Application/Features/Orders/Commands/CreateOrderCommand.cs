using MediatR;
using MiniShop.Application.DTOs;

namespace MiniShop.Application.Features.Orders.Commands;

public class CreateOrderCommand : IRequest<OrderDTO>
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string? CustomerPhone { get; set; }
    public int? UserId { get; set; }
    // TotalAmount removed — server-calculated from product prices
    public List<CreateOrderItemDTO> OrderItems { get; set; } = new();
}
