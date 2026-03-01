using Microsoft.EntityFrameworkCore;
using Moq;
using MiniShop.Application.Features.Promotions.Commands;
using MiniShop.Application.Features.Promotions.Handlers;
using MiniShop.Infrastructure.Context;
using MiniShop.Core.Interfaces;
using Xunit;

namespace MiniShop.Tests.Features.Promotions;

public class CreatePromotionCommandHandlerTests
{
    private static MiniShopContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new MiniShopContext(options);
    }

    [Fact]
    public async Task CreatePromotionCommand_WithValidData_SavesAndBroadcasts()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var mockNotifications = new Mock<INotificationService>();
        mockNotifications
            .Setup(n => n.BroadcastPromotionAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<DateTime>()))
            .Returns(Task.CompletedTask);

        var handler = new CreatePromotionCommandHandler(context, mockNotifications.Object);

        var command = new CreatePromotionCommand
        {
            Title = "Summer Sale",
            Description = "20% off all items",
            DiscountPercent = 20m,
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7)
        };

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Summer Sale", result.Title);
        Assert.Equal(20m, result.DiscountPercent);

        var saved = await context.Promotions.FindAsync(result.Id);
        Assert.NotNull(saved);

        // Verify broadcast was called exactly once with correct args
        mockNotifications.Verify(n => n.BroadcastPromotionAsync(
            "Summer Sale",
            "20% off all items",
            20m,
            It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task CreatePromotionCommand_BroadcastFails_StillReturnsResult()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var mockNotifications = new Mock<INotificationService>();
        mockNotifications
            .Setup(n => n.BroadcastPromotionAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<DateTime>()))
            .ThrowsAsync(new Exception("SignalR unavailable"));

        var handler = new CreatePromotionCommandHandler(context, mockNotifications.Object);

        var command = new CreatePromotionCommand
        {
            Title = "Flash Deal",
            Description = "10% off",
            DiscountPercent = 10m,
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(1)
        };

        // Should not throw even if broadcast fails
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Flash Deal", result.Title);
    }
}
