using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAA.Api.Application.Services;
using SANAA.Api.Contracts.Quotes;
using SANAA.Api.Filters;

namespace SANAA.Api.Controllers;

[ApiController]
[Authorize(Roles = "Client,Artisan,Admin")]
public sealed class QuotesController(IQuoteService quoteService) : ControllerBase
{
    [HttpPost("/api/requests/{requestId:guid}/quotes")]
    [Authorize(Roles = "Artisan,Admin")]
    [ValidateAntiForgeryHeader]
    [ProducesResponseType<QuoteDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuoteDto>> Create(
        Guid requestId,
        CreateQuoteDto quote,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var authorId))
        {
            return Unauthorized();
        }

        var result = await quoteService.CreateAsync(
            requestId,
            authorId,
            quote,
            cancellationToken);
        return result.Status switch
        {
            CreateQuoteStatus.Created => CreatedAtAction(
                nameof(RequestsController.GetById),
                "Requests",
                new { id = requestId },
                result.Quote),
            CreateQuoteStatus.RequestNotFound => NotFound(),
            CreateQuoteStatus.RequestClosed => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "A quote cannot be created for a closed request."
            }),
            CreateQuoteStatus.InvalidTerms => BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "The quote terms or line amounts are invalid."
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(result.Status))
        };
    }

    [HttpPost("/api/quotes/{quoteId:guid}/accept")]
    [Authorize(Roles = "Client")]
    [ValidateAntiForgeryHeader]
    [ProducesResponseType<Contracts.Orders.AcceptQuoteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Contracts.Orders.AcceptQuoteResponse>> Accept(
        Guid quoteId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var clientId))
        {
            return Unauthorized();
        }

        var result = await quoteService.AcceptAsync(quoteId, clientId, cancellationToken);
        return result.Status switch
        {
            AcceptQuoteStatus.Accepted => Ok(result.Response),
            AcceptQuoteStatus.NotFound => NotFound(),
            AcceptQuoteStatus.NotAcceptable => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The quote is expired, superseded, or otherwise unavailable."
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(result.Status))
        };
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
