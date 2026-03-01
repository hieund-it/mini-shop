using MediatR;
using MiniShop.Application.DTOs;

namespace MiniShop.Application.Features.Products.Commands;

public class CreateProductCommand : IRequest<ProductDTO>
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}
