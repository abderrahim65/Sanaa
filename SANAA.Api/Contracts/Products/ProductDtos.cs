using System.ComponentModel.DataAnnotations;

namespace SANAA.Api.Contracts.Products;

public sealed record CreateProductDto
{
    [Required, StringLength(120)]
    public required string Name { get; init; }

    [Required, StringLength(40)]
    public required string Category { get; init; }

    [Required, StringLength(240)]
    public required string ShortDescription { get; init; }

    [Required, StringLength(2000)]
    public required string Description { get; init; }

    [Range(1, 1000)]
    public int WidthCm { get; init; }

    [Range(1, 1000)]
    public int DepthCm { get; init; }

    [Range(1, 1000)]
    public int HeightCm { get; init; }

    [Required, StringLength(100)]
    public required string Material { get; init; }

    [Required, StringLength(100)]
    public required string Finish { get; init; }

    [StringLength(300)]
    public string? PosterUrl { get; init; }

    [StringLength(300)]
    public string? ModelUrl { get; init; }

    public bool IsPublished { get; init; } = true;
}

public sealed record PublishProductDto
{
    public bool IsPublished { get; init; }
}

public sealed record ProductSummaryDto(
    Guid Id,
    string Name,
    string Slug,
    string Category,
    string ShortDescription,
    int WidthCm,
    int DepthCm,
    int HeightCm,
    string Material,
    string Finish,
    string? PosterUrl,
    bool Has3D,
    bool IsPublished);

public sealed record ProductAssetDto(
    string Type,
    string Path,
    string Author,
    string License,
    long SizeBytes);

public sealed record ProductDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string Category,
    string ShortDescription,
    int WidthCm,
    int DepthCm,
    int HeightCm,
    string Material,
    string Finish,
    string? PosterUrl,
    bool Has3D,
    bool IsPublished,
    string Description,
    string? ModelUrl,
    string ModelDisclaimer,
    IReadOnlyList<ProductAssetDto> Assets,
    DateTimeOffset CreatedAt);

public sealed record ProductPageDto(
    IReadOnlyList<ProductSummaryDto> Items,
    int Total,
    int Page,
    int PageSize);

public sealed record SearchResultDto(
    ProductSummaryDto Product,
    double Score,
    int Rank);

public sealed record SearchResponseDto(
    Guid SearchId,
    string Mode,
    bool Degraded,
    string? Message,
    string ModelVersion,
    string IndexVersion,
    long DurationMs,
    IReadOnlyList<SearchResultDto> Results);
