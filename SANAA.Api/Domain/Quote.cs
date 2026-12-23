namespace SANAA.Api.Domain;

public enum QuoteStatus
{
    Sent,
    Accepted,
    Expired,
    Superseded,
    Rejected
}

public sealed class Quote
{
    public Guid Id { get; set; }

    public required string Number { get; set; }

    public Guid RequestId { get; set; }

    public CustomRequest Request { get; set; } = null!;

    public int Version { get; set; }

    public QuoteStatus Status { get; set; } = QuoteStatus.Sent;

    public decimal TotalAmount { get; set; }

    public required string Currency { get; set; }

    public int LeadTimeDays { get; set; }

    public DateOnly ValidUntil { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset SentAt { get; set; }

    public DateTimeOffset? AcceptedAt { get; set; }

    public Guid CreatedByUserId { get; set; }

    public AppUser CreatedByUser { get; set; } = null!;

    public ICollection<QuoteLine> Lines { get; set; } = new List<QuoteLine>();

    public Order? Order { get; set; }
}

public sealed class QuoteLine
{
    public Guid Id { get; set; }

    public Guid QuoteId { get; set; }

    public Quote Quote { get; set; } = null!;

    public int Position { get; set; }

    public required string Designation { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}
