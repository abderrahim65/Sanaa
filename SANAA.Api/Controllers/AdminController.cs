using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAA.Api.Application.Services;
using SANAA.Api.Contracts.Admin;
using SANAA.Api.Filters;

namespace SANAA.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Artisan,Admin")]
public sealed class AdminController(IAdminService adminService) : ControllerBase
{
    [HttpGet("ai-status")]
    [ProducesResponseType<AdminAiStatusDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminAiStatusDto>> GetAiStatus(
        CancellationToken cancellationToken)
    {
        var status = await adminService.GetAiStatusAsync(cancellationToken);
        return Ok(status);
    }

    [HttpPost("ai/rollback")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryHeader]
    [ProducesResponseType<AdminAiRollbackDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<AdminAiRollbackDto>> RollbackAi(
        CancellationToken cancellationToken)
    {
        var result = await adminService.RollbackAiIndexAsync(cancellationToken);
        return result.Outcome switch
        {
            RollbackAiIndexOutcome.RolledBack => Ok(result.Rollback!),
            RollbackAiIndexOutcome.Conflict => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = result.Error
            }),
            RollbackAiIndexOutcome.Unavailable => StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails
            {
                Status = StatusCodes.Status502BadGateway,
                Title = result.Error
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(result.Outcome))
        };
    }

    [HttpGet("users")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType<IReadOnlyList<AdminUserDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminUserDto>>> GetUsers(
        CancellationToken cancellationToken)
    {
        var users = await adminService.GetUsersAsync(cancellationToken);
        return Ok(users);
    }

    [HttpPatch("users/{id:guid}/status")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryHeader]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserStatus(
        Guid id,
        UpdateUserStatusDto request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
        {
            return Unauthorized();
        }

        var result = await adminService.UpdateUserStatusAsync(
            id,
            adminId,
            request.IsActive,
            cancellationToken);
        return result.Outcome switch
        {
            UpdateUserStatusOutcome.Updated => NoContent(),
            UpdateUserStatusOutcome.NotFound => NotFound(),
            UpdateUserStatusOutcome.CannotDisableSelf => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Administrators cannot deactivate their own account."
            }),
            UpdateUserStatusOutcome.LastActiveAdministrator => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "At least one active administrator must remain."
            }),
            UpdateUserStatusOutcome.IdentityFailure => BadRequest(new ValidationProblemDetails(
                result.Errors
                    .Select((error, index) => (error, index))
                    .ToDictionary(
                        item => $"identity_{item.index}",
                        item => new[] { item.error }))),
            _ => throw new ArgumentOutOfRangeException(nameof(result.Outcome))
        };
    }
}
