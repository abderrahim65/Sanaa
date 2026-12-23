namespace SANAA.Api.Domain;

public enum OrderStatus
{
    Confirmed,
    InPreparation,
    InFabrication,
    Ready,
    Delivered,
    Cancelled
}

public sealed class Order
{
    public Guid Id { get; set; }

    public required string Reference { get; set; }

    public Guid RequestId { get; set; }

    public CustomRequest Request { get; set; } = null!;

    public Guid QuoteId { get; set; }

    public Quote Quote { get; set; } = null!;

    public OrderStatus Status { get; set; } = OrderStatus.Confirmed;

    public DateOnly? TargetDate { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<OrderStatusHistory> History { get; set; } = new List<OrderStatusHistory>();
}

public sealed class OrderStatusHistory
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public OrderStatus? FromStatus { get; set; }

    public OrderStatus ToStatus { get; set; }

    public Guid AuthorId { get; set; }

    public AppUser Author { get; set; } = null!;

    public DateTimeOffset ChangedAt { get; set; }

    public string? Note { get; set; }
}
