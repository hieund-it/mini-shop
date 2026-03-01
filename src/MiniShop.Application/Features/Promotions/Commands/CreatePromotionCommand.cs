using MediatR;
using MiniShop.Application.DTOs;

namespace MiniShop.Application.Features.Promotions.Commands;

public class CreatePromotionCommand : IRequest<PromotionDTO>
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal DiscountPercent { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}
