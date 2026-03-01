using Microsoft.EntityFrameworkCore;
using MiniShop.Application.Features.Notifications.Commands;
using MiniShop.Application.Features.Notifications.Handlers;
using MiniShop.Core.Entities;
using MiniShop.Infrastructure.Context;
using Xunit;

namespace MiniShop.Tests.Features.Notifications;

public class MarkNotificationReadCommandHandlerTests
{
    private static MiniShopContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new MiniShopContext(options);
    }

    [Fact]
    public async Task Handle_OwnNotification_MarksAsRead()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var notification = new Notification
        {
            UserId = 1, Type = NotificationType.OrderStatusChanged,
            Title = "Test", Message = "Test", IsRead = false, CreatedAt = DateTime.UtcNow
        };
        context.Notifications.Add(notification);
        await context.SaveChangesAsync();

        var handler = new MarkNotificationReadCommandHandler(context);
        var result = await handler.Handle(new MarkNotificationReadCommand
            { NotificationId = notification.Id, UserId = 1, UserRole = "User" }, CancellationToken.None);

        Assert.True(result);
        var updated = await context.Notifications.FindAsync(notification.Id);
        Assert.True(updated!.IsRead);
        Assert.NotNull(updated.ReadAt);
    }

    [Fact]
    public async Task Handle_OtherUsersNotification_ReturnsFalse()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var notification = new Notification
        {
            UserId = 2, Type = NotificationType.OrderStatusChanged,
            Title = "Test", Message = "Test", IsRead = false, CreatedAt = DateTime.UtcNow
        };
        context.Notifications.Add(notification);
        await context.SaveChangesAsync();

        var handler = new MarkNotificationReadCommandHandler(context);
        var result = await handler.Handle(new MarkNotificationReadCommand
            { NotificationId = notification.Id, UserId = 1, UserRole = "User" }, CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task Handle_AdminRole_CanMarkAnyNotification()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var notification = new Notification
        {
            UserId = 2, Type = NotificationType.OrderStatusChanged,
            Title = "Test", Message = "Test", IsRead = false, CreatedAt = DateTime.UtcNow
        };
        context.Notifications.Add(notification);
        await context.SaveChangesAsync();

        var handler = new MarkNotificationReadCommandHandler(context);
        var result = await handler.Handle(new MarkNotificationReadCommand
            { NotificationId = notification.Id, UserId = 99, UserRole = "Admin" }, CancellationToken.None);

        Assert.True(result);
    }

    [Fact]
    public async Task Handle_NonExistentNotification_ReturnsFalse()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var handler = new MarkNotificationReadCommandHandler(context);
        var result = await handler.Handle(new MarkNotificationReadCommand
            { NotificationId = 999, UserId = 1, UserRole = "User" }, CancellationToken.None);

        Assert.False(result);
    }
}
