using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.API.Extensions;
using Pharmacy.Application.Features.Inventories.DTOs;
using Pharmacy.Application.Features.Inventories.Services;
using Pharmacy.Domain.Enums;

namespace Pharmacy.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/branches/{branchId:guid}/inventory")]
public sealed class InventoriesController(IBranchInventoryService inventoryService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetPublicForBranch(
        Guid branchId,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] string? search = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await inventoryService.GetPublicForBranchAsync(branchId, categoryId, search, pageNumber, pageSize, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner,PharmacyStaff")]
    [HttpGet("manage")]
    public async Task<IActionResult> GetForManagement(
        Guid branchId,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] string? search = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await inventoryService.GetForManagementAsync(
            User.GetUserId(), User.IsOwner(), User.IsStaff(), branchId, categoryId, search, pageNumber, pageSize, ct);

        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner,PharmacyStaff")]
    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs(
        Guid branchId,
        [FromQuery] Guid? inventoryId = null,
        [FromQuery] InventoryChangeType? changeType = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await inventoryService.GetLogsAsync(
            User.GetUserId(), User.IsOwner(), User.IsStaff(), branchId, inventoryId, changeType, pageNumber, pageSize, ct);

        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner,PharmacyStaff")]
    [HttpPost]
    public async Task<IActionResult> AddItem(
        Guid branchId,
        [FromBody] AddBranchInventoryRequest request,
        [FromServices] IValidator<AddBranchInventoryRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await inventoryService.AddItemAsync(
            User.GetUserId(), User.IsOwner(), User.IsStaff(), branchId, request, ct);

        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner,PharmacyStaff")]
    [HttpPut("{inventoryId:guid}")]
    public async Task<IActionResult> UpdateItem(
        Guid branchId,
        Guid inventoryId,
        [FromBody] UpdateBranchInventoryRequest request,
        [FromServices] IValidator<UpdateBranchInventoryRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await inventoryService.UpdateItemAsync(
            User.GetUserId(), User.IsOwner(), User.IsStaff(), branchId, inventoryId, request, ct);

        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner,PharmacyStaff")]
    [HttpDelete("{inventoryId:guid}")]
    public async Task<IActionResult> DeleteItem(Guid branchId, Guid inventoryId, CancellationToken ct)
    {
        var result = await inventoryService.DeleteItemAsync(
            User.GetUserId(), User.IsOwner(), User.IsStaff(), branchId, inventoryId, ct);

        return result.ToActionResult();
    }
}
