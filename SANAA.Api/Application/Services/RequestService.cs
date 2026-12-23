using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SANAA.Api.Application.Mapping;
using SANAA.Api.Contracts.Products;
using SANAA.Api.Contracts.Requests;
using SANAA.Api.Domain;
using SANAA.Api.Infrastructure;

namespace SANAA.Api.Application.Services;

public sealed class RequestService(
    SanaaDbContext dbContext,
    UserManager<AppUser> userManager) : IRequestService
{
    public async Task<RequestPageDto> GetPageAsync(
        Guid clientId,
        bool isStaff,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var requests = ApplyVisibility(
            dbContext.CustomRequests.AsNoTracking(),
            clientId,
            isStaff);
        if (!string.IsNullOrWhiteSpace(status))
        {
            requests = requests.Where(request => request.Status.ToString() == status);
        }

        var total = await requests.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        if (offset > int.MaxValue)
        {
            return new RequestPageDto([], total, page, pageSize);
        }

        var rows = await requests
            .Include(request => request.Client)
            .Include(request => request.Product)
            .Include(request => request.Quotes)
            .Include(request => request.Order)
            .OrderByDescending(request => request.CreatedAt)
            .ThenBy(request => request.Id)
            .Skip((int)offset)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);

        return new RequestPageDto(
            rows.Select(ToSummary).ToArray(),
            total,
            page,
            pageSize);
    }

    public async Task<RequestDetailDto?> GetByIdAsync(
        Guid id,
        Guid clientId,
        bool isStaff,
        CancellationToken cancellationToken)
    {
        var request = await ApplyVisibility(
                dbContext.CustomRequests.AsNoTracking(),
                clientId,
                isStaff)
            .Include(candidate => candidate.Client)
            .Include(candidate => candidate.Product)
            .Include(candidate => candidate.Quotes.OrderBy(quote => quote.Version))
                .ThenInclude(quote => quote.Lines.OrderBy(line => line.Position))
            .Include(candidate => candidate.Order)
                .ThenInclude(order => order!.Quote)
                    .ThenInclude(quote => quote.Lines.OrderBy(line => line.Position))
            .Include(candidate => candidate.Order)
                .ThenInclude(order => order!.History.OrderBy(history => history.ChangedAt))
                    .ThenInclude(history => history.Author)
            .Include(candidate => candidate.Messages.OrderBy(message => message.CreatedAt))
                .ThenInclude(message => message.Author)
            .FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        return request is null ? null : ToDetail(request);
    }

    public async Task<RequestSummaryDto?> CreateAsync(
        Guid clientId,
        CreateRequestDto request,
        CancellationToken cancellationToken)
    {
        var client = await dbContext.Users
            .SingleOrDefaultAsync(user => user.Id == clientId && user.IsActive, cancellationToken);
        if (client is null)
        {
            return null;
        }

        Product? product = null;
        if (request.ProductId is not null)
        {
            product = await dbContext.Products
                .SingleOrDefaultAsync(candidate =>
                    candidate.Id == request.ProductId.Value
                    && candidate.IsPublished
                    && !candidate.IsArchived,
                    cancellationToken);
            if (product is null)
            {
                return null;
            }
        }

        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var id = Guid.NewGuid();
        var referenceNumber = dbContext.Database.IsNpgsql()
            ? await dbContext.Database
                .SqlQueryRaw<long>("SELECT nextval('\"RequestReferenceSequence\"') AS \"Value\"")
                .SingleAsync(cancellationToken)
            : await dbContext.CustomRequests.LongCountAsync(cancellationToken) + 1;
        var entity = new CustomRequest
        {
            Id = id,
            Reference = $"DEM-{now:yyyy}-{referenceNumber:0000}",
            ClientId = clientId,
            Client = client,
            ProductId = product?.Id,
            Product = product,
            Category = request.Category,
            WidthCm = request.WidthCm,
            DepthCm = request.DepthCm,
            HeightCm = request.HeightCm,
            Material = request.Material.Trim(),
            Finish = request.Finish.Trim(),
            Quantity = request.Quantity,
            Description = request.Description.Trim(),
            DesiredDate = request.DesiredDate,
            Status = CustomRequestStatus.Submitted,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.CustomRequests.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(entity);
    }

    public async Task<RequestMessageDto?> AddMessageAsync(
        Guid requestId,
        Guid authorId,
        bool isStaff,
        string body,
        CancellationToken cancellationToken)
    {
        var request = await ApplyVisibility(
                dbContext.CustomRequests,
                authorId,
                isStaff)
            .Include(candidate => candidate.Client)
            .Include(candidate => candidate.Product)
            .SingleOrDefaultAsync(candidate => candidate.Id == requestId, cancellationToken);
        var author = await dbContext.Users
            .SingleOrDefaultAsync(user => user.Id == authorId && user.IsActive, cancellationToken);
        if (request is null || author is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(author);
        var authorRole = new[] { "Admin", "Artisan", "Client" }
            .FirstOrDefault(role => roles.Contains(role, StringComparer.Ordinal))
            ?? throw new InvalidOperationException("Request-message author has no recognized role.");
        var now = DateTimeOffset.UtcNow;
        var message = new RequestMessage
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            Request = request,
            AuthorId = authorId,
            Author = author,
            AuthorRole = authorRole,
            Body = body.Trim(),
            CreatedAt = now
        };

        request.UpdatedAt = now;
        dbContext.RequestMessages.Add(message);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToMessageDto(message);
    }

    private static IQueryable<CustomRequest> ApplyVisibility(
        IQueryable<CustomRequest> requests,
        Guid clientId,
        bool isStaff) =>
        isStaff ? requests : requests.Where(request => request.ClientId == clientId);

    private static RequestSummaryDto ToSummary(CustomRequest request) =>
        new(
            request.Id,
            request.Reference,
            request.Category,
            request.Status.ToString(),
            request.CreatedAt,
            request.UpdatedAt,
            request.Product?.Name,
            request.Client.DisplayName,
            request.Quotes.Count,
            request.Order?.Status.ToString());

    private static RequestDetailDto ToDetail(CustomRequest request)
    {
        var summary = ToSummary(request);
        return new RequestDetailDto(
            summary.Id,
            summary.Reference,
            summary.Category,
            summary.Status,
            summary.CreatedAt,
            summary.UpdatedAt,
            summary.ProductName,
            summary.ClientName,
            summary.QuoteCount,
            summary.OrderStatus,
            request.WidthCm,
            request.DepthCm,
            request.HeightCm,
            request.Material,
            request.Finish,
            request.Quantity,
            request.Description,
            request.DesiredDate,
            request.Product is null ? null : ToProductSummary(request.Product),
            new RequestClientDto(
                request.Client.Id,
                request.Client.DisplayName,
                request.Client.Email ?? string.Empty),
            request.Messages.Select(ToMessageDto).ToArray(),
            request.Quotes.Select(QuoteMapping.ToDto).ToArray(),
            request.Order is null ? null : OrderMapping.ToDto(request.Order));
    }

    private static RequestMessageDto ToMessageDto(RequestMessage message) =>
        new(
            message.Id,
            message.Body,
            message.Author.DisplayName,
            message.AuthorRole,
            message.CreatedAt);

    private static ProductSummaryDto ToProductSummary(Product product) =>
        new(
            product.Id,
            product.Name,
            product.Slug,
            product.Category,
            product.ShortDescription,
            product.WidthCm,
            product.DepthCm,
            product.HeightCm,
            product.Material,
            product.Finish,
            product.PosterUrl,
            !string.IsNullOrWhiteSpace(product.ModelUrl),
            product.IsPublished);
}
