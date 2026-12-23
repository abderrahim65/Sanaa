using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SANAA.Api.Domain;

namespace SANAA.Api.Infrastructure;

public static class CatalogueSeeder
{
    public static async Task SeedAsync(
        SanaaDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        var path = Path.Combine(AppContext.BaseDirectory, "data", "catalogue.json");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The shared catalogue file was not found.", path);
        }

        await using var stream = File.OpenRead(path);
        var catalogue = await JsonSerializer.DeserializeAsync<CatalogueFile>(
            stream,
            new JsonSerializerOptions(JsonSerializerDefaults.Web),
            cancellationToken)
            ?? throw new InvalidDataException("The shared catalogue is empty or invalid.");

        if (catalogue.Products.Count == 0
            || catalogue.Products.Any(product => product.Id == Guid.Empty
                || string.IsNullOrWhiteSpace(product.Slug)
                || string.IsNullOrWhiteSpace(product.SearchText))
            || catalogue.Products.Select(product => product.Id).Distinct().Count() != catalogue.Products.Count
            || catalogue.Products.Select(product => product.Slug).Distinct(StringComparer.Ordinal).Count()
                != catalogue.Products.Count)
        {
            throw new InvalidDataException("The shared catalogue contains invalid or duplicate products.");
        }

        var products = catalogue.Products.Select(product => new Product
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            Category = product.Category,
            Description = product.Description,
            ShortDescription = product.ShortDescription,
            WidthCm = product.WidthCm,
            DepthCm = product.DepthCm,
            HeightCm = product.HeightCm,
            Material = product.Material,
            Finish = product.Finish,
            IsPublished = product.IsPublished,
            IsArchived = product.IsArchived,
            ModelUrl = product.ModelUrl,
            PosterUrl = product.PosterUrl,
            SearchText = product.SearchText,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.CreatedAt
        });

        dbContext.Products.AddRange(products);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private sealed class CatalogueFile
    {
        public List<CatalogueProduct> Products { get; init; } = [];
    }

    private sealed class CatalogueProduct
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string Slug { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string ShortDescription { get; init; } = string.Empty;
        public int WidthCm { get; init; }
        public int DepthCm { get; init; }
        public int HeightCm { get; init; }
        public string Material { get; init; } = string.Empty;
        public string Finish { get; init; } = string.Empty;
        public bool IsPublished { get; init; }
        public bool IsArchived { get; init; }
        public string? ModelUrl { get; init; }
        public string? PosterUrl { get; init; }
        public string SearchText { get; init; } = string.Empty;
        public DateTimeOffset CreatedAt { get; init; }
    }
}
