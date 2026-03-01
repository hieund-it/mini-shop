using Microsoft.EntityFrameworkCore;
using MiniShop.Application.Features.Notifications.Handlers;
using MiniShop.Application.Features.Notifications.Queries;
using MiniShop.Core.Entities;
using MiniShop.Infrastructure.Context;
using Xunit;

namespace MiniShop.Tests.Features.Notifications;

public class GetNotificationsQueryHandlerTests
{
    private static MiniShopContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new MiniShopContext(options);
    }

    [Fact]
    public async Task Handle_AdminRole_ReturnsAdminTargetedAndOwnNotificationsOnly()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        context.Notifications.AddRange(
            // Admin-targeted — visible to any admin
            new Notification { UserId = null, TargetRole = "Admin", Type = NotificationType.NewOrderCreated,
                Title = "Admin Notif", Message = "Test", CreatedAt = DateTime.UtcNow },
            // Admin's own personal notification (UserId = 99)
            new Notification { UserId = 99, TargetRole = null, Type = NotificationType.OrderStatusChanged,
                Title = "Admin Own Notif", Message = "Test", CreatedAt = DateTime.UtcNow },
            // Another user's private notification — must NOT be visible to admin 99
            new Notification { UserId = 1, TargetRole = null, Type = NotificationType.OrderStatusChanged,
                Title = "User 1 Private Notif", Message = "Test", CreatedAt = DateTime.UtcNow }
        );
        await context.SaveChangesAsync();

        var handler = new GetNotificationsQueryHandler(context);
        var result = await handler.Handle(new GetNotificationsQuery
            { UserId = 99, UserRole = "Admin", Page = 1, PageSize = 20 }, CancellationToken.None);

        // Admin 99 should see admin-targeted + own notifications, NOT other users' private notifications
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.DoesNotContain(result.Items, n => n.Title == "User 1 Private Notif");
    }

    [Fact]
    public async Task Handle_UserRole_ReturnsOnlyOwnNotifications()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        context.Notifications.AddRange(
            new Notification { UserId = 1, TargetRole = null, Type = NotificationType.OrderStatusChanged,
                Title = "My Notif", Message = "Test", CreatedAt = DateTime.UtcNow },
            new Notification { UserId = 2, TargetRole = null, Type = NotificationType.OrderStatusChanged,
                Title = "Other User", Message = "Test", CreatedAt = DateTime.UtcNow },
            new Notification { UserId = null, TargetRole = "Admin", Type = NotificationType.LowStockAlert,
                Title = "Admin Only", Message = "Test", CreatedAt = DateTime.UtcNow }
        );
        await context.SaveChangesAsync();

        var handler = new GetNotificationsQueryHandler(context);
        var result = await handler.Handle(new GetNotificationsQuery
            { UserId = 1, UserRole = "User", Page = 1, PageSize = 20 }, CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("My Notif", result.Items[0].Title);
    }

    [Fact]
    public async Task Handle_Pagination_ReturnsCorrectPage()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        for (int i = 0; i < 5; i++)
        {
            context.Notifications.Add(new Notification
            {
                UserId = 1, Type = NotificationType.OrderStatusChanged,
                Title = $"Notif {i}", Message = "Test",
                CreatedAt = DateTime.UtcNow.AddMinutes(-i)
            });
        }
        await context.SaveChangesAsync();

        var handler = new GetNotificationsQueryHandler(context);
        var result = await handler.Handle(new GetNotificationsQuery
            { UserId = 1, UserRole = "User", Page = 1, PageSize = 2 }, CancellationToken.None);

        Assert.Equal(5, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.True(result.HasMore);
    }
}
