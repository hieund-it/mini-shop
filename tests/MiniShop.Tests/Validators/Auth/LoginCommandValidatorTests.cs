using MiniShop.Application.Features.Auth.Commands;
using MiniShop.Application.Validators.Auth;
using Xunit;

namespace MiniShop.Tests.Validators.Auth;

public class LoginCommandValidatorTests
{
    private readonly LoginCommandValidator _validator = new();

    [Fact]
    public void Validate_EmptyUsername_ReturnsError()
    {
        var result = _validator.Validate(new LoginCommand { Username = "", Password = "password123" });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Username");
    }

    [Fact]
    public void Validate_ShortUsername_ReturnsError()
    {
        var result = _validator.Validate(new LoginCommand { Username = "ab", Password = "password123" });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Username");
    }

    [Fact]
    public void Validate_EmptyPassword_ReturnsError()
    {
        var result = _validator.Validate(new LoginCommand { Username = "validuser", Password = "" });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Password");
    }

    [Fact]
    public void Validate_ShortPassword_ReturnsError()
    {
        var result = _validator.Validate(new LoginCommand { Username = "validuser", Password = "abc" });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Password");
    }

    [Fact]
    public void Validate_ValidCredentials_Passes()
    {
        var result = _validator.Validate(new LoginCommand { Username = "validuser", Password = "password123" });
        Assert.True(result.IsValid);
    }
}
