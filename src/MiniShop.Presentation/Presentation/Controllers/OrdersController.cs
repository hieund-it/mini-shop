using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Orders.Commands;
using MiniShop.Application.Features.Orders.Queries;
using MiniShop.Core.Entities;

namespace MiniShop.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrdersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Extracts user ID and admin role from JWT claims.</summary>
    private (int? userId, bool isAdmin) GetUserContext()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        int? userId = int.TryParse(userIdClaim, out var parsed) ? parsed : null;
        var isAdmin = User.IsInRole("Admin");
        return (userId, isAdmin);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrderDTO>>> GetAllOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var (userId, isAdmin) = GetUserContext();
        var orders = await _mediator.Send(new GetAllOrdersQuery
        {
            RequestingUserId = userId,
            IsAdmin = isAdmin,
            Page = page,
            PageSize = Math.Clamp(pageSize, 1, 200)
        });
        return Ok(orders);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderDTO>> GetOrderById(int id)
    {
        var (userId, isAdmin) = GetUserContext();
        var order = await _mediator.Send(new GetOrderByIdQuery
        {
            Id = id,
            RequestingUserId = userId,
            IsAdmin = isAdmin
        });
        return Ok(order);
    }

    [HttpPost]
    public async Task<ActionResult<OrderDTO>> CreateOrder([FromBody] CreateOrderDTO createOrderDto)
    {
        var (userId, _) = GetUserContext();
        var command = new CreateOrderCommand
        {
            CustomerName = createOrderDto.CustomerName,
            CustomerEmail = createOrderDto.CustomerEmail,
            CustomerPhone = createOrderDto.CustomerPhone,
            UserId = userId,
            OrderItems = createOrderDto.OrderItems
        };

        var order = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, order);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateOrder(int id, [FromBody] UpdateOrderDTO updateOrderDto)
    {
        if (id != updateOrderDto.Id)
            return BadRequest("ID mismatch");

        var (userId, isAdmin) = GetUserContext();
        var command = new UpdateOrderCommand
        {
            Id = updateOrderDto.Id,
            CustomerName = updateOrderDto.CustomerName,
            CustomerEmail = updateOrderDto.CustomerEmail,
            CustomerPhone = updateOrderDto.CustomerPhone,
            Status = (OrderStatus)updateOrderDto.Status,
            RequestingUserId = userId,
            IsAdmin = isAdmin
        };

        var order = await _mediator.Send(command);
        return Ok(order);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOrder(int id)
    {
        var (userId, isAdmin) = GetUserContext();
        await _mediator.Send(new DeleteOrderCommand
        {
            Id = id,
            RequestingUserId = userId,
            IsAdmin = isAdmin
        });
        return NoContent();
    }
}
