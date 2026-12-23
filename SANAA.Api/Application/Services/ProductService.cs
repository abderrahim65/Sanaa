using Microsoft.EntityFrameworkCore;
using SANAA.Api.Contracts.Products;
using SANAA.Api.Domain;
using SANAA.Api.Infrastructure;

namespace SANAA.Api.Application.Services;

public sealed class ProductService(SanaaDbContext dbContext) : IProductService
{
    private const string ModelDisclaimer = "Aperçu indicatif. Les dimensions du devis font référence.";

    public async Task<ProductPageDto> GetProductsAsync(
        string? category,
        string? material,
        int? maxWidthCm,
        int? maxDepthCm,
        int? maxHeightCm,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var products = ApplyFilters(
            dbContext.Products.AsNoTracking(),
            category,
            material,
            maxWidthCm,
            maxDepthCm,
            maxHeightCm);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var pattern = ToLikePattern(query);
            products = dbContext.Database.IsSqlite()
                ? products.Where(product =>
                    EF.Functions.Like(product.Name, pattern, "\\")
                    || EF.Functions.Like(product.Description, pattern, "\\")
                    || EF.Functions.Like(product.Material, pattern, "\\")
                    || EF.Functions.Like(product.Finish, pattern, "\\"))
                : products.Where(product =>
                    EF.Functions.ILike(product.Name, pattern, "\\")
                    || EF.Functions.ILike(product.Description, pattern, "\\")
                    || EF.Functions.ILike(product.Material, pattern, "\\")
                    || EF.Functions.ILike(product.Finish, pattern, "\\"));
        }

        var total = await products.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        if (offset > int.MaxValue)
        {
            return new ProductPageDto([], total, page, pageSize);
        }

