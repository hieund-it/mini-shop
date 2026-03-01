using MiniShop.Application.Features.Products.Queries;
using MiniShop.Application.Validators.Products;
using Xunit;

namespace MiniShop.Tests.Validators.Products;

public class GetProductByIdQueryValidatorTests
{
    private readonly GetProductByIdQueryValidator _validator = new();

    [Fact]
    public void Validate_ValidId_Passes()
    {
        var result = _validator.Validate(new GetProductByIdQuery { Id = 1 });
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ZeroId_ReturnsError()
    {
        var result = _validator.Validate(new GetProductByIdQuery { Id = 0 });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Id");
    }

    [Fact]
    public void Validate_NegativeId_ReturnsError()
    {
        var result = _validator.Validate(new GetProductByIdQuery { Id = -10 });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Id");
    }
}
