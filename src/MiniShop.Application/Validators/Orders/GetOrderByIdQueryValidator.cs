using FluentValidation;
using MiniShop.Application.Features.Orders.Queries;

namespace MiniShop.Application.Validators.Orders;

public class GetOrderByIdQueryValidator : AbstractValidator<GetOrderByIdQuery>
{
    public GetOrderByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Order ID must be positive.");

        RuleFor(x => x.RequestingUserId)
            .GreaterThan(0).WithMessage("Requesting user ID must be positive.")
            .When(x => x.RequestingUserId.HasValue);
    }
}
