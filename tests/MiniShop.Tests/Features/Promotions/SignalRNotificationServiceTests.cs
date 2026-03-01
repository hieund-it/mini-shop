using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MiniShop.Infrastructure.Context;
using MiniShop.Infrastructure.Hubs;
using MiniShop.Infrastructure.Services;
using Xunit;

namespace MiniShop.Tests.Features.Promotions;

public class SignalRNotificationServiceTests
{
    private static MiniShopContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new MiniShopContext(options);
    }

    private static IConfiguration CreateConfig()
        => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Notifications:LowStockThreshold"] = "10" })
            .Build();

    private static (SignalRNotificationService service, Mock<IClientProxy> allProxy, Mock<IClientProxy> groupProxy) CreateService(string groupName = "Admins")
    {
        var allProxy = new Mock<IClientProxy>();
        var groupProxy = new Mock<IClientProxy>();
        var mockClients = new Mock<IHubClients>();
        mockClients.Setup(c => c.All).Returns(allProxy.Object);
        mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(groupProxy.Object);

        var mockHubContext = new Mock<IHubContext<NotificationHub>>();
        mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        var service = new SignalRNotificationService(
            CreateContext(Guid.NewGuid().ToString()),
            mockHubContext.Object,
            NullLogger<SignalRNotificationService>.Instance,
            CreateConfig());

        return (service, allProxy, groupProxy);
    }

    [Fact]
    public async Task BroadcastPromotionAsync_SendsToAllClients()
    {
        var (service, allProxy, _) = CreateService();

        await service.BroadcastPromotionAsync("Sale", "50% off", 50m, DateTime.UtcNow.AddDays(1));

        allProxy.Verify(c => c.SendCoreAsync(
            "PromotionBroadcast",
            It.IsAny<object[]>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NotifyNewOrderCreatedAsync_SendsToAdminsGroup()
    {
        var (service, _, groupProxy) = CreateService("Admins");

        await service.NotifyNewOrderCreatedAsync(1, null, "Alice");

        groupProxy.Verify(c => c.SendCoreAsync(
            "ReceiveNotification",
            It.IsAny<object[]>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NotifyOrderDeletedAsync_SendsToAdminsGroup()
    {
        var allProxy = new Mock<IClientProxy>();
        var groupProxy = new Mock<IClientProxy>();
        var mockClients = new Mock<IHubClients>();
        mockClients.Setup(c => c.All).Returns(allProxy.Object);
        mockClients.Setup(c => c.Group("Admins")).Returns(groupProxy.Object);

        var mockHubContext = new Mock<IHubContext<NotificationHub>>();
        mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        var service = new SignalRNotificationService(
            CreateContext(Guid.NewGuid().ToString()),
            mockHubContext.Object,
            NullLogger<SignalRNotificationService>.Instance,
            CreateConfig());

        await service.NotifyOrderDeletedAsync(42);

        groupProxy.Verify(c => c.SendCoreAsync(
            "OrderDeleted",
            It.IsAny<object[]>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NotifyOrderStatusChangedAsync_WithUserId_PushesToBothGroups()
    {
        var adminProxy = new Mock<IClientProxy>();
        var userProxy = new Mock<IClientProxy>();
        var mockClients = new Mock<IHubClients>();
        mockClients.Setup(c => c.Group("Admins")).Returns(adminProxy.Object);
        mockClients.Setup(c => c.Group("user-5")).Returns(userProxy.Object);

        var mockHubContext = new Mock<IHubContext<NotificationHub>>();
        mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        var service = new SignalRNotificationService(
            CreateContext(Guid.NewGuid().ToString()),
            mockHubContext.Object,
            NullLogger<SignalRNotificationService>.Instance,
            CreateConfig());

        await service.NotifyOrderStatusChangedAsync(10, 5, MiniShop.Core.Entities.OrderStatus.Shipped);

        adminProxy.Verify(c => c.SendCoreAsync("ReceiveNotification", It.IsAny<object[]>(), It.IsAny<CancellationToken>()), Times.Once);
        userProxy.Verify(c => c.SendCoreAsync("ReceiveNotification", It.IsAny<object[]>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
