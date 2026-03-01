using Microsoft.EntityFrameworkCore;
using MiniShop.Application.Features.Products.Commands;
using MiniShop.Application.Features.Products.Handlers;
using MiniShop.Application.Features.Products.Queries;
using MiniShop.Core.Entities;
using MiniShop.Infrastructure.Context;
using MiniShop.Core.Interfaces;
using Moq;
using Xunit;

namespace MiniShop.Tests.Features.Products;

public class ProductCommandHandlerTests
{
    private MiniShopContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new MiniShopContext(options);
    }

    private static INotificationService CreateMockNotificationService()
        => new Mock<INotificationService>().Object;

    [Fact]
    public async Task CreateProductCommandHandler_WithValidData_CreatesProduct()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var command = new CreateProductCommand
        {
            Name = "Test Product",
            Description = "Test Description",
            Price = 99.99m,
            Quantity = 10
        };

        var handler = new CreateProductCommandHandler(context, CreateMockNotificationService());

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Test Product", result.Name);
        Assert.Equal("Test Description", result.Description);
        Assert.Equal(99.99m, result.Price);
        Assert.Equal(10, result.Quantity);

        var saved = await context.Products.FindAsync(result.Id);
        Assert.NotNull(saved);
    }

    [Fact]
    public async Task UpdateProductCommandHandler_WithValidData_UpdatesProduct()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);

        var product = new Product { Id = 1, Name = "Old Name", Description = "Old", Price = 50m, Quantity = 5, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        await context.Products.AddAsync(product);
        await context.SaveChangesAsync();

        var command = new UpdateProductCommand { Id = 1, Name = "Updated Name", Description = "Updated Description", Price = 99.99m, Quantity = 10 };
        var handler = new UpdateProductCommandHandler(context, CreateMockNotificationService());

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Updated Name", result.Name);
        Assert.Equal(99.99m, result.Price);

        var updated = await context.Products.FindAsync(1);
        Assert.Equal("Updated Name", updated!.Name);
    }

    [Fact]
    public async Task DeleteProductCommandHandler_WithValidId_DeletesProduct()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);

        var product = new Product { Id = 1, Name = "To Delete", Description = "Desc", Price = 10m, Quantity = 1, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        await context.Products.AddAsync(product);
        await context.SaveChangesAsync();

        var command = new DeleteProductCommand { Id = 1 };
        var handler = new DeleteProductCommandHandler(context);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result);
        var deleted = await context.Products.FindAsync(1);
        Assert.Null(deleted);
    }
}

public class ProductQueryHandlerTests
{
    private MiniShopContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<MiniShopContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new MiniShopContext(options);
    }

    [Fact]
    public async Task GetAllProductsQueryHandler_ReturnsAllProducts()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);

        var products = new List<Product>
        {
            new Product { Name = "Product 1", Description = "Description 1", Price = 99.99m, Quantity = 10, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Product { Name = "Product 2", Description = "Description 2", Price = 49.99m, Quantity = 20, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        };

        await context.Products.AddRangeAsync(products);
        await context.SaveChangesAsync();

        var query = new GetAllProductsQuery();
        var handler = new GetAllProductsQueryHandler(context);

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task GetProductByIdQueryHandler_WithValidId_ReturnsProduct()
    {
        var dbName = Guid.NewGuid().ToString();
        var context = CreateContext(dbName);

        var product = new Product { Id = 1, Name = "Test Product", Description = "Test Description", Price = 99.99m, Quantity = 10, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        await context.Products.AddAsync(product);
        await context.SaveChangesAsync();

        var query = new GetProductByIdQuery { Id = 1 };
        var handler = new GetProductByIdQueryHandler(context);

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal("Test Product", result.Name);
    }

    [Fact]
    public async Task GetProductByIdQueryHandler_WithInvalidId_ReturnsNull()
    {
        var context = CreateContext(Guid.NewGuid().ToString());
        var query = new GetProductByIdQuery { Id = 999 };
        var handler = new GetProductByIdQueryHandler(context);

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.Null(result);
    }
}
