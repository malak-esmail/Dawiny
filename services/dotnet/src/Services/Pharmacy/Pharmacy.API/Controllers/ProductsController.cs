using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.API.Extensions;
using Pharmacy.Application.Features.Catalog.DTOs;
using Pharmacy.Application.Features.Catalog.Services;
using Pharmacy.Application.Features.Pharmacies.DTOs;
using Pharmacy.Domain.Enums;

namespace Pharmacy.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/products")]
public sealed class ProductsController(IProductService productService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? categoryId = null,
        [FromQuery] string? categorySlug = null,
        [FromQuery] ProductType? productType = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? suggested = null,
        [FromQuery] bool includeInactive = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var allowInactive = includeInactive && User.IsAdmin();
        var result = await productService.GetPagedAsync(
            categoryId,
            categorySlug,
            productType,
            search,
            suggested,
            allowInactive,
            pageNumber,
            pageSize,
            ct);

        return result.ToActionResult();
    }

    [AllowAnonymous]
    [HttpGet("suggested")]
    public async Task<IActionResult> GetSuggested([FromQuery] int limit = 6, CancellationToken ct = default)
    {
        var result = await productService.GetSuggestedAsync(limit, ct);
        return result.ToActionResult();
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await productService.GetByIdAsync(id, User.IsAdmin(), ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductRequest request,
        [FromServices] IValidator<CreateProductRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await productService.CreateAsync(request, ct);
        if (result.IsFailure)
            return result.ToActionResult();

        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateProductRequest request,
        [FromServices] IValidator<UpdateProductRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await productService.UpdateAsync(id, request, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> SetActiveStatus(
        Guid id,
        [FromBody] SetActiveStatusRequest request,
        CancellationToken ct)
    {
        var result = await productService.SetActiveAsync(id, request.IsActive, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await productService.DeleteAsync(id, ct);
        return result.ToActionResult();
    }
}
