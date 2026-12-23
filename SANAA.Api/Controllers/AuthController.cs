using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using SANAA.Api.Contracts.Auth;
using SANAA.Api.Domain;

namespace SANAA.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    IAntiforgery antiforgery,
    IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet("csrf")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult GetCsrfToken()
    {
        RefreshAntiForgeryToken();
        Response.Headers.CacheControl = "no-store";
        return NoContent();
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType<AuthUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AuthUserResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!await IsAntiForgeryValidAsync())
        {
            return InvalidAntiForgeryToken();
        }

        var email = request.Email.Trim();
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            DisplayName = request.DisplayName.Trim(),
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return IdentityValidationProblem(createResult.Errors);
        }

        var roleResult = await userManager.AddToRoleAsync(user, "Client");
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return IdentityValidationProblem(roleResult.Errors);
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        RefreshAntiForgeryToken();
        return Ok(await ToResponseAsync(user));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [ProducesResponseType<AuthUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthUserResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!await IsAntiForgeryValidAsync())
        {
            return InvalidAntiForgeryToken();
        }

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var result = await signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            return Unauthorized();
        }

        await signInManager.SignInAsync(user, request.RememberMe);
        RefreshAntiForgeryToken();
        return Ok(await ToResponseAsync(user));
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!await IsAntiForgeryValidAsync())
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid anti-forgery token");
        }

        await signInManager.SignOutAsync();
        HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        RefreshAntiForgeryToken();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<AuthUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthUserResponse>> Me(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.GetUserAsync(User);
        if (user is null || !user.IsActive)
        {
            await signInManager.SignOutAsync();
            HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
            RefreshAntiForgeryToken();
            return Unauthorized();
        }

        return Ok(await ToResponseAsync(user));
    }

    private async Task<AuthUserResponse> ToResponseAsync(AppUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new AuthUserResponse(
            user.Id,
            user.Email ?? throw new InvalidOperationException("Authenticated account has no email."),
            user.DisplayName,
            roles.ToArray());
    }

    private ActionResult<AuthUserResponse> IdentityValidationProblem(
        IEnumerable<IdentityError> errors)
    {
        var modelErrors = errors
            .GroupBy(error => error.Code, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Description).ToArray(),
                StringComparer.Ordinal);
        return BadRequest(new ValidationProblemDetails(modelErrors));
    }

    private async Task<bool> IsAntiForgeryValidAsync()
    {
        try
        {
            await antiforgery.ValidateRequestAsync(HttpContext);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }

    private void RefreshAntiForgeryToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        Response.Cookies.Append(
            "XSRF-TOKEN",
            tokens.RequestToken ?? throw new InvalidOperationException("Could not create an anti-CSRF token."),
            new CookieOptions
            {
                HttpOnly = false,
                IsEssential = true,
                Path = "/",
                SameSite = SameSiteMode.Lax,
                Secure = !environment.IsDevelopment() || HttpContext.Request.IsHttps
            });
    }

    private ObjectResult InvalidAntiForgeryToken() =>
        Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Invalid anti-forgery token");
}
