using System.ComponentModel.DataAnnotations;

namespace SANAA.Api.Contracts.Products;

public sealed class SearchRequestDto
{
    [Required(AllowEmptyStrings = true)]
    [StringLength(1000)]
    public string Text { get; init; } = string.Empty;

    [StringLength(100)]
    public string? Category { get; init; }

    [StringLength(100)]
    public string? Material { get; init; }

    [Range(1, 1000)]
    public int? MaxWidthCm { get; init; }

    [Range(1, 1000)]
    public int? MaxDepthCm { get; init; }

    [Range(1, 1000)]
    public int? MaxHeightCm { get; init; }

    [Range(1, 50)]
    public int Limit { get; init; } = 12;
}
