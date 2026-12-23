using System.ComponentModel.DataAnnotations;
using SANAA.Api.Contracts.Quotes;

namespace SANAA.Api.Contracts.Orders;

/// <summary>Requested order-status transition and optional workshop note.</summary>
public sealed record UpdateOrderStatusDto
{
    [Required, RegularExpression("^(Confirmed|InPreparation|InFabrication|Ready|Delivered|Cancelled)$")]
    public required string Status { get; init; }

    [StringLength(500)]
    public string? Note { get; init; }
}

/// <summary>A recorded change to an order's production status.</summary>
public sealed record OrderStatusHistoryDto(
    string? FromStatus,
    string ToStatus,
    string AuthorName,
    DateTimeOffset ChangedAt,
    string? Note);

/// <summary>An order and its current status, quote, and audit history.</summary>
public sealed record OrderDto(
    Guid Id,
    string Reference,
    string Status,
    DateOnly? TargetDate,
    DateTimeOffset CreatedAt,
    Guid RequestId,
    string QuoteNumber,
    decimal TotalAmount,
    IReadOnlyList<OrderStatusHistoryDto> History,
    IReadOnlyList<string> AllowedNextStatuses);

/// <summary>Quote and order returned after accepting a quote.</summary>
public sealed record AcceptQuoteResponse(
    QuoteDto Quote,
    OrderDto Order);

/// <summary>A page of orders visible to the authenticated user.</summary>
public sealed record OrderPageDto(
    IReadOnlyList<OrderDto> Items,
    int Total,
    int Page,
    int PageSize);
