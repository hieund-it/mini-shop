using MiniShop.Application.DTOs;
using MiniShop.Core.Entities;

namespace MiniShop.Application.Features.Orders;

/// <summary>
/// Shared Order → OrderDTO mapping. Eliminates duplication across all order handlers.
/// </summary>
internal static class OrderDtoMapper
{
    internal static OrderDTO ToDTO(Order order) => new()
    {
        Id = order.Id,
        CustomerName = order.CustomerName,
        CustomerEmail = order.CustomerEmail,
        CustomerPhone = order.CustomerPhone,
        TotalAmount = order.TotalAmount,
        Status = (int)order.Status,
        CreatedAt = order.CreatedAt,
        UpdatedAt = order.UpdatedAt,
        OrderItems = order.OrderItems.Select(oi => new OrderItemDTO
        {
            Id = oi.Id,
            ProductId = oi.ProductId,
            Quantity = oi.Quantity,
            UnitPrice = oi.UnitPrice,
            Total = oi.Total
        }).ToList()
    };
}
