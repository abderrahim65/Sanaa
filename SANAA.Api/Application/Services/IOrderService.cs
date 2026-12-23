using SANAA.Api.Contracts.Orders;
using SANAA.Api.Domain;

namespace SANAA.Api.Application.Services;

public interface IOrderService
{
    Task<OrderPageDto> GetPageAsync(
        Guid clientId,
        bool isStaff,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<OrderDto?> GetByIdAsync(
        Guid orderId,
        Guid clientId,
        bool isStaff,
        CancellationToken cancellationToken);

    Task<UpdateOrderStatusResult> UpdateStatusAsync(
        Guid orderId,
        Guid authorId,
        OrderStatus requestedStatus,
        string? note,
        CancellationToken cancellationToken);
}

public enum UpdateOrderStatusOutcome
{
    Updated,
    NotFound,
    InvalidTransition
}

public sealed record UpdateOrderStatusResult(
    UpdateOrderStatusOutcome Outcome,
    OrderDto? Order);
