namespace SANAA.Api.Domain;

public sealed class SearchQueryLog
{
    public Guid Id { get; set; }

    public required string TextHash { get; set; }

    public int ResultCount { get; set; }

    public long DurationMs { get; set; }

    public required string ModelVersion { get; set; }

    public required string IndexVersion { get; set; }

    public required string Mode { get; set; }

    public bool Succeeded { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid? ClientId { get; set; }
}

public sealed class SearchFeedback
{
    public Guid Id { get; set; }

    public Guid SearchQueryLogId { get; set; }

    public SearchQueryLog SearchQueryLog { get; set; } = null!;

    public Guid? ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid ClientId { get; set; }

    public bool IsUseful { get; set; }

    public required string ModelVersion { get; set; }

    public required string IndexVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
