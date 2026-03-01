using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Orders.Commands;
using MiniShop.Application.Features.Orders.Handlers;
using MiniShop.Core.Entities;
using MiniShop.Infrastructure.Context;
using MiniShop.Core.Interfaces;
using Xunit;

namespace MiniShop.Tests.Features.Orders;

public class OrderHandlerNotificationTests
{
    private static MiniShopContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new MiniShopContext(options);
    }

    [Fact]
    public async Task CreateOrderCommand_NotifiesAdmins_OnSuccess()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var mockNotifications = new Mock<INotificationService>();

        var handler = new CreateOrderCommandHandler(context, mockNotifications.Object, NullLogger<CreateOrderCommandHandler>.Instance);
        var command = new CreateOrderCommand
        {
            CustomerName = "Alice",
            CustomerEmail = "alice@test.com",
            CustomerPhone = "123456",
            // TotalAmount removed — server-calculated; no OrderItems = totalAmount = 0
            OrderItems = new List<CreateOrderItemDTO>()
        };

        var result = await handler.Handle(command, CancellationToken.None);

        mockNotifications.Verify(n => n.NotifyNewOrderCreatedAsync(
            result.Id, null, "Alice", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateOrderCommand_NotifiesAdminsAndOwner_OnSuccess()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);
        var order = new Order
        {
            CustomerName = "Carol",
            CustomerEmail = "carol@test.com",
            CustomerPhone = "111",
            TotalAmount = 200m,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        context.Orders.Add(order);
        await context.SaveChangesAsync();

        var mockNotifications = new Mock<INotificationService>();
        var handler = new UpdateOrderCommandHandler(context, mockNotifications.Object, NullLogger<UpdateOrderCommandHandler>.Instance);

        await handler.Handle(new UpdateOrderCommand
        {
            Id = order.Id,
            CustomerName = "Carol",
            CustomerEmail = "carol@test.com",
            CustomerPhone = "111",
            // TotalAmount removed
            Status = OrderStatus.Shipped,
            // Admin context so no IDOR check
            IsAdmin = true
        }, CancellationToken.None);

        mockNotifications.Verify(n => n.NotifyOrderStatusChangedAsync(
            order.Id, null, OrderStatus.Shipped, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteOrderCommand_NotifiesAdmins_OnSuccess()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);
        var order = new Order
        {
            CustomerName = "Bob",
            CustomerEmail = "bob@test.com",
            CustomerPhone = "999",
            TotalAmount = 50m,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        context.Orders.Add(order);
        await context.SaveChangesAsync();

        var mockNotifications = new Mock<INotificationService>();
        var handler = new DeleteOrderCommandHandler(context, mockNotifications.Object, NullLogger<DeleteOrderCommandHandler>.Instance);

        await handler.Handle(new DeleteOrderCommand
        {
            Id = order.Id,
            IsAdmin = true
        }, CancellationToken.None);

        mockNotifications.Verify(n => n.NotifyOrderDeletedAsync(order.Id), Times.Once);
    }

    [Fact]
    public async Task CreateOrderCommand_NotificationFails_StillCreatesOrder()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var mockNotifications = new Mock<INotificationService>();
        mockNotifications
            .Setup(n => n.NotifyNewOrderCreatedAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("SignalR down"));

        var handler = new CreateOrderCommandHandler(context, mockNotifications.Object, NullLogger<CreateOrderCommandHandler>.Instance);
        var command = new CreateOrderCommand
        {
            CustomerName = "Dave",
            CustomerEmail = "dave@test.com",
            CustomerPhone = "777",
            // TotalAmount removed
            OrderItems = new List<CreateOrderItemDTO>()
        };

        // Should not throw even when notification service fails
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Dave", result.CustomerName);
    }

    [Fact]
    public async Task UpdateOrderCommand_DifferentUser_ThrowsForbidden()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);
        var order = new Order
        {
            CustomerName = "Eve",
            CustomerEmail = "eve@test.com",
            CustomerPhone = "555",
            TotalAmount = 100m,
            UserId = 42,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        context.Orders.Add(order);
        await context.SaveChangesAsync();

        var mockNotifications = new Mock<INotificationService>();
        var handler = new UpdateOrderCommandHandler(context, mockNotifications.Object, NullLogger<UpdateOrderCommandHandler>.Instance);

        // User 99 tries to update order belonging to user 42
        await Assert.ThrowsAsync<MiniShop.Core.Exceptions.ForbiddenException>(() =>
            handler.Handle(new UpdateOrderCommand
            {
                Id = order.Id,
                CustomerName = "Eve",
                CustomerEmail = "eve@test.com",
                CustomerPhone = "555",
                Status = OrderStatus.Shipped,
                RequestingUserId = 99,
                IsAdmin = false
            }, CancellationToken.None));
    }
}