        var productRows = await products
            .OrderBy(product => product.Name)
            .Skip((int)offset)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);

        return new ProductPageDto(productRows.Select(ToSummary).ToArray(), total, page, pageSize);
    }

    public async Task<IReadOnlyList<ProductSummaryDto>> GetAdmissibleProductsAsync(
        string? category,
        string? material,
        int? maxWidthCm,
        int? maxDepthCm,
        int? maxHeightCm,
        CancellationToken cancellationToken)
    {
        var products = await ApplyFilters(
                dbContext.Products.AsNoTracking(),
                category,
                material,
                maxWidthCm,
                maxDepthCm,
                maxHeightCm)
            .OrderBy(product => product.Name)
            .ToArrayAsync(cancellationToken);

        return products.Select(ToSummary).ToArray();
    }

    public async Task<IReadOnlyList<(ProductSummaryDto Product, double Score)>> SearchTextAsync(
        string query,
        string? category,
        string? material,
        int? maxWidthCm,
        int? maxDepthCm,
        int? maxHeightCm,
        int limit,
        CancellationToken cancellationToken)
    {
        var terms = query.Split(
                (char[]?)null,
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (terms.Length == 0)
        {
            return [];
        }

        var candidates = await ApplyFilters(
                dbContext.Products.AsNoTracking(),
                category,
                material,
                maxWidthCm,
                maxDepthCm,
                maxHeightCm)
            .ToArrayAsync(cancellationToken);

        return candidates
            .Select(product => (
                Product: ToSummary(product),
                Score: (double)terms.Count(term =>
                    product.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || product.Description.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || product.Material.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || product.Finish.Contains(term, StringComparison.OrdinalIgnoreCase))))
            .Where(result => result.Score > 0)
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.Product.Name, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .ToArray();
    }

    public async Task<ProductDetailDto?> GetProductAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var product = await dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(
                candidate => candidate.Id == id && candidate.IsPublished && !candidate.IsArchived,
                cancellationToken);

        return product is null ? null : ToDetail(product);
    }

    public async Task<ProductDetailDto> CreateProductAsync(
        CreateProductDto request,
        CancellationToken cancellationToken)
    {
        var posterUrl = NormalizeLocalAssetPath(request.PosterUrl, "/images/");
        var modelUrl = NormalizeLocalAssetPath(request.ModelUrl, "/models/");
        var now = DateTimeOffset.UtcNow;
        var baseSlug = Slugify(request.Name);
        var slug = $"{baseSlug}-{now.ToUnixTimeSeconds():x}";
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Slug = slug,
            Category = request.Category.Trim(),
            ShortDescription = request.ShortDescription.Trim(),
            Description = request.Description.Trim(),
            WidthCm = request.WidthCm,
            DepthCm = request.DepthCm,
            HeightCm = request.HeightCm,
            Material = request.Material.Trim(),
            Finish = request.Finish.Trim(),
            PosterUrl = posterUrl,
            ModelUrl = modelUrl,
            IsPublished = request.IsPublished,
            IsArchived = false,
            SearchText = $"{request.Name.Trim()} {request.Category.Trim()} {request.Material.Trim()} {request.Finish.Trim()} {request.ShortDescription.Trim()} {request.Description.Trim()}",
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDetail(product);
    }

    public async Task<bool> SetPublishedAsync(
        Guid id,
        bool isPublished,
        CancellationToken cancellationToken)
    {
        var product = await dbContext.Products.FirstOrDefaultAsync(p => p.Id == id && !p.IsArchived, cancellationToken);
        if (product is null) return false;
        product.IsPublished = isPublished;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ArchiveAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null) return false;
        product.IsArchived = true;
        product.IsPublished = false;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static string? NormalizeLocalAssetPath(string? value, string requiredPrefix)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        if (!trimmed.StartsWith(requiredPrefix, StringComparison.Ordinal) || trimmed.Contains("..", StringComparison.Ordinal))
        {
            throw new ArgumentException($"Asset path must start with '{requiredPrefix}'.");
        }
        return trimmed;
    }

    private static string Slugify(string value)
    {
        var chars = value.Trim().ToLowerInvariant()
            .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
            .ToArray();
        var slug = new string(chars);
        while (slug.Contains("--", StringComparison.Ordinal))
        {
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        }
        return slug.Trim('-') is { Length: > 0 } s ? s : "piece";
    }

    private IQueryable<Product> ApplyFilters(
        IQueryable<Product> products,
        string? category,
        string? material,
        int? maxWidthCm,
        int? maxDepthCm,
        int? maxHeightCm)
    {
        products = products.Where(product => product.IsPublished && !product.IsArchived);
        if (!string.IsNullOrWhiteSpace(category))
        {
            products = products.Where(product =>
                product.Category.ToLower() == category.Trim().ToLower());
        }

        if (!string.IsNullOrWhiteSpace(material))
        {
            var pattern = ToLikePattern(material);
            products = dbContext.Database.IsSqlite()
                ? products.Where(product => EF.Functions.Like(product.Material, pattern, "\\"))
                : products.Where(product => EF.Functions.ILike(product.Material, pattern, "\\"));
        }

        if (maxWidthCm is not null)
        {
            products = products.Where(product => product.WidthCm <= maxWidthCm.Value);
        }

        if (maxDepthCm is not null)
        {
            products = products.Where(product => product.DepthCm <= maxDepthCm.Value);
        }

        if (maxHeightCm is not null)
        {
            products = products.Where(product => product.HeightCm <= maxHeightCm.Value);
        }

        return products;
    }

    private static string ToLikePattern(string value) =>
        $"%{value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)}%";

    private static ProductSummaryDto ToSummary(Product product) =>
        new(
            product.Id,
            product.Name,
            product.Slug,
            product.Category,
            product.ShortDescription,
            product.WidthCm,
            product.DepthCm,
            product.HeightCm,
            product.Material,
            product.Finish,
            product.PosterUrl,
            !string.IsNullOrWhiteSpace(product.ModelUrl),
            product.IsPublished);

    private static ProductDetailDto ToDetail(Product product) =>
        new(
            product.Id,
            product.Name,
            product.Slug,
            product.Category,
            product.ShortDescription,
            product.WidthCm,
            product.DepthCm,
            product.HeightCm,
            product.Material,
            product.Finish,
            product.PosterUrl,
            !string.IsNullOrWhiteSpace(product.ModelUrl),
            product.IsPublished,
            product.Description,
            product.ModelUrl,
            ModelDisclaimer,
            Array.Empty<ProductAssetDto>(),
            product.CreatedAt);
}
