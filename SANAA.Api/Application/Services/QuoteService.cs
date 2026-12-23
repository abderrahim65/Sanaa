using Microsoft.EntityFrameworkCore;
using SANAA.Api.Application.Mapping;
using SANAA.Api.Contracts.Orders;
using SANAA.Api.Contracts.Quotes;
using SANAA.Api.Domain;
using SANAA.Api.Infrastructure;

namespace SANAA.Api.Application.Services;

public sealed class QuoteService(SanaaDbContext dbContext) : IQuoteService
{
    private const decimal MaximumAmount = 9_999_999_999.99m;

    public async Task<CreateQuoteResult> CreateAsync(
        Guid requestId,
        Guid authorId,
        CreateQuoteDto quote,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        if (quote.ValidUntil < today
            || quote.Lines.Count is < 1 or > 50
            || quote.Lines.Any(line =>
                line.Quantity is < 1 or > 100
                || line.UnitPrice <= 0
                || line.UnitPrice > MaximumAmount
                || decimal.Round(line.UnitPrice, 2) != line.UnitPrice))
        {
            return new CreateQuoteResult(CreateQuoteStatus.InvalidTerms, null);
        }

        var lineTotals = quote.Lines
            .Select(line => line.UnitPrice * line.Quantity)
            .ToArray();
        var total = lineTotals.Sum();
        if (lineTotals.Any(lineTotal => lineTotal > MaximumAmount) || total > MaximumAmount)
        {
            return new CreateQuoteResult(CreateQuoteStatus.InvalidTerms, null);
        }

        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        var request = await LockRequestAsync(requestId, cancellationToken);
        if (request is null)
        {
            return new CreateQuoteResult(CreateQuoteStatus.RequestNotFound, null);
        }

        if (request.Status is CustomRequestStatus.Accepted or CustomRequestStatus.Cancelled)
        {
            return new CreateQuoteResult(CreateQuoteStatus.RequestClosed, null);
        }

        var authorIsActive = await dbContext.Users
            .AnyAsync(user => user.Id == authorId && user.IsActive, cancellationToken);
        if (!authorIsActive)
        {
            return new CreateQuoteResult(CreateQuoteStatus.RequestNotFound, null);
        }

        var previousQuotes = await dbContext.Quotes
            .Where(candidate => candidate.RequestId == requestId)
            .ToArrayAsync(cancellationToken);
        foreach (var previousQuote in previousQuotes)
        {
            if (previousQuote.Status == QuoteStatus.Sent)
            {
                previousQuote.Status = QuoteStatus.Superseded;
            }
        }

        var version = previousQuotes.Length == 0 ? 1 : previousQuotes.Max(candidate => candidate.Version) + 1;
        var quoteNumber = dbContext.Database.IsNpgsql()
            ? await dbContext.Database
                .SqlQueryRaw<long>("SELECT nextval('\"QuoteReferenceSequence\"') AS \"Value\"")
                .SingleAsync(cancellationToken)
            : await dbContext.Quotes.LongCountAsync(cancellationToken) + 1;
        var entity = new Quote
        {
            Id = Guid.NewGuid(),
            Number = $"DEV-{now:yyyy}-{quoteNumber:0000}",
            RequestId = requestId,
            Request = request,
            Version = version,
            Status = QuoteStatus.Sent,
            TotalAmount = total,
            Currency = "MAD",
            LeadTimeDays = quote.LeadTimeDays,
            ValidUntil = quote.ValidUntil,
            CreatedAt = now,
            SentAt = now,
            CreatedByUserId = authorId,
            Lines = quote.Lines.Select((line, index) => new QuoteLine
            {
                Id = Guid.NewGuid(),
                Position = index + 1,
                Designation = line.Designation.Trim(),
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                LineTotal = lineTotals[index]
            }).ToArray()
        };

        request.Status = CustomRequestStatus.Quoted;
        request.UpdatedAt = now;
        dbContext.Quotes.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new CreateQuoteResult(CreateQuoteStatus.Created, QuoteMapping.ToDto(entity));
    }

