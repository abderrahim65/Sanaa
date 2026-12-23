using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAA.Api.Application.Services;
using SANAA.Api.Contracts.Admin;
using SANAA.Api.Filters;

namespace SANAA.Api.Controllers;

[ApiController]
[Route("api/search-feedback")]
[Authorize(Roles = "Client")]
public sealed class SearchFeedbackController(ISearchFeedbackService feedbackService) : ControllerBase
{
    [HttpPost]
    [ValidateAntiForgeryHeader]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(
        CreateSearchFeedbackDto request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var clientId))
        {
            return Unauthorized();
        }

        var result = await feedbackService.CreateAsync(clientId, request, cancellationToken);
        return result.Outcome switch
        {
            SubmitSearchFeedbackOutcome.Created => NoContent(),
            SubmitSearchFeedbackOutcome.NotFound => NotFound(),
            SubmitSearchFeedbackOutcome.InvalidProduct => BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "The selected product is not available for feedback."
            }),
            SubmitSearchFeedbackOutcome.Duplicate => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Feedback has already been submitted for this search."
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(result.Outcome))
        };
    }
}
