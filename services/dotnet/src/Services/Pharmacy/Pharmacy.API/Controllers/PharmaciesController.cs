using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.API.Extensions;
using Pharmacy.Application.Features.Pharmacies.DTOs;
using Pharmacy.Application.Features.Pharmacies.Services;
using Pharmacy.Domain.Enums;

namespace Pharmacy.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/pharmacies")]
public sealed class PharmaciesController(IPharmacyService pharmacyService) : ControllerBase
{
    [Authorize(Roles = "PharmacyOwner")]
    [HttpPost]
    public async Task<IActionResult> Register(
        [FromBody] RegisterPharmacyRequest request,
        [FromServices] IValidator<RegisterPharmacyRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await pharmacyService.RegisterAsync(User.GetUserId(), request, ct);
        if (result.IsFailure)
            return result.ToActionResult();

        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    [Authorize(Roles = "PharmacyOwner")]
    [HttpGet("my")]
    public async Task<IActionResult> GetMyPharmacies(CancellationToken ct)
    {
        var result = await pharmacyService.GetByOwnerAsync(User.GetUserId(), ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner,Admin")]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await pharmacyService.GetByIdAsync(id, User.GetUserId(), User.IsAdmin(), ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdatePharmacyRequest request,
        [FromServices] IValidator<UpdatePharmacyRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await pharmacyService.UpdateAsync(User.GetUserId(), id, request, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner")]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> SetActiveStatus(
        Guid id,
        [FromBody] SetActiveStatusRequest request,
        CancellationToken ct)
    {
        var result = await pharmacyService.SetActiveAsync(User.GetUserId(), id, request.IsActive, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await pharmacyService.DeleteAsync(User.GetUserId(), id, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("admin")]
    public async Task<IActionResult> GetAllForAdmin(
        [FromQuery] PharmacyApprovalStatus? status = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await pharmacyService.GetAllForAdminAsync(status, pageNumber, pageSize, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:guid}/review")]
    public async Task<IActionResult> Review(
        Guid id,
        [FromBody] ReviewPharmacyRequest request,
        [FromServices] IValidator<ReviewPharmacyRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await pharmacyService.ReviewAsync(User.GetUserId(), id, request, ct);
        return result.ToActionResult();
    }
}
