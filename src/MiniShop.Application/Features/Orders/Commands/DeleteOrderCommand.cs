using MediatR;

namespace MiniShop.Application.Features.Orders.Commands;

public class DeleteOrderCommand : IRequest<bool>
{
    public int Id { get; set; }
    public int? RequestingUserId { get; set; }
    public bool IsAdmin { get; set; }
}
