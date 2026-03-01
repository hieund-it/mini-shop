using FluentValidation;
using MiniShop.Application.Features.Orders.Commands;
using MiniShop.Application.Validators;

namespace MiniShop.Application.Validators.Orders;

public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    private static readonly System.Text.RegularExpressions.Regex PhoneRegex =
        new(@"^[\d\s\-\+\(\)]{7,20}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CustomerName)
            .NotEmpty().WithMessage("Customer name is required.")
            .MaximumLength(255).WithMessage("Customer name must not exceed 255 characters.")
            .Must(ValidationHelpers.NotContainHtmlTags).WithMessage("Customer name must not contain HTML tags.");

        RuleFor(x => x.CustomerEmail)
            .NotEmpty().WithMessage("Customer email is required.")
            .EmailAddress().WithMessage("Customer email must be a valid email address.")
            .MaximumLength(255).WithMessage("Customer email must not exceed 255 characters.");

        RuleFor(x => x.CustomerPhone)
            .Matches(PhoneRegex).WithMessage("Customer phone contains invalid characters.")
            .When(x => !string.IsNullOrEmpty(x.CustomerPhone));

        RuleFor(x => x.OrderItems)
            .NotEmpty().WithMessage("Order must contain at least one item.");

        RuleForEach(x => x.OrderItems).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId)
                .GreaterThan(0).WithMessage("Invalid product ID.");
            item.RuleFor(i => i.Quantity)
                .GreaterThan(0).WithMessage("Item quantity must be at least 1.");
        });
    }
}
