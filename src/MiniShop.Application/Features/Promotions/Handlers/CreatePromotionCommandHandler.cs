using MediatR;
using Microsoft.Extensions.Logging;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Promotions.Commands;
using MiniShop.Core.Interfaces;
using MiniShop.Core.Entities;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Promotions.Handlers;

public class CreatePromotionCommandHandler : IRequestHandler<CreatePromotionCommand, PromotionDTO>
{
    private readonly MiniShopContext _context;
    private readonly INotificationService _notifications;
    private readonly ILogger<CreatePromotionCommandHandler>? _logger;

    public CreatePromotionCommandHandler(MiniShopContext context, INotificationService notifications, ILogger<CreatePromotionCommandHandler>? logger = null)
    {
        _context = context;
        _notifications = notifications;
        _logger = logger;
    }

    public async Task<PromotionDTO> Handle(CreatePromotionCommand request, CancellationToken cancellationToken)
    {
        var promotion = new Promotion
        {
            Title = request.Title,
            Description = request.Description,
            DiscountPercent = request.DiscountPercent,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            CreatedAt = DateTime.UtcNow
        };

        await _context.Promotions.AddAsync(promotion, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        // Broadcast to all connected users; failure is non-critical
        try
        {
            await _notifications.BroadcastPromotionAsync(
                promotion.Title,
                promotion.Description,
                promotion.DiscountPercent,
                promotion.EndDate);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Broadcast failed for promotion {PromotionId}", promotion.Id);
        }

        return new PromotionDTO
        {
            Id = promotion.Id,
            Title = promotion.Title,
            Description = promotion.Description,
            DiscountPercent = promotion.DiscountPercent,
            StartDate = promotion.StartDate,
            EndDate = promotion.EndDate,
            CreatedAt = promotion.CreatedAt
        };
    }
}
