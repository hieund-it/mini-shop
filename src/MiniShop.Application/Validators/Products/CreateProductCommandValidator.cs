using FluentValidation;
using MiniShop.Application.Features.Products.Commands;
using MiniShop.Application.Validators;

namespace MiniShop.Application.Validators.Products;

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Product name is required.")
            .MinimumLength(2).WithMessage("Product name must be at least 2 characters.")
            .MaximumLength(255).WithMessage("Product name must not exceed 255 characters.")
            .Must(ValidationHelpers.NotContainHtmlTags).WithMessage("Product name must not contain HTML tags.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than 0.");

        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(0).WithMessage("Quantity cannot be negative.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.")
            .Must(ValidationHelpers.NotContainHtmlTags).WithMessage("Description must not contain HTML tags.")
            .When(x => !string.IsNullOrEmpty(x.Description));
    }
}
