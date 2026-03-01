using FluentValidation;
using MiniShop.Application.Features.Orders.Commands;

namespace MiniShop.Application.Validators.Orders;

public class DeleteOrderCommandValidator : AbstractValidator<DeleteOrderCommand>
{
    public DeleteOrderCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Order ID must be positive.");

        RuleFor(x => x.RequestingUserId)
            .GreaterThan(0).WithMessage("Requesting user ID must be positive.")
            .When(x => x.RequestingUserId.HasValue);
    }
}
