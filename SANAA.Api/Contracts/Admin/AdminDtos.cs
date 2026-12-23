using System.ComponentModel.DataAnnotations;

namespace SANAA.Api.Contracts.Admin;

/// <summary>Local and AI-service health and recent-search metrics.</summary>
public sealed record AdminAiStatusDto(
    bool Available,
    string Mode,
    string ModelVersion,
    string IndexVersion,
    string CatalogueFingerprint,
    int Documents,
    DateTimeOffset? PublishedAt,
    int RecentSearches,
    double FailureRate,
    long P50Ms,
    long P95Ms,
    double FeedbackUsefulRate,
    string? PreviousVersion,
    bool CanRollback,
    IReadOnlyList<long> RecentLatenciesMs);

/// <summary>Result of requesting an atomic AI index rollback.</summary>
public sealed record AdminAiRollbackDto(
    string Status,
    string ActiveVersion,
    string Mode,
    string ModelVersion);

/// <summary>An account visible to an administrator.</summary>
public sealed record AdminUserDto(
    Guid Id,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    bool IsActive,
    DateTimeOffset CreatedAt);

/// <summary>Request to enable or disable a user account.</summary>
public sealed record UpdateUserStatusDto
{
    public bool IsActive { get; init; }
}

/// <summary>A search query selected for useful/not-useful feedback.</summary>
public sealed record CreateSearchFeedbackDto
{
    [Required]
    public Guid SearchId { get; init; }

    public Guid? ProductId { get; init; }

    public bool IsUseful { get; init; }
}
