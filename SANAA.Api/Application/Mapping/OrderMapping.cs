using SANAA.Api.Contracts.Orders;
using SANAA.Api.Domain;

namespace SANAA.Api.Application.Mapping;

internal static class OrderMapping
{
    public static OrderDto ToDto(Order order) =>
        new(
            order.Id,
            order.Reference,
            order.Status.ToString(),
            order.TargetDate,
            order.CreatedAt,
            order.RequestId,
            order.Quote.Number,
            order.Quote.TotalAmount,
            order.History
                .OrderBy(history => history.ChangedAt)
                .Select(history => new OrderStatusHistoryDto(
                    history.FromStatus?.ToString(),
                    history.ToStatus.ToString(),
                    history.Author.DisplayName,
                    history.ChangedAt,
                    history.Note))
                .ToArray(),
            AllowedNextStatuses(order.Status));

    public static IReadOnlyList<string> AllowedNextStatuses(OrderStatus status) =>
        status switch
        {
            OrderStatus.Confirmed => ["InPreparation", "Cancelled"],
            OrderStatus.InPreparation => ["InFabrication", "Cancelled"],
            OrderStatus.InFabrication => ["Ready", "Cancelled"],
            OrderStatus.Ready => ["Delivered", "Cancelled"],
            OrderStatus.Delivered or OrderStatus.Cancelled => [],
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
}
