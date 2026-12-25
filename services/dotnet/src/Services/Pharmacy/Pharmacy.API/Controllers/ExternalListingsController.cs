using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.API.Extensions;
using Pharmacy.Application.Features.ExternalListings.DTOs;
using Pharmacy.Application.Features.ExternalListings.Services;

namespace Pharmacy.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/branches/{branchId:guid}/external-listings")]
public sealed class ExternalListingsController(IBranchExternalListingService listingService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetByBranch(Guid branchId, CancellationToken ct)
    {
        var result = await listingService.GetByBranchAsync(branchId, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner,PharmacyStaff,Admin")]
    [HttpPut]
    public async Task<IActionResult> Upsert(
        Guid branchId,
        [FromBody] UpsertExternalListingRequest request,
        [FromServices] IValidator<UpsertExternalListingRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await listingService.UpsertAsync(
            User.GetUserId(), User.IsOwner(), User.IsStaff(), User.IsAdmin(), branchId, request, ct);

        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner,PharmacyStaff,Admin")]
    [HttpPost("sync")]
    public async Task<IActionResult> Sync(
        Guid branchId,
        [FromBody] SyncExternalListingRequest request,
        [FromServices] IValidator<SyncExternalListingRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await listingService.SyncAsync(
            User.GetUserId(), User.IsOwner(), User.IsStaff(), User.IsAdmin(), branchId, request, ct);

        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner,PharmacyStaff,Admin")]
    [HttpDelete("{listingId:guid}")]
    public async Task<IActionResult> Delete(Guid branchId, Guid listingId, CancellationToken ct)
    {
        var result = await listingService.DeleteAsync(
            User.GetUserId(), User.IsOwner(), User.IsStaff(), User.IsAdmin(), branchId, listingId, ct);

        return result.ToActionResult();
    }
}
