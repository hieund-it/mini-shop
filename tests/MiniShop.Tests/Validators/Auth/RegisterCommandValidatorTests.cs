using Microsoft.EntityFrameworkCore;
using MiniShop.Application.Features.Auth.Commands;
using MiniShop.Application.Validators.Auth;
using MiniShop.Core.Entities;
using MiniShop.Infrastructure.Context;
using Xunit;

namespace MiniShop.Tests.Validators.Auth;

public class RegisterCommandValidatorTests
{
    private static MiniShopContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new MiniShopContext(options);
    }

    [Fact]
    public async Task Validate_InvalidEmail_ReturnsError()
    {
        var validator = new RegisterCommandValidator(CreateContext());
        var result = await validator.ValidateAsync(new RegisterCommand
        {
            Username = "validuser",
            Email = "notanemail",
            Password = "Password1"
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Email");
    }

    [Fact]
    public async Task Validate_WeakPasswordNoNumber_ReturnsError()
    {
        var validator = new RegisterCommandValidator(CreateContext());
        var result = await validator.ValidateAsync(new RegisterCommand
        {
            Username = "validuser",
            Email = "test@example.com",
            Password = "onlyletters"
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Password");
    }

    [Fact]
    public async Task Validate_WeakPasswordTooShort_ReturnsError()
    {
        var validator = new RegisterCommandValidator(CreateContext());
        var result = await validator.ValidateAsync(new RegisterCommand
        {
            Username = "validuser",
            Email = "test@example.com",
            Password = "Ab1"
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Password");
    }

    [Fact]
    public async Task Validate_UsernameWithSpecialChars_ReturnsError()
    {
        var validator = new RegisterCommandValidator(CreateContext());
        var result = await validator.ValidateAsync(new RegisterCommand
        {
            Username = "user<script>",
            Email = "test@example.com",
            Password = "Password1"
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Username");
    }

    [Fact]
    public async Task Validate_ValidRegistration_Passes()
    {
        var validator = new RegisterCommandValidator(CreateContext());
        var result = await validator.ValidateAsync(new RegisterCommand
        {
            Username = "valid_user",
            Email = "test@example.com",
            Password = "Password1"
        });
        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validate_DuplicateUsername_ReturnsError()
    {
        var context = CreateContext();
        context.Users.Add(new User
        {
            Username = "existing_user",
            Email = "other@example.com",
            PasswordHash = "hash",
            Role = "User",
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var validator = new RegisterCommandValidator(context);
        var result = await validator.ValidateAsync(new RegisterCommand
        {
            Username = "existing_user",
            Email = "new@example.com",
            Password = "Password1"
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Username" && e.ErrorMessage == "Username is already taken.");
    }

    [Fact]
    public async Task Validate_DuplicateEmail_ReturnsError()
    {
        var context = CreateContext();
        context.Users.Add(new User
        {
            Username = "some_user",
            Email = "taken@example.com",
            PasswordHash = "hash",
            Role = "User",
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var validator = new RegisterCommandValidator(context);
        var result = await validator.ValidateAsync(new RegisterCommand
        {
            Username = "new_user",
            Email = "taken@example.com",
            Password = "Password1"
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Email" && e.ErrorMessage == "Email is already registered.");
    }
}
