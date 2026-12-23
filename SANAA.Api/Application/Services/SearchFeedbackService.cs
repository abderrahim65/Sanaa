using Microsoft.EntityFrameworkCore;
using SANAA.Api.Contracts.Admin;
using SANAA.Api.Domain;
using SANAA.Api.Infrastructure;

namespace SANAA.Api.Application.Services;

public sealed class SearchFeedbackService(SanaaDbContext dbContext) : ISearchFeedbackService
{
    public async Task<SubmitSearchFeedbackResult> CreateAsync(
        Guid clientId,
        CreateSearchFeedbackDto request,
        CancellationToken cancellationToken)
    {
        var search = await dbContext.SearchQueryLogs
            .SingleOrDefaultAsync(candidate => candidate.Id == request.SearchId, cancellationToken);
        if (search is null)
        {
            return new SubmitSearchFeedbackResult(SubmitSearchFeedbackOutcome.NotFound);
        }

        if (search.ClientId is not null && search.ClientId != clientId)
        {
            return new SubmitSearchFeedbackResult(SubmitSearchFeedbackOutcome.NotFound);
        }

        if (request.ProductId is not null
            && !await dbContext.Products.AnyAsync(product =>
                product.Id == request.ProductId
                && product.IsPublished
                && !product.IsArchived,
                cancellationToken))
        {
            return new SubmitSearchFeedbackResult(SubmitSearchFeedbackOutcome.InvalidProduct);
        }

        if (await dbContext.SearchFeedback.AnyAsync(
                feedback => feedback.SearchQueryLogId == request.SearchId
                    && feedback.ClientId == clientId,
                cancellationToken))
        {
            return new SubmitSearchFeedbackResult(SubmitSearchFeedbackOutcome.Duplicate);
        }

        dbContext.SearchFeedback.Add(new SearchFeedback
        {
            Id = Guid.NewGuid(),
            SearchQueryLogId = search.Id,
            SearchQueryLog = search,
            ProductId = request.ProductId,
            ClientId = clientId,
            IsUseful = request.IsUseful,
            ModelVersion = search.ModelVersion,
            IndexVersion = search.IndexVersion,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return new SubmitSearchFeedbackResult(SubmitSearchFeedbackOutcome.Created);
    }
}
