using FluentValidation;
using MiniShop.Application.Features.Orders.Commands;
using MiniShop.Application.Validators;

namespace MiniShop.Application.Validators.Orders;

public class UpdateOrderCommandValidator : AbstractValidator<UpdateOrderCommand>
{
    public UpdateOrderCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Invalid order ID.");

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Invalid order status value.");

        RuleFor(x => x.CustomerName)
            .MaximumLength(255).WithMessage("Customer name must not exceed 255 characters.")
            .Must(ValidationHelpers.NotContainHtmlTags).WithMessage("Customer name must not contain HTML tags.")
            .When(x => !string.IsNullOrEmpty(x.CustomerName));

        RuleFor(x => x.CustomerEmail)
            .EmailAddress().WithMessage("Customer email must be a valid email address.")
            .MaximumLength(255).WithMessage("Customer email must not exceed 255 characters.")
            .When(x => !string.IsNullOrEmpty(x.CustomerEmail));
    }
}
