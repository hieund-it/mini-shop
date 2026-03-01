using MiniShop.Application.Features.Orders.Commands;
using MiniShop.Application.Validators.Orders;
using Xunit;

namespace MiniShop.Tests.Validators.Orders;

public class DeleteOrderCommandValidatorTests
{
    private readonly DeleteOrderCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidId_Passes()
    {
        var result = _validator.Validate(new DeleteOrderCommand { Id = 5 });
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ZeroId_ReturnsError()
    {
        var result = _validator.Validate(new DeleteOrderCommand { Id = 0 });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Id");
    }

    [Fact]
    public void Validate_NegativeId_ReturnsError()
    {
        var result = _validator.Validate(new DeleteOrderCommand { Id = -1 });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Id");
    }

    [Fact]
    public void Validate_NullRequestingUserId_Passes()
    {
        var result = _validator.Validate(new DeleteOrderCommand { Id = 1, RequestingUserId = null });
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_PositiveRequestingUserId_Passes()
    {
        var result = _validator.Validate(new DeleteOrderCommand { Id = 1, RequestingUserId = 3 });
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ZeroRequestingUserId_ReturnsError()
    {
        var result = _validator.Validate(new DeleteOrderCommand { Id = 1, RequestingUserId = 0 });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "RequestingUserId");
    }
}
