using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Orders.Commands;
using MiniShop.Application.Validators.Orders;
using Xunit;

namespace MiniShop.Tests.Validators.Orders;

public class CreateOrderCommandValidatorTests
{
    private readonly CreateOrderCommandValidator _validator = new();

    [Fact]
    public void Validate_EmptyOrderItems_ReturnsError()
    {
        var result = _validator.Validate(new CreateOrderCommand
        {
            CustomerName = "Alice",
            CustomerEmail = "alice@test.com",
            OrderItems = new List<CreateOrderItemDTO>()
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "OrderItems");
    }

    [Fact]
    public void Validate_ZeroQuantityItem_ReturnsError()
    {
        var result = _validator.Validate(new CreateOrderCommand
        {
            CustomerName = "Alice",
            CustomerEmail = "alice@test.com",
            OrderItems = new List<CreateOrderItemDTO>
            {
                new() { ProductId = 1, Quantity = 0 }
            }
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName.Contains("Quantity"));
    }

    [Fact]
    public void Validate_InvalidEmail_ReturnsError()
    {
        var result = _validator.Validate(new CreateOrderCommand
        {
            CustomerName = "Alice",
            CustomerEmail = "notanemail",
            OrderItems = new List<CreateOrderItemDTO> { new() { ProductId = 1, Quantity = 1 } }
        });
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "CustomerEmail");
    }

    [Fact]
    public void Validate_ValidOrder_Passes()
    {
        var result = _validator.Validate(new CreateOrderCommand
        {
            CustomerName = "Alice",
            CustomerEmail = "alice@test.com",
            OrderItems = new List<CreateOrderItemDTO>
            {
                new() { ProductId = 1, Quantity = 2 }
            }
        });
        Assert.True(result.IsValid);
    }
}
