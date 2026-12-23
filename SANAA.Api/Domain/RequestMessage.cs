using System.ComponentModel.DataAnnotations;

namespace SANAA.Api.Domain;

public sealed class RequestMessage
{
    public Guid Id { get; set; }

    public Guid RequestId { get; set; }

    public CustomRequest Request { get; set; } = null!;

    public Guid AuthorId { get; set; }

    public AppUser Author { get; set; } = null!;

    [MaxLength(20)]
    public required string AuthorRole { get; set; }

    [MaxLength(4000)]
    public required string Body { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
