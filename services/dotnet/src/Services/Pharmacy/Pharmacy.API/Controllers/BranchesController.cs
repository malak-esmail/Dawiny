using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.API.Extensions;
using Pharmacy.Application.Features.Branches.DTOs;
using Pharmacy.Application.Features.Branches.Services;
using Pharmacy.Application.Features.Pharmacies.DTOs;

namespace Pharmacy.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}")]
public sealed class BranchesController(IPharmacyBranchService branchService) : ControllerBase
{
    [Authorize(Roles = "PharmacyOwner")]
    [HttpPost("pharmacies/{pharmacyId:guid}/branches")]
    public async Task<IActionResult> Create(
        Guid pharmacyId,
        [FromBody] CreateBranchRequest request,
        [FromServices] IValidator<CreateBranchRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await branchService.CreateAsync(User.GetUserId(), pharmacyId, request, ct);
        if (result.IsFailure)
            return result.ToActionResult();

        return CreatedAtAction(nameof(GetPublicById), new { branchId = result.Value.Id }, result.Value);
    }

    [Authorize(Roles = "PharmacyOwner,Admin")]
    [HttpGet("pharmacies/{pharmacyId:guid}/branches")]
    public async Task<IActionResult> GetByPharmacy(Guid pharmacyId, CancellationToken ct)
    {
        var result = await branchService.GetByPharmacyAsync(pharmacyId, User.GetUserId(), User.IsAdmin(), ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner")]
    [HttpPut("pharmacies/{pharmacyId:guid}/branches/{branchId:guid}")]
    public async Task<IActionResult> Update(
        Guid pharmacyId,
        Guid branchId,
        [FromBody] UpdateBranchRequest request,
        [FromServices] IValidator<UpdateBranchRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await branchService.UpdateAsync(User.GetUserId(), pharmacyId, branchId, request, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner")]
    [HttpPatch("pharmacies/{pharmacyId:guid}/branches/{branchId:guid}/status")]
    public async Task<IActionResult> SetActiveStatus(
        Guid pharmacyId,
        Guid branchId,
        [FromBody] SetActiveStatusRequest request,
        CancellationToken ct)
    {
        var result = await branchService.SetActiveAsync(User.GetUserId(), pharmacyId, branchId, request.IsActive, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner")]
    [HttpDelete("pharmacies/{pharmacyId:guid}/branches/{branchId:guid}")]
    public async Task<IActionResult> Delete(Guid pharmacyId, Guid branchId, CancellationToken ct)
    {
        var result = await branchService.DeleteAsync(User.GetUserId(), pharmacyId, branchId, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyStaff")]
    [HttpGet("branches/my")]
    public async Task<IActionResult> GetMyAssignedBranch(CancellationToken ct)
    {
        var result = await branchService.GetMyAssignedBranchAsync(User.GetUserId(), ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyStaff")]
    [HttpPatch("branches/my/status")]
    public async Task<IActionResult> SetMyBranchActiveStatus(
        [FromBody] SetActiveStatusRequest request,
        CancellationToken ct)
    {
        var result = await branchService.SetMyBranchActiveAsync(User.GetUserId(), request.IsActive, ct);
        return result.ToActionResult();
    }

    [AllowAnonymous]
    [HttpGet("branches/nearby")]
    public async Task<IActionResult> GetNearby(
        [FromQuery] decimal latitude,
        [FromQuery] decimal longitude,
        [FromQuery] double radiusKm = 10,
        [FromQuery] bool onlyOpenNow = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await branchService.GetNearbyAsync(latitude, longitude, radiusKm, onlyOpenNow, null, pageNumber, pageSize, ct);
        return result.ToActionResult();
    }

    [AllowAnonymous]
    [HttpGet("branches/{branchId:guid}")]
    public async Task<IActionResult> GetPublicById(
        Guid branchId,
        [FromQuery] decimal? latitude = null,
        [FromQuery] decimal? longitude = null,
        CancellationToken ct = default)
    {
        var result = await branchService.GetPublicByIdAsync(branchId, latitude, longitude, null, ct);
        return result.ToActionResult();
    }
}