    public async Task<AcceptQuoteResult> AcceptAsync(
        Guid quoteId,
        Guid clientId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        var requestId = await dbContext.Quotes
            .Where(candidate => candidate.Id == quoteId)
            .Select(candidate => (Guid?)candidate.RequestId)
            .SingleOrDefaultAsync(cancellationToken);
        if (requestId is null)
        {
            return new AcceptQuoteResult(AcceptQuoteStatus.NotFound, null);
        }

        var request = await LockRequestAsync(requestId.Value, cancellationToken);
        if (request is null || request.ClientId != clientId)
        {
            return new AcceptQuoteResult(AcceptQuoteStatus.NotFound, null);
        }

        var requestedQuote = await dbContext.Quotes
            .Include(candidate => candidate.Lines)
            .SingleOrDefaultAsync(candidate =>
                candidate.Id == quoteId && candidate.RequestId == request.Id,
                cancellationToken);
        if (requestedQuote is null)
        {
            return new AcceptQuoteResult(AcceptQuoteStatus.NotFound, null);
        }

        var existingOrder = await GetOrderForRequestAsync(request.Id, cancellationToken);
        if (existingOrder is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return new AcceptQuoteResult(
                AcceptQuoteStatus.Accepted,
                new AcceptQuoteResponse(
                    QuoteMapping.ToDto(existingOrder.Quote),
                    OrderMapping.ToDto(existingOrder)));
        }

        var latestVersion = await dbContext.Quotes
            .Where(candidate => candidate.RequestId == request.Id)
            .MaxAsync(candidate => candidate.Version, cancellationToken);
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime);
        if (requestedQuote.Status != QuoteStatus.Sent
            || requestedQuote.Version != latestVersion
            || requestedQuote.ValidUntil < today
            || request.Status != CustomRequestStatus.Quoted)
        {
            if (requestedQuote.Status == QuoteStatus.Sent && requestedQuote.ValidUntil < today)
            {
                requestedQuote.Status = QuoteStatus.Expired;
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }

            return new AcceptQuoteResult(AcceptQuoteStatus.NotAcceptable, null);
        }

        var client = await dbContext.Users
            .SingleOrDefaultAsync(user => user.Id == clientId && user.IsActive, cancellationToken);
        if (client is null)
        {
            return new AcceptQuoteResult(AcceptQuoteStatus.NotFound, null);
        }

        var now = DateTimeOffset.UtcNow;
        requestedQuote.Status = QuoteStatus.Accepted;
        requestedQuote.AcceptedAt = now;
        request.Status = CustomRequestStatus.Accepted;
        request.UpdatedAt = now;

        var orderSequence = dbContext.Database.IsNpgsql()
            ? await dbContext.Database
                .SqlQueryRaw<long>("SELECT nextval('\"OrderReferenceSequence\"') AS \"Value\"")
                .SingleAsync(cancellationToken)
            : await dbContext.Orders.LongCountAsync(cancellationToken) + 1;
        var order = new Order
        {
            Id = Guid.NewGuid(),
            Reference = $"CMD-{now:yyyy}-{orderSequence:0000}",
            RequestId = request.Id,
            Request = request,
            QuoteId = requestedQuote.Id,
            Quote = requestedQuote,
            Status = OrderStatus.Confirmed,
            TargetDate = today.AddDays(requestedQuote.LeadTimeDays),
            CreatedAt = now,
            History =
            [
                new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    FromStatus = null,
                    ToStatus = OrderStatus.Confirmed,
                    AuthorId = clientId,
                    Author = client,
                    ChangedAt = now
                }
            ]
        };

        request.Order = order;
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AcceptQuoteResult(
            AcceptQuoteStatus.Accepted,
            new AcceptQuoteResponse(
                QuoteMapping.ToDto(requestedQuote),
                OrderMapping.ToDto(order)));
    }

    private async Task<CustomRequest?> LockRequestAsync(
        Guid requestId,
        CancellationToken cancellationToken)
    {
        if (dbContext.Database.IsSqlite())
        {
            var affected = await dbContext.CustomRequests
                .Where(request => request.Id == requestId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(request => request.UpdatedAt, request => request.UpdatedAt),
                    cancellationToken);
            return affected == 0
                ? null
                : await dbContext.CustomRequests
                    .SingleOrDefaultAsync(request => request.Id == requestId, cancellationToken);
        }

        var lockedId = await dbContext.Database
            .SqlQuery<Guid>(
                $"SELECT \"Id\" AS \"Value\" FROM \"CustomRequests\" WHERE \"Id\" = {requestId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        return lockedId == Guid.Empty
            ? null
            : await dbContext.CustomRequests
                .SingleOrDefaultAsync(request => request.Id == lockedId, cancellationToken);
    }

    private async Task<Order?> GetOrderForRequestAsync(
        Guid requestId,
        CancellationToken cancellationToken) =>
        await dbContext.Orders
            .Include(order => order.Quote)
                .ThenInclude(quote => quote.Lines)
            .Include(order => order.History.OrderBy(history => history.ChangedAt))
                .ThenInclude(history => history.Author)
            .SingleOrDefaultAsync(order => order.RequestId == requestId, cancellationToken);
}
