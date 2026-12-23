using Microsoft.EntityFrameworkCore;
using SANAA.Api.Application.Mapping;
using SANAA.Api.Contracts.Orders;
using SANAA.Api.Domain;
using SANAA.Api.Infrastructure;

namespace SANAA.Api.Application.Services;

public sealed class OrderService(SanaaDbContext dbContext) : IOrderService
{
    public async Task<OrderPageDto> GetPageAsync(
        Guid clientId,
        bool isStaff,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var orders = ApplyVisibility(dbContext.Orders.AsNoTracking(), clientId, isStaff);
        var total = await orders.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        if (offset > int.MaxValue)
        {
            return new OrderPageDto([], total, page, pageSize);
        }

        var rows = await IncludeOrderDetails(orders)
            .OrderByDescending(order => order.CreatedAt)
            .ThenBy(order => order.Id)
            .Skip((int)offset)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);
        return new OrderPageDto(
            rows.Select(OrderMapping.ToDto).ToArray(),
            total,
            page,
            pageSize);
    }

    public async Task<OrderDto?> GetByIdAsync(
        Guid orderId,
        Guid clientId,
        bool isStaff,
        CancellationToken cancellationToken)
    {
        var order = await IncludeOrderDetails(
                ApplyVisibility(dbContext.Orders.AsNoTracking(), clientId, isStaff))
            .SingleOrDefaultAsync(candidate => candidate.Id == orderId, cancellationToken);
        return order is null ? null : OrderMapping.ToDto(order);
    }

    public async Task<UpdateOrderStatusResult> UpdateStatusAsync(
        Guid orderId,
        Guid authorId,
        OrderStatus requestedStatus,
        string? note,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken);
        Guid lockedId;
        if (dbContext.Database.IsSqlite())
        {
            var affected = await dbContext.Orders
                .Where(order => order.Id == orderId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(order => order.Status, order => order.Status),
                    cancellationToken);
            if (affected == 0)
            {
                return new UpdateOrderStatusResult(UpdateOrderStatusOutcome.NotFound, null);
            }

            lockedId = orderId;
        }
        else
        {
            lockedId = await dbContext.Database
                .SqlQuery<Guid>(
                    $"SELECT \"Id\" AS \"Value\" FROM \"Orders\" WHERE \"Id\" = {orderId} FOR UPDATE")
                .SingleOrDefaultAsync(cancellationToken);
            if (lockedId == Guid.Empty)
            {
                return new UpdateOrderStatusResult(UpdateOrderStatusOutcome.NotFound, null);
            }
        }

        var order = await IncludeOrderDetails(dbContext.Orders)
            .SingleOrDefaultAsync(candidate => candidate.Id == lockedId, cancellationToken);
        var author = await dbContext.Users
            .SingleOrDefaultAsync(user => user.Id == authorId && user.IsActive, cancellationToken);
        if (order is null || author is null)
        {
            return new UpdateOrderStatusResult(UpdateOrderStatusOutcome.NotFound, null);
        }

        if (!OrderMapping.AllowedNextStatuses(order.Status).Contains(
                requestedStatus.ToString(),
                StringComparer.Ordinal))
        {
            return new UpdateOrderStatusResult(
                UpdateOrderStatusOutcome.InvalidTransition,
                null);
        }

        var now = DateTimeOffset.UtcNow;
        var previousStatus = order.Status;
        order.Status = requestedStatus;
        dbContext.OrderStatusHistory.Add(new OrderStatusHistory
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Order = order,
            FromStatus = previousStatus,
            ToStatus = requestedStatus,
            AuthorId = authorId,
            Author = author,
            ChangedAt = now,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new UpdateOrderStatusResult(
            UpdateOrderStatusOutcome.Updated,
            OrderMapping.ToDto(order));
    }

    private static IQueryable<Order> ApplyVisibility(
        IQueryable<Order> orders,
        Guid clientId,
        bool isStaff) =>
        isStaff ? orders : orders.Where(order => order.Request.ClientId == clientId);

    private static IQueryable<Order> IncludeOrderDetails(IQueryable<Order> orders) =>
        orders
            .Include(order => order.Request)
            .Include(order => order.Quote)
                .ThenInclude(quote => quote.Lines)
            .Include(order => order.History.OrderBy(history => history.ChangedAt))
                .ThenInclude(history => history.Author);
}
