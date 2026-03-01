using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Orders.Commands;
using MiniShop.Application.Features.Orders.Handlers;
using MiniShop.Core.Entities;
using MiniShop.Infrastructure.Context;
using MiniShop.Core.Interfaces;
using Moq;
using Xunit;

namespace MiniShop.Tests.Features.Orders;

public class CreateOrderInventoryTests
{
    private static MiniShopContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new MiniShopContext(options);
    }

    private static INotificationService MockNotifications()
        => new Mock<INotificationService>().Object;

    [Fact]
    public async Task Handle_InsufficientStock_ThrowsValidationException()
    {
        var context = CreateContext();
        context.Products.Add(new Product
        {
            Id = 1, Name = "Widget", Price = 10m, Quantity = 2,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var handler = new CreateOrderCommandHandler(context, MockNotifications(), NullLogger<CreateOrderCommandHandler>.Instance);
        var command = new CreateOrderCommand
        {
            CustomerName = "Alice",
            CustomerEmail = "alice@test.com",
            OrderItems = new List<CreateOrderItemDTO> { new() { ProductId = 1, Quantity = 5 } }
        };

        var ex = await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("Insufficient stock", ex.Message);
        Assert.Contains("Widget", ex.Message);
    }

    [Fact]
    public async Task Handle_SufficientStock_DecrementsQuantity()
    {
        var context = CreateContext();
        context.Products.Add(new Product
        {
            Id = 1, Name = "Gadget", Price = 20m, Quantity = 10,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var handler = new CreateOrderCommandHandler(context, MockNotifications(), NullLogger<CreateOrderCommandHandler>.Instance);
        var command = new CreateOrderCommand
        {
            CustomerName = "Bob",
            CustomerEmail = "bob@test.com",
            OrderItems = new List<CreateOrderItemDTO> { new() { ProductId = 1, Quantity = 3 } }
        };

        await handler.Handle(command, CancellationToken.None);

        var product = await context.Products.FindAsync(1);
        Assert.Equal(7, product!.Quantity);
    }

    [Fact]
    public async Task Handle_ExactStock_Succeeds()
    {
        var context = CreateContext();
        context.Products.Add(new Product
        {
            Id = 1, Name = "Item", Price = 5m, Quantity = 3,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var handler = new CreateOrderCommandHandler(context, MockNotifications(), NullLogger<CreateOrderCommandHandler>.Instance);
        var command = new CreateOrderCommand
        {
            CustomerName = "Carol",
            CustomerEmail = "carol@test.com",
            OrderItems = new List<CreateOrderItemDTO> { new() { ProductId = 1, Quantity = 3 } }
        };

        await handler.Handle(command, CancellationToken.None);

        var product = await context.Products.FindAsync(1);
        Assert.Equal(0, product!.Quantity);
    }
}
