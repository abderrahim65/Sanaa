using System.ComponentModel.DataAnnotations;
using SANAA.Api.Contracts.Orders;
using SANAA.Api.Contracts.Products;
using SANAA.Api.Contracts.Quotes;

namespace SANAA.Api.Contracts.Requests;

/// <summary>Details submitted by a client to request a made-to-order product.</summary>
public sealed record CreateRequestDto
{
    [Required, RegularExpression("^(Table|Shelf|Stool)$")]
    public required string Category { get; init; }

    [Range(1, 1000)]
    public int WidthCm { get; init; }

    [Range(1, 1000)]
    public int DepthCm { get; init; }

    [Range(1, 1000)]
    public int HeightCm { get; init; }

    [Required, StringLength(100)]
    public required string Material { get; init; }

    [Required, StringLength(100)]
    public required string Finish { get; init; }

    [Range(1, 100)]
    public int Quantity { get; init; } = 1;

    [Required, StringLength(2000, MinimumLength = 10)]
    public required string Description { get; init; }

    public Guid? ProductId { get; init; }

    public DateTimeOffset? DesiredDate { get; init; }
}

/// <summary>Text sent by a client or workshop member within a request.</summary>
public sealed record CreateRequestMessageDto
{
    [Required, StringLength(4000, MinimumLength = 1)]
    public required string Body { get; init; }
}

/// <summary>Summary of a custom furniture request.</summary>
public sealed record RequestSummaryDto(
    Guid Id,
    string Reference,
    string Category,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? ProductName,
    string ClientName,
    int QuoteCount,
    string? OrderStatus);

/// <summary>A page of custom-request summaries.</summary>
public sealed record RequestPageDto(
    IReadOnlyList<RequestSummaryDto> Items,
    int Total,
    int Page,
    int PageSize);

/// <summary>A message shown in a request conversation.</summary>
public sealed record RequestMessageDto(
    Guid Id,
    string Body,
    string AuthorName,
    string AuthorRole,
    DateTimeOffset CreatedAt);

/// <summary>Client identity displayed to authorized request participants.</summary>
public sealed record RequestClientDto(
    Guid Id,
    string DisplayName,
    string Email);

/// <summary>Complete request details and its message history.</summary>
public sealed record RequestDetailDto(
    Guid Id,
    string Reference,
    string Category,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? ProductName,
    string ClientName,
    int QuoteCount,
    string? OrderStatus,
    int WidthCm,
    int DepthCm,
    int HeightCm,
    string Material,
    string Finish,
    int Quantity,
    string Description,
    DateTimeOffset? DesiredDate,
    ProductSummaryDto? Product,
    RequestClientDto Client,
    IReadOnlyList<RequestMessageDto> Messages,
    IReadOnlyList<QuoteDto> Quotes,
    OrderDto? Order);
