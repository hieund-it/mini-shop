using MediatR;
using Microsoft.Extensions.Logging;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Products.Commands;
using MiniShop.Core.Entities;
using MiniShop.Core.Exceptions;
using MiniShop.Core.Interfaces;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Products.Handlers;

public class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, ProductDTO>
{
    private readonly MiniShopContext _context;
    private readonly INotificationService _notifications;
    private readonly ILogger<UpdateProductCommandHandler>? _logger;

    public UpdateProductCommandHandler(MiniShopContext context, INotificationService notifications, ILogger<UpdateProductCommandHandler>? logger = null)
    {
        _context = context;
        _notifications = notifications;
        _logger = logger;
    }

    public async Task<ProductDTO> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _context.Products.FindAsync(new object[] { request.Id }, cancellationToken);
        if (product == null)
            throw new NotFoundException(nameof(Product), request.Id);

        product.Name = request.Name;
        product.Description = request.Description;
        product.Price = request.Price;
        product.Quantity = request.Quantity;
        product.UpdatedAt = DateTime.UtcNow;

        // EF Core change tracking detects modifications automatically; no need for explicit .Update()
        await _context.SaveChangesAsync(cancellationToken);

        try
        {
            await _notifications.NotifyProductCreatedOrUpdatedAsync(product.Id, product.Name, isNew: false, cancellationToken);
            await _notifications.NotifyLowStockAsync(product.Id, product.Name, product.Quantity, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Notification failed for product update {ProductId}", product.Id);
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
