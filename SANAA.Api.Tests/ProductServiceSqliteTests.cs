using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SANAA.Api.Application.Services;
using SANAA.Api.Domain;
using SANAA.Api.Infrastructure;

namespace SANAA.Api.Tests;

public sealed class ProductServiceSqliteTests
{
    [Fact]
    public async Task GetProductsAsync_FiltersByMaterialWithSqlite()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var dbContext = await CreateDbContextAsync(connection);
        dbContext.Products.Add(CreateProduct());
        await dbContext.SaveChangesAsync();

        var service = new ProductService(dbContext);
        var result = await service.GetProductsAsync(
            category: null,
            material: "chêne",
            maxWidthCm: null,
            maxDepthCm: null,
            maxHeightCm: null,
            query: null,
            page: 1,
            pageSize: 20,
            CancellationToken.None);

        var product = Assert.Single(result.Items);
        Assert.Equal("Table d'atelier", product.Name);
    }

    [Fact]
    public async Task GetProductsAsync_FiltersTextWithSqlite()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var dbContext = await CreateDbContextAsync(connection);
        dbContext.Products.Add(CreateProduct());
        await dbContext.SaveChangesAsync();

        var service = new ProductService(dbContext);
        var result = await service.GetProductsAsync(
            category: null,
            material: null,
            maxWidthCm: null,
            maxDepthCm: null,
            maxHeightCm: null,
            query: "chêne",
            page: 1,
            pageSize: 20,
            CancellationToken.None);

        var product = Assert.Single(result.Items);
        Assert.Equal("Table d'atelier", product.Name);
    }

    private static async Task<SanaaDbContext> CreateDbContextAsync(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<SanaaDbContext>()
            .UseSqlite(connection)
            .Options;
        var dbContext = new SanaaDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        return dbContext;
    }

    private static Product CreateProduct() =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = "Table d'atelier",
            Slug = "table-atelier-test",
            Category = "Table",
            Description = "Table compacte en chêne.",
            ShortDescription = "Table compacte",
            WidthCm = 60,
            DepthCm = 40,
            HeightCm = 45,
            Material = "Chêne",
            Finish = "Huile naturelle",
            IsPublished = true,
            IsArchived = false,
            SearchText = "Table d'atelier Chêne",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
}
