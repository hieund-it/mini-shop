using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MiniShop.Application.Features.Auth.Commands;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Validators.Auth;

public class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    private static readonly System.Text.RegularExpressions.Regex UsernameRegex =
        new(@"^[a-zA-Z0-9_]+$", System.Text.RegularExpressions.RegexOptions.Compiled);

    public RegisterCommandValidator(MiniShopContext context)
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Username is required.")
            .MinimumLength(3).WithMessage("Username must be at least 3 characters.")
            .MaximumLength(50).WithMessage("Username must not exceed 50 characters.")
            .Matches(UsernameRegex).WithMessage("Username may only contain letters, numbers, and underscores.")
            .MustAsync(async (username, ct) =>
                !await context.Users.AnyAsync(u => u.Username.ToLower() == username.ToLower(), ct))
            .WithMessage("Username is already taken.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Email must be a valid email address.")
            .MaximumLength(255).WithMessage("Email must not exceed 255 characters.")
            .MustAsync(async (email, ct) =>
                !await context.Users.AnyAsync(u => u.Email.ToLower() == email.ToLower(), ct))
            .WithMessage("Email is already registered.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
            .MaximumLength(100).WithMessage("Password must not exceed 100 characters.")
            .Matches(@"[a-zA-Z]").WithMessage("Password must contain at least one letter.")
            .Matches(@"\d").WithMessage("Password must contain at least one number.");

        RuleFor(x => x.FullName)
            .MaximumLength(100).WithMessage("Full name must not exceed 100 characters.")
            .When(x => !string.IsNullOrEmpty(x.FullName));
    }
}
