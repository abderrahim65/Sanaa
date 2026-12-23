using SANAA.Api.Contracts.Orders;
using SANAA.Api.Contracts.Quotes;

namespace SANAA.Api.Application.Services;

public interface IQuoteService
{
    Task<CreateQuoteResult> CreateAsync(
        Guid requestId,
        Guid authorId,
        CreateQuoteDto quote,
        CancellationToken cancellationToken);

    Task<AcceptQuoteResult> AcceptAsync(
        Guid quoteId,
        Guid clientId,
        CancellationToken cancellationToken);
}

public enum CreateQuoteStatus
{
    Created,
    RequestNotFound,
    RequestClosed,
    InvalidTerms
}

public sealed record CreateQuoteResult(CreateQuoteStatus Status, QuoteDto? Quote);

public enum AcceptQuoteStatus
{
    Accepted,
    NotFound,
    NotAcceptable
}

public sealed record AcceptQuoteResult(AcceptQuoteStatus Status, AcceptQuoteResponse? Response);
