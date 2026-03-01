using MediatR;
using MiniShop.Application.DTOs;

namespace MiniShop.Application.Features.Products.Commands;

public class UpdateProductCommand : IRequest<ProductDTO>
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}
