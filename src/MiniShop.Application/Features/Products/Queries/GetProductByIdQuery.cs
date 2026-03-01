using MediatR;
using MiniShop.Application.DTOs;

namespace MiniShop.Application.Features.Products.Queries;

public class GetProductByIdQuery : IRequest<ProductDTO?>
{
    public int Id { get; set; }
}
