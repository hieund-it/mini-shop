using FluentValidation;
using MiniShop.Application.Features.Products.Commands;

namespace MiniShop.Application.Validators.Products;

public class DeleteProductCommandValidator : AbstractValidator<DeleteProductCommand>
{
    public DeleteProductCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Product ID must be positive.");
    }
}
