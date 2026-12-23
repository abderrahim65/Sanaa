using System.ComponentModel.DataAnnotations;

namespace SANAA.Api.Contracts.Auth;

/// <summary>Credentials and profile details for public client registration.</summary>
public sealed record RegisterRequest
{
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [Required, StringLength(100, MinimumLength = 8)]
    public required string Password { get; init; }

    [Required, StringLength(120, MinimumLength = 1)]
    public required string DisplayName { get; init; }
}

/// <summary>Credentials for creating an authenticated session.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [Required, StringLength(100)]
    public required string Password { get; init; }

    public bool RememberMe { get; init; }
}

/// <summary>Authenticated account details returned by the API.</summary>
public sealed record AuthUserResponse(
    Guid Id,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles);
