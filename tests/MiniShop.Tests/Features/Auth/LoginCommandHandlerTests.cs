using Microsoft.EntityFrameworkCore;
using Moq;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Auth.Commands;
using MiniShop.Application.Features.Auth.Handlers;
using MiniShop.Core.Entities;
using MiniShop.Infrastructure.Context;
using MiniShop.Core.Interfaces;
using Xunit;

namespace MiniShop.Tests.Features.Auth;

public class LoginCommandHandlerTests
{
    private MiniShopContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new MiniShopContext(options);
    }

    [Fact]
    public async Task Handle_WithValidCredentials_ReturnsLoginResponse()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("password123");
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            FullName = "Test User",
            PasswordHash = hashedPassword,
            Role = "User",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        var mockTokenService = new Mock<ITokenService>();
        mockTokenService.Setup(x => x.GenerateToken(It.IsAny<User>())).Returns("jwt-token-123");

        var handler = new LoginCommandHandler(context, mockTokenService.Object);
        var command = new LoginCommand { Username = "testuser", Password = "password123" };

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("testuser", result.Username);
        Assert.Equal("jwt-token-123", result.Token);
    }

    [Fact]
    public async Task Handle_WithInvalidPassword_ThrowsUnauthorizedAccessException()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("password123");
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            FullName = "Test User",
            PasswordHash = hashedPassword,
            Role = "User",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        var mockTokenService = new Mock<ITokenService>();
        var handler = new LoginCommandHandler(context, mockTokenService.Object);
        var command = new LoginCommand { Username = "testuser", Password = "wrongpassword" };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithNonExistentUser_ThrowsUnauthorizedAccessException()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var mockTokenService = new Mock<ITokenService>();
        var handler = new LoginCommandHandler(context, mockTokenService.Object);
        var command = new LoginCommand { Username = "nonexistent", Password = "password123" };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithInactiveUser_ThrowsUnauthorizedAccessException()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("password123");
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            FullName = "Test User",
            PasswordHash = hashedPassword,
            Role = "User",
            IsActive = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        var mockTokenService = new Mock<ITokenService>();
        var handler = new LoginCommandHandler(context, mockTokenService.Object);
        var command = new LoginCommand { Username = "testuser", Password = "password123" };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => handler.Handle(command, CancellationToken.None));
    }
}
