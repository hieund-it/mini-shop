using MediatR;
using MiniShop.Application.DTOs;

namespace MiniShop.Application.Features.Products.Queries;

public class GetAllProductsQuery : IRequest<IEnumerable<ProductDTO>>
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
