using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Orders.Commands;
using MiniShop.Core.Entities;
using MiniShop.Core.Exceptions;
using MiniShop.Core.Interfaces;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Orders.Handlers;

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderDTO>
{
    private readonly MiniShopContext _context;
    private readonly INotificationService _notifications;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    // M5: ILogger required (always registered by DI — no need for nullable/optional)
    public CreateOrderCommandHandler(MiniShopContext context, INotificationService notifications, ILogger<CreateOrderCommandHandler> logger)
    {
        _context = context;
        _notifications = notifications;
        _logger = logger;
    }

    public async Task<OrderDTO> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        // Fetch product prices from DB — server is single source of truth for pricing
        var productIds = request.OrderItems.Select(i => i.ProductId).Distinct().ToList();
        var products = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        // Validate all products exist
        var missingIds = productIds.Except(products.Keys).ToList();
        if (missingIds.Count > 0)
            throw new NotFoundException($"Products not found: {string.Join(", ", missingIds)}");

        // M4: extracted shared order-building helpers; only stock-decrement differs by provider
        var isInMemory = _context.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) == true;
        Order order;

        if (isInMemory)
        {
            // InMemory (unit tests): non-atomic pre-check (InMemory doesn't support transactions)
            foreach (var item in request.OrderItems)
            {
                var product = products[item.ProductId];
                if (product.Quantity < item.Quantity)
                {
                    var failure = new ValidationFailure("OrderItems",
                        $"Insufficient stock for '{product.Name}'. Available: {product.Quantity}, Requested: {item.Quantity}");
                    throw new ValidationException(new[] { failure });
                }
                product.Quantity -= item.Quantity;
            }

            order = BuildOrder(request, products);
            await _context.Orders.AddAsync(order, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // SQL Server: atomic compare-and-decrement per item inside a single transaction.
            // ExecuteUpdateAsync generates: UPDATE Products SET Quantity -= n WHERE Id = x AND Quantity >= n
            // This prevents overselling under concurrent load — affected == 0 means insufficient stock.
            await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            foreach (var item in request.OrderItems)
            {
                var affected = await _context.Products
                    .Where(p => p.Id == item.ProductId && p.Quantity >= item.Quantity)
                    .ExecuteUpdateAsync(
                        s => s.SetProperty(p => p.Quantity, p => p.Quantity - item.Quantity),
                        cancellationToken);

                if (affected == 0)
                {
                    // Transaction rolls back automatically on dispose (no CommitAsync called)
                    var failure = new ValidationFailure("OrderItems",
                        $"Insufficient stock for '{products[item.ProductId].Name}'. Requested: {item.Quantity}");
                    throw new ValidationException(new[] { failure });
                }
            }

            order = BuildOrder(request, products);
            await _context.Orders.AddAsync(order, cancellationToken);
            // SaveChangesAsync detects existing transaction and skips creating a new one
            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }

        // Notify admins after DB commit — failure is non-critical
        try
        {
            await _notifications.NotifyNewOrderCreatedAsync(order.Id, order.UserId, order.CustomerName, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Notification failed for order creation {OrderId}", order.Id);
        }

        return OrderDtoMapper.ToDTO(order);
    }

    private static Order BuildOrder(CreateOrderCommand request, Dictionary<int, Product> products)
    {
        var orderItems = request.OrderItems.Select(oi =>
        {
            var product = products[oi.ProductId];
            return new OrderItem
            {
                ProductId = oi.ProductId,
                Quantity = oi.Quantity,
                UnitPrice = product.Price,
                Total = product.Price * oi.Quantity
            };
        }).ToList();

        return new Order
        {
            CustomerName = request.CustomerName,
            CustomerEmail = request.CustomerEmail,
            CustomerPhone = request.CustomerPhone ?? string.Empty,
            UserId = request.UserId,
            TotalAmount = orderItems.Sum(oi => oi.Total),
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            OrderItems = orderItems
        };
    }
}
