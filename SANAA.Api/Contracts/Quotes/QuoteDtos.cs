using System.ComponentModel.DataAnnotations;

namespace SANAA.Api.Contracts.Quotes;

/// <summary>One priced line submitted by an artisan or administrator.</summary>
public sealed record CreateQuoteLineDto
{
    [Required, StringLength(200)]
    public required string Designation { get; init; }

    [Range(1, 100)]
    public int Quantity { get; init; }

    [Range(typeof(decimal), "0.01", "9999999999.99")]
    public decimal UnitPrice { get; init; }
}

/// <summary>Terms and line items for a new version of a custom-work quote.</summary>
public sealed record CreateQuoteDto
{
    public DateOnly ValidUntil { get; init; }

    [Range(1, 365)]
    public int LeadTimeDays { get; init; }

    [Required, MinLength(1), MaxLength(50)]
    public required IReadOnlyList<CreateQuoteLineDto> Lines { get; init; }
}

/// <summary>A persisted, server-priced line on a quote.</summary>
public sealed record QuoteLineDto(
    Guid Id,
    string Designation,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

/// <summary>A versioned quote returned by the API.</summary>
public sealed record QuoteDto(
    Guid Id,
    string Number,
    int Version,
    string Status,
    decimal TotalAmount,
    string Currency,
    int LeadTimeDays,
    DateOnly ValidUntil,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SentAt,
    DateTimeOffset? AcceptedAt,
    IReadOnlyList<QuoteLineDto> Lines);
