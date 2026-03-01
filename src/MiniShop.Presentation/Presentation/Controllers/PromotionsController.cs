using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Promotions.Commands;

namespace MiniShop.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class PromotionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public PromotionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Create a promotion and broadcast it to all connected users via SignalR.
    /// Only accessible by Admins.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<PromotionDTO>> CreatePromotion([FromBody] CreatePromotionDTO dto)
    {
        var command = new CreatePromotionCommand
        {
            Title = dto.Title,
            Description = dto.Description,
            DiscountPercent = dto.DiscountPercent,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate
        };

        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(CreatePromotion), new { id = result.Id }, result);
    }
}
