using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAA.Api.Application.Services;
using SANAA.Api.Contracts.Requests;
using SANAA.Api.Filters;

namespace SANAA.Api.Controllers;

[ApiController]
[Route("api/requests")]
[Authorize(Roles = "Client,Artisan,Admin")]
public sealed class RequestsController(IRequestService requestService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<RequestPageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RequestPageDto>> GetPage(
        [FromQuery, RegularExpression("^(Submitted|Quoted|Accepted|Cancelled)$")] string? status,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await requestService.GetPageAsync(
            userId,
            IsStaff(),
            status,
            page,
            pageSize,
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<RequestDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RequestDetailDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var request = await requestService.GetByIdAsync(
            id,
            userId,
            IsStaff(),
            cancellationToken);
        return request is null ? NotFound() : Ok(request);
    }

    [HttpPost]
    [Authorize(Roles = "Client")]
    [ValidateAntiForgeryHeader]
    [ProducesResponseType<RequestSummaryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RequestSummaryDto>> Create(
        CreateRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var clientId))
        {
            return Unauthorized();
        }

        var created = await requestService.CreateAsync(clientId, request, cancellationToken);
        if (created is null)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "The selected product is not available.");
        }

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:guid}/messages")]
    [ValidateAntiForgeryHeader]
    [ProducesResponseType<RequestMessageDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RequestMessageDto>> AddMessage(
        Guid id,
        CreateRequestMessageDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var authorId))
        {
            return Unauthorized();
        }

        var message = await requestService.AddMessageAsync(
            id,
            authorId,
            IsStaff(),
            request.Body,
            cancellationToken);
        if (message is null)
        {
            return NotFound();
        }

        return CreatedAtAction(nameof(GetById), new { id }, message);
    }

    private bool IsStaff() => User.IsInRole("Artisan") || User.IsInRole("Admin");

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
