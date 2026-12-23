namespace SANAA.Api.Domain;

public enum CustomRequestStatus
{
    Submitted,
    Quoted,
    Accepted,
    Cancelled
}

public sealed class CustomRequest
{
    public Guid Id { get; set; }

    public required string Reference { get; set; }

    public Guid ClientId { get; set; }

    public AppUser Client { get; set; } = null!;

    public Guid? ProductId { get; set; }

    public Product? Product { get; set; }

    public required string Category { get; set; }

    public int WidthCm { get; set; }

    public int DepthCm { get; set; }

    public int HeightCm { get; set; }

    public required string Material { get; set; }

    public required string Finish { get; set; }

    public int Quantity { get; set; }

    public required string Description { get; set; }

    public DateTimeOffset? DesiredDate { get; set; }

    public CustomRequestStatus Status { get; set; } = CustomRequestStatus.Submitted;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<RequestMessage> Messages { get; set; } = new List<RequestMessage>();

    public ICollection<Quote> Quotes { get; set; } = new List<Quote>();

    public Order? Order { get; set; }
}
