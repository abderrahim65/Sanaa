using SANAA.Api.Contracts.Products;

namespace SANAA.Api.Application.Services;

public interface IProductService
{
    Task<ProductPageDto> GetProductsAsync(
        string? category,
        string? material,
        int? maxWidthCm,
        int? maxDepthCm,
        int? maxHeightCm,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductSummaryDto>> GetAdmissibleProductsAsync(
        string? category,
        string? material,
        int? maxWidthCm,
        int? maxDepthCm,
        int? maxHeightCm,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<(ProductSummaryDto Product, double Score)>> SearchTextAsync(
        string query,
        string? category,
        string? material,
        int? maxWidthCm,
        int? maxDepthCm,
        int? maxHeightCm,
        int limit,
        CancellationToken cancellationToken);

    Task<ProductDetailDto?> GetProductAsync(Guid id, CancellationToken cancellationToken);

    Task<ProductDetailDto> CreateProductAsync(
        CreateProductDto request,
        CancellationToken cancellationToken);

    Task<bool> SetPublishedAsync(
        Guid id,
        bool isPublished,
        CancellationToken cancellationToken);

    Task<bool> ArchiveAsync(
        Guid id,
        CancellationToken cancellationToken);
}
