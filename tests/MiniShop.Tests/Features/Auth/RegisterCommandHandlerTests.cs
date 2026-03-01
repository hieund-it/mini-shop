using Microsoft.EntityFrameworkCore;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Auth.Commands;
using MiniShop.Application.Features.Auth.Handlers;
using MiniShop.Core.Entities;
using MiniShop.Core.Exceptions;
using MiniShop.Infrastructure.Context;
using Xunit;

namespace MiniShop.Tests.Features.Auth;

public class RegisterCommandHandlerTests
{
    private MiniShopContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new MiniShopContext(options);
    }

    [Fact]
    public async Task Handle_WithValidData_CreatesNewUser()
    {
        var context = CreateContext(Guid.NewGuid().ToString());

        var command = new RegisterCommand
        {
            Username = "newuser",
            Email = "newuser@example.com",
            Password = "password123",
            FullName = "New User"
        };

        var handler = new RegisterCommandHandler(context);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("newuser", result.Username);
        Assert.Equal("newuser@example.com", result.Email);
        Assert.Equal("New User", result.FullName);
        Assert.Equal("User", result.Role);
        Assert.True(result.IsActive);

        var saved = await context.Users.FirstOrDefaultAsync(u => u.Username == "newuser");
        Assert.NotNull(saved);
    }

    [Fact]
    public async Task Handle_WithExistingUsername_ThrowsConflictException()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);

        var existingUser = new User
        {
            Username = "newuser",
            Email = "existing@example.com",
            FullName = "Existing User",
            PasswordHash = "hash",
            Role = "User",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await context.Users.AddAsync(existingUser);
        await context.SaveChangesAsync();

        var command = new RegisterCommand
        {
            Username = "newuser",
            Email = "newuser@example.com",
            Password = "password123",
            FullName = "New User"
        };

        var handler = new RegisterCommandHandler(context);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithExistingEmail_ThrowsConflictException()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);

        var existingUser = new User
        {
            Username = "existinguser",
            Email = "newuser@example.com",
            FullName = "Existing User",
            PasswordHash = "hash",
            Role = "User",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await context.Users.AddAsync(existingUser);
        await context.SaveChangesAsync();

        var command = new RegisterCommand
        {
            Username = "newuser",
            Email = "newuser@example.com",
            Password = "password123",
            FullName = "New User"
        };

        var handler = new RegisterCommandHandler(context);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }
}
