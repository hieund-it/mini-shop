using FluentValidation;
using MiniShop.Application.Features.Products.Queries;

namespace MiniShop.Application.Validators.Products;

public class GetProductByIdQueryValidator : AbstractValidator<GetProductByIdQuery>
{
    public GetProductByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Product ID must be positive.");
    }
}
