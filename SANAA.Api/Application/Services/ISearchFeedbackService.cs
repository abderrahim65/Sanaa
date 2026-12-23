using SANAA.Api.Contracts.Admin;

namespace SANAA.Api.Application.Services;

public interface ISearchFeedbackService
{
    Task<SubmitSearchFeedbackResult> CreateAsync(
        Guid clientId,
        CreateSearchFeedbackDto request,
        CancellationToken cancellationToken);
}

public enum SubmitSearchFeedbackOutcome
{
    Created,
    NotFound,
    Forbidden,
    InvalidProduct,
    Duplicate
}

public sealed record SubmitSearchFeedbackResult(SubmitSearchFeedbackOutcome Outcome);
