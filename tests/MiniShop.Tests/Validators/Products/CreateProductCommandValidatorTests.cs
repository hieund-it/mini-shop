using MiniShop.Application.Features.Products.Commands;
using MiniShop.Application.Validators.Products;
using Xunit;

namespace MiniShop.Tests.Validators.Products;

public class CreateProductCommandValidatorTests
{
    private readonly CreateProductCommandValidator _validator = new();

    [Fact]
    public void Validate_NegativePrice_ReturnsError()
    {
        var result = _validator.Validate(new CreateProductCommand
        {
            Name = "Widget",
            Price = -10m,
            Quantity = 5
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Price");
    }

    [Fact]
    public void Validate_ZeroPrice_ReturnsError()
    {
        var result = _validator.Validate(new CreateProductCommand
        {
            Name = "Widget",
            Price = 0m,
            Quantity = 5
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Price");
    }

    [Fact]
    public void Validate_NegativeQuantity_ReturnsError()
    {
        var result = _validator.Validate(new CreateProductCommand
        {
            Name = "Widget",
            Price = 9.99m,
            Quantity = -5
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Quantity");
    }

    [Fact]
    public void Validate_EmptyName_ReturnsError()
    {
        var result = _validator.Validate(new CreateProductCommand
        {
            Name = "",
            Price = 9.99m,
            Quantity = 5
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Name");
    }

    [Fact]
    public void Validate_ValidProduct_Passes()
    {
        var result = _validator.Validate(new CreateProductCommand
        {
            Name = "Widget",
            Price = 9.99m,
            Quantity = 0 // zero is valid (out of stock)
        });
        Assert.True(result.IsValid);
    }
}
