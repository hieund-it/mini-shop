using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using MiniShop.Core.Entities;
using MiniShop.Infrastructure.Context;
using MiniShop.Infrastructure.Hubs;
using MiniShop.Infrastructure.Services;
using Moq;
using Xunit;

namespace MiniShop.Tests.Features.Notifications;

public class SignalRNotificationServiceTests
{
    private static MiniShopContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new MiniShopContext(options);
    }

    private static (Mock<IHubContext<NotificationHub>> HubContext, Mock<IClientProxy> ClientProxy) CreateMockHub()
    {
        var clientProxy = new Mock<IClientProxy>();
        var hubClients = new Mock<IHubClients>();
        hubClients.Setup(c => c.Group(It.IsAny<string>())).Returns(clientProxy.Object);

        var hubContext = new Mock<IHubContext<NotificationHub>>();
        hubContext.Setup(h => h.Clients).Returns(hubClients.Object);

        return (hubContext, clientProxy);
    }

    private static IConfiguration CreateConfig(int lowStockThreshold = 10)
        => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Notifications:LowStockThreshold"] = lowStockThreshold.ToString()
            })
            .Build();

    [Fact]
    public async Task NotifyNewOrderCreatedAsync_PersistsNotification_AndPushesToAdmins()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var (hubContext, clientProxy) = CreateMockHub();

        var service = new SignalRNotificationService(
            context, hubContext.Object,
            NullLogger<SignalRNotificationService>.Instance,
            CreateConfig());

        await service.NotifyNewOrderCreatedAsync(1, 42, "John Doe");

        var saved = await context.Notifications.FirstOrDefaultAsync();
        Assert.NotNull(saved);
        Assert.Equal(NotificationType.NewOrderCreated, saved.Type);
        Assert.Equal("Admin", saved.TargetRole);

        clientProxy.Verify(c => c.SendCoreAsync(
            "ReceiveNotification",
            It.IsAny<object?[]>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NotifyLowStockAsync_BelowThreshold_CreatesAlert()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var (hubContext, _) = CreateMockHub();

        var service = new SignalRNotificationService(
            context, hubContext.Object,
            NullLogger<SignalRNotificationService>.Instance,
            CreateConfig(lowStockThreshold: 10));

        await service.NotifyLowStockAsync(1, "Widget", 5);

        var saved = await context.Notifications.FirstOrDefaultAsync();
        Assert.NotNull(saved);
        Assert.Equal(NotificationType.LowStockAlert, saved.Type);
        Assert.Contains("5 units", saved.Message);
    }

    [Fact]
    public async Task NotifyLowStockAsync_AboveThreshold_DoesNothing()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var (hubContext, _) = CreateMockHub();

        var service = new SignalRNotificationService(
            context, hubContext.Object,
            NullLogger<SignalRNotificationService>.Instance,
            CreateConfig(lowStockThreshold: 10));

        await service.NotifyLowStockAsync(1, "Widget", 15);

        var count = await context.Notifications.CountAsync();
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task NotifyOrderStatusChangedAsync_WithUserId_CreatesTwoNotifications()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var (hubContext, _) = CreateMockHub();

        var service = new SignalRNotificationService(
            context, hubContext.Object,
            NullLogger<SignalRNotificationService>.Instance,
            CreateConfig());

        await service.NotifyOrderStatusChangedAsync(1, 42, OrderStatus.Shipped);

        var notifications = await context.Notifications.ToListAsync();
        Assert.Equal(2, notifications.Count);
        Assert.Contains(notifications, n => n.TargetRole == "Admin");
        Assert.Contains(notifications, n => n.UserId == 42);
    }
}
