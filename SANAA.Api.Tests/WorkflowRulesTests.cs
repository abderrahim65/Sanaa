using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SANAA.Api.Application.Services;
using SANAA.Api.Contracts.Quotes;
using SANAA.Api.Domain;
using SANAA.Api.Infrastructure;

namespace SANAA.Api.Tests;

public sealed class WorkflowRulesTests
{
    [Fact]
    public async Task R01_ClientCannotReadAnotherClientsRequestOrOrder()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var dbContext = await CreateDbContextAsync(connection);

        var (clientA, clientB, artisan) = SeedUsers(dbContext);
        var request = SeedRequest(dbContext, clientA.Id);
        await dbContext.SaveChangesAsync();

        var requestService = new RequestService(dbContext, userManager: null!);
        var quoteService = new QuoteService(dbContext);
        var orderService = new OrderService(dbContext);

        // R01: Client B cannot read Client A's request
        Assert.Null(await requestService.GetByIdAsync(request.Id, clientB.Id, isStaff: false, CancellationToken.None));
        Assert.NotNull(await requestService.GetByIdAsync(request.Id, clientA.Id, isStaff: false, CancellationToken.None));
        Assert.NotNull(await requestService.GetByIdAsync(request.Id, artisan.Id, isStaff: true, CancellationToken.None));

