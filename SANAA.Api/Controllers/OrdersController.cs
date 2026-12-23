using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAA.Api.Application.Services;
using SANAA.Api.Contracts.Orders;
using SANAA.Api.Domain;
using SANAA.Api.Filters;

namespace SANAA.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = "Client,Artisan,Admin")]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<OrderPageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderPageDto>> GetPage(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var clientId))
        {
            return Unauthorized();
        }

        var result = await orderService.GetPageAsync(
            clientId,
            IsStaff(),
            page,
            pageSize,
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var clientId))
        {
            return Unauthorized();
        }

        var order = await orderService.GetByIdAsync(
            id,
            clientId,
            IsStaff(),
            cancellationToken);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Artisan,Admin")]
    [ValidateAntiForgeryHeader]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> UpdateStatus(
        Guid id,
        UpdateOrderStatusDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var authorId))
        {
            return Unauthorized();
        }

        if (!Enum.TryParse<OrderStatus>(request.Status, ignoreCase: false, out var requestedStatus)
            || !Enum.IsDefined(requestedStatus))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "The requested order status is invalid."
            });
        }

        var result = await orderService.UpdateStatusAsync(
            id,
            authorId,
            requestedStatus,
            request.Note,
            cancellationToken);
        return result.Outcome switch
        {
            UpdateOrderStatusOutcome.Updated => Ok(result.Order),
            UpdateOrderStatusOutcome.NotFound => NotFound(),
            UpdateOrderStatusOutcome.InvalidTransition => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The requested order-status transition is not allowed."
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(result.Outcome))
        };
    }

    private bool IsStaff() => User.IsInRole("Artisan") || User.IsInRole("Admin");

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
