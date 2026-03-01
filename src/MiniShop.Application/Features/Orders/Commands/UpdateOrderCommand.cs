using MediatR;
using MiniShop.Application.DTOs;
using MiniShop.Core.Entities;

namespace MiniShop.Application.Features.Orders.Commands;

public class UpdateOrderCommand : IRequest<OrderDTO>
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    // TotalAmount removed — not client-updatable
    public OrderStatus Status { get; set; }
    public int? RequestingUserId { get; set; }
    public bool IsAdmin { get; set; }
}
