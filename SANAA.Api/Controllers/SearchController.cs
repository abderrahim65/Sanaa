using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SANAA.Api.Application.Services;
using SANAA.Api.Contracts.Products;

namespace SANAA.Api.Controllers;

[ApiController]
[Route("api/search")]
public sealed class SearchController(SearchService searchService) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("search")]
    [ProducesResponseType<SearchResponseDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SearchResponseDto>> Search(
        [FromBody] SearchRequestDto request,
        CancellationToken cancellationToken)
    {
        Guid? clientId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;
        var response = await searchService.SearchAsync(request, clientId, cancellationToken);
        return Ok(response);
    }
}
