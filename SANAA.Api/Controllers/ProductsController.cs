using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAA.Api.Application.Services;
using SANAA.Api.Contracts.Products;
using SANAA.Api.Filters;

namespace SANAA.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(IProductService productService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ProductPageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductPageDto>> GetProducts(
        [FromQuery] string? category,
        [FromQuery] string? material,
        [FromQuery, Range(1, 1000)] int? maxWidthCm,
        [FromQuery, Range(1, 1000)] int? maxDepthCm,
        [FromQuery, Range(1, 1000)] int? maxHeightCm,
        [FromQuery, StringLength(200)] string? q,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        var products = await productService.GetProductsAsync(
            category,
            material,
            maxWidthCm,
            maxDepthCm,
            maxHeightCm,
            q,
            page,
            pageSize,
            cancellationToken);
        return Ok(products);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDetailDto>> GetProduct(
        Guid id,
        CancellationToken cancellationToken)
    {
        var product = await productService.GetProductAsync(id, cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost]
    [Authorize(Roles = "Artisan,Admin")]
    [ValidateAntiForgeryHeader]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductDetailDto>> CreateProduct(
        [FromBody] CreateProductDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await productService.CreateProductAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetProduct), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = ex.Message
            });
        }
    }

    [HttpPatch("{id:guid}/publish")]
    [Authorize(Roles = "Artisan,Admin")]
    [ValidateAntiForgeryHeader]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PublishProduct(
        Guid id,
        [FromBody] PublishProductDto request,
        CancellationToken cancellationToken) =>
        await productService.SetPublishedAsync(id, request.IsPublished, cancellationToken)
            ? NoContent()
            : NotFound();

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Roles = "Artisan,Admin")]
    [ValidateAntiForgeryHeader]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ArchiveProduct(
        Guid id,
        CancellationToken cancellationToken) =>
        await productService.ArchiveAsync(id, cancellationToken)
            ? NoContent()
            : NotFound();
}
