using MediatR;
using Microsoft.Extensions.Logging;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Products.Commands;
using MiniShop.Core.Entities;
using MiniShop.Core.Interfaces;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Products.Handlers;

public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, ProductDTO>
{
    private readonly MiniShopContext _context;
    private readonly INotificationService _notifications;
    private readonly ILogger<CreateProductCommandHandler>? _logger;

    public CreateProductCommandHandler(MiniShopContext context, INotificationService notifications, ILogger<CreateProductCommandHandler>? logger = null)
    {
        _context = context;
        _notifications = notifications;
        _logger = logger;
    }

    public async Task<ProductDTO> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var product = new Product
        {
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            Quantity = request.Quantity,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _context.Products.AddAsync(product, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        try
        {
            await _notifications.NotifyProductCreatedOrUpdatedAsync(product.Id, product.Name, isNew: true, cancellationToken);
            await _notifications.NotifyLowStockAsync(product.Id, product.Name, product.Quantity, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Notification failed for product creation {ProductId}", product.Id);
        }

        return new ProductDTO
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            Quantity = product.Quantity,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt
        };
    }
}
