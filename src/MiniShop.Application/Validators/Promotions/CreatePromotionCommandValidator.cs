using FluentValidation;
using MiniShop.Application.Features.Promotions.Commands;
using MiniShop.Application.Validators;

namespace MiniShop.Application.Validators.Promotions;

public class CreatePromotionCommandValidator : AbstractValidator<CreatePromotionCommand>
{
    public CreatePromotionCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Promotion title is required.")
            .MaximumLength(500).WithMessage("Title must not exceed 500 characters.")
            .Must(ValidationHelpers.NotContainHtmlTags).WithMessage("Promotion title must not contain HTML tags.");

        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage("Description must not exceed 2000 characters.")
            .Must(ValidationHelpers.NotContainHtmlTags).WithMessage("Description must not contain HTML tags.")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.DiscountPercent)
            .InclusiveBetween(0m, 100m).WithMessage("Discount percent must be between 0 and 100.");

        RuleFor(x => x.StartDate)
            .NotEqual(default(DateTime)).WithMessage("Start date is required.");

        RuleFor(x => x.EndDate)
            .NotEqual(default(DateTime)).WithMessage("End date is required.")
            .GreaterThan(DateTime.UtcNow).WithMessage("End date must be in the future.")
            .GreaterThan(x => x.StartDate).WithMessage("End date must be after start date.");
    }
}