        // Create and accept quote as Client A
        var quoteResult = await quoteService.CreateAsync(
            request.Id,
            artisan.Id,
            ValidQuoteDto(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))),
            CancellationToken.None);
        var acceptResult = await quoteService.AcceptAsync(quoteResult.Quote!.Id, clientA.Id, CancellationToken.None);
        var orderId = acceptResult.Response!.Order.Id;

        // R01: Client B cannot read Client A's order
        Assert.Null(await orderService.GetByIdAsync(orderId, clientB.Id, isStaff: false, CancellationToken.None));
        Assert.NotNull(await orderService.GetByIdAsync(orderId, clientA.Id, isStaff: false, CancellationToken.None));
        Assert.NotNull(await orderService.GetByIdAsync(orderId, artisan.Id, isStaff: true, CancellationToken.None));
    }

    [Fact]
    public async Task R04_ExpiredQuoteCannotBeAcceptedAndIsMarkedExpired()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var dbContext = await CreateDbContextAsync(connection);

        var (client, _, artisan) = SeedUsers(dbContext);
        var request = SeedRequest(dbContext, client.Id);
        var expiredQuote = new Quote
        {
            Id = Guid.NewGuid(),
            Number = "DEV-2026-0001",
            RequestId = request.Id,
            Request = request,
            Version = 1,
            Status = QuoteStatus.Sent,
            TotalAmount = 950.00m,
            Currency = "MAD",
            LeadTimeDays = 10,
            ValidUntil = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-15),
            SentAt = DateTimeOffset.UtcNow.AddDays(-15),
            CreatedByUserId = artisan.Id,
            Lines =
            [
                new QuoteLine
                {
                    Id = Guid.NewGuid(),
                    Position = 1,
                    Designation = "Table chêne",
                    Quantity = 1,
                    UnitPrice = 950.00m,
                    LineTotal = 950.00m
                }
            ]
        };
        request.Status = CustomRequestStatus.Quoted;
        dbContext.Quotes.Add(expiredQuote);
        await dbContext.SaveChangesAsync();

        var quoteService = new QuoteService(dbContext);
        var result = await quoteService.AcceptAsync(expiredQuote.Id, client.Id, CancellationToken.None);

        Assert.Equal(AcceptQuoteStatus.NotAcceptable, result.Status);
        var persisted = await dbContext.Quotes.SingleAsync(q => q.Id == expiredQuote.Id);
        Assert.Equal(QuoteStatus.Expired, persisted.Status);
        Assert.Empty(await dbContext.Orders.ToListAsync());
    }

    [Fact]
    public async Task R05_RepeatedAcceptanceIsIdempotentAndCreatesOnlyOneOrder()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var dbContext = await CreateDbContextAsync(connection);

        var (client, _, artisan) = SeedUsers(dbContext);
        var request = SeedRequest(dbContext, client.Id);
        await dbContext.SaveChangesAsync();

        var quoteService = new QuoteService(dbContext);
        var created = await quoteService.CreateAsync(
            request.Id,
            artisan.Id,
            ValidQuoteDto(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14))),
            CancellationToken.None);

        var first = await quoteService.AcceptAsync(created.Quote!.Id, client.Id, CancellationToken.None);
        var second = await quoteService.AcceptAsync(created.Quote!.Id, client.Id, CancellationToken.None);

        Assert.Equal(AcceptQuoteStatus.Accepted, first.Status);
        Assert.Equal(AcceptQuoteStatus.Accepted, second.Status);
        Assert.Equal(first.Response!.Order.Id, second.Response!.Order.Id);
        Assert.Single(await dbContext.Orders.ToListAsync());
    }

    [Fact]
    public async Task R06_NewQuoteVersionSupersedesPreviousVersion()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var dbContext = await CreateDbContextAsync(connection);

        var (client, _, artisan) = SeedUsers(dbContext);
        var request = SeedRequest(dbContext, client.Id);
        await dbContext.SaveChangesAsync();

        var quoteService = new QuoteService(dbContext);
        var v1 = await quoteService.CreateAsync(
            request.Id,
            artisan.Id,
            ValidQuoteDto(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14)), unitPrice: 1000m),
            CancellationToken.None);
        var v2 = await quoteService.CreateAsync(
            request.Id,
            artisan.Id,
            ValidQuoteDto(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(21)), unitPrice: 1250m),
            CancellationToken.None);

        Assert.Equal(1, v1.Quote!.Version);
        Assert.Equal(2, v2.Quote!.Version);

        var persistedV1 = await dbContext.Quotes.SingleAsync(q => q.Id == v1.Quote.Id);
        Assert.Equal(QuoteStatus.Superseded, persistedV1.Status);

        var acceptOld = await quoteService.AcceptAsync(v1.Quote.Id, client.Id, CancellationToken.None);
        Assert.Equal(AcceptQuoteStatus.NotAcceptable, acceptOld.Status);

        var acceptNew = await quoteService.AcceptAsync(v2.Quote.Id, client.Id, CancellationToken.None);
        Assert.Equal(AcceptQuoteStatus.Accepted, acceptNew.Status);
        Assert.Equal(1250m, acceptNew.Response!.Quote.TotalAmount);
    }

    [Fact]
    public async Task R07_InvalidOrderStatusTransitionIsRejected()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var dbContext = await CreateDbContextAsync(connection);

        var (client, _, artisan) = SeedUsers(dbContext);
        var request = SeedRequest(dbContext, client.Id);
        await dbContext.SaveChangesAsync();

        var quoteService = new QuoteService(dbContext);
        var orderService = new OrderService(dbContext);
        var quote = await quoteService.CreateAsync(
            request.Id,
            artisan.Id,
            ValidQuoteDto(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))),
            CancellationToken.None);
        var accepted = await quoteService.AcceptAsync(quote.Quote!.Id, client.Id, CancellationToken.None);
        var orderId = accepted.Response!.Order.Id;

        // Invalid jump: Confirmed -> Delivered
        var invalidJump = await orderService.UpdateStatusAsync(
            orderId,
            artisan.Id,
            OrderStatus.Delivered,
            "Saut interdit",
            CancellationToken.None);
        Assert.Equal(UpdateOrderStatusOutcome.InvalidTransition, invalidJump.Outcome);

        var afterInvalid = await dbContext.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId);
        Assert.Equal(OrderStatus.Confirmed, afterInvalid.Status);

        // Valid chain: Confirmed -> InPreparation -> InFabrication -> Ready -> Delivered
        foreach (var next in new[]
                 {
                     OrderStatus.InPreparation,
                     OrderStatus.InFabrication,
                     OrderStatus.Ready,
                     OrderStatus.Delivered
                 })
        {
            var step = await orderService.UpdateStatusAsync(orderId, artisan.Id, next, null, CancellationToken.None);
            Assert.Equal(UpdateOrderStatusOutcome.Updated, step.Outcome);
        }

        // Terminal state: Delivered -> Cancelled must be rejected
        var fromDelivered = await orderService.UpdateStatusAsync(
            orderId,
            artisan.Id,
            OrderStatus.Cancelled,
            null,
            CancellationToken.None);
        Assert.Equal(UpdateOrderStatusOutcome.InvalidTransition, fromDelivered.Outcome);
    }

    private static async Task<SanaaDbContext> CreateDbContextAsync(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<SanaaDbContext>()
            .UseSqlite(connection)
            .Options;
        var dbContext = new SanaaDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        return dbContext;
    }

    private static (AppUser ClientA, AppUser ClientB, AppUser Artisan) SeedUsers(SanaaDbContext dbContext)
    {
        var now = DateTimeOffset.UtcNow;
        var clientA = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = "client-a@sanaa.local",
            Email = "client-a@sanaa.local",
            DisplayName = "Client A",
            IsActive = true,
            CreatedAt = now
        };
        var clientB = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = "client-b@sanaa.local",
            Email = "client-b@sanaa.local",
            DisplayName = "Client B",
            IsActive = true,
            CreatedAt = now
        };
        var artisan = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = "artisan@sanaa.local",
            Email = "artisan@sanaa.local",
            DisplayName = "Artisan SANAA",
            IsActive = true,
            CreatedAt = now
        };
        dbContext.Users.AddRange(clientA, clientB, artisan);
        return (clientA, clientB, artisan);
    }

    private static CustomRequest SeedRequest(SanaaDbContext dbContext, Guid clientId)
    {
        var now = DateTimeOffset.UtcNow;
        var request = new CustomRequest
        {
            Id = Guid.NewGuid(),
            Reference = $"DEM-{now:yyyy}-0001",
            ClientId = clientId,
            Category = "Table",
            WidthCm = 60,
            DepthCm = 40,
            HeightCm = 45,
            Material = "Chêne",
            Finish = "Huile naturelle",
            Quantity = 1,
            Description = "Petite table d'appoint avec étagère basse.",
            Status = CustomRequestStatus.Submitted,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.CustomRequests.Add(request);
        return request;
    }

    private static CreateQuoteDto ValidQuoteDto(DateOnly validUntil, decimal unitPrice = 950.00m) =>
        new()
        {
            ValidUntil = validUntil,
            LeadTimeDays = 14,
            Lines =
            [
                new CreateQuoteLineDto
                {
                    Designation = "Table d'appoint en chêne",
                    Quantity = 1,
                    UnitPrice = unitPrice
                }
            ]
        };
}
