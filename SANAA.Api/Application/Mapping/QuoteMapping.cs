using SANAA.Api.Contracts.Quotes;
using SANAA.Api.Domain;

namespace SANAA.Api.Application.Mapping;

internal static class QuoteMapping
{
    public static QuoteDto ToDto(Quote quote) =>
        new(
            quote.Id,
            quote.Number,
            quote.Version,
            quote.Status.ToString(),
            quote.TotalAmount,
            quote.Currency,
            quote.LeadTimeDays,
            quote.ValidUntil,
            quote.CreatedAt,
            quote.SentAt,
            quote.AcceptedAt,
            quote.Lines
                .OrderBy(line => line.Position)
                .Select(line => new QuoteLineDto(
                    line.Id,
                    line.Designation,
                    line.Quantity,
                    line.UnitPrice,
                    line.LineTotal))
                .ToArray());
}
