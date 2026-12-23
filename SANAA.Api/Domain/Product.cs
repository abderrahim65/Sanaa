using System.ComponentModel.DataAnnotations;

namespace SANAA.Api.Domain;

public sealed class Product
{
    public Guid Id { get; set; }

    [MaxLength(200)]
    public required string Name { get; set; }

    [MaxLength(220)]
    public required string Slug { get; set; }

    [MaxLength(40)]
    public required string Category { get; set; }

    public required string Description { get; set; }

    [MaxLength(500)]
    public required string ShortDescription { get; set; }

    public int WidthCm { get; set; }

    public int DepthCm { get; set; }

    public int HeightCm { get; set; }

    [MaxLength(100)]
    public required string Material { get; set; }

    [MaxLength(100)]
    public required string Finish { get; set; }

    public bool IsPublished { get; set; }

    public bool IsArchived { get; set; }

    [MaxLength(500)]
    public string? ModelUrl { get; set; }

    [MaxLength(500)]
    public string? PosterUrl { get; set; }

    public required string SearchText { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
