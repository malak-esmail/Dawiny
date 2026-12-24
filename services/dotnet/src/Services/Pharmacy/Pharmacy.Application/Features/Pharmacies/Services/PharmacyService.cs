using Dawiny.BuildingBlocks.Pagination;
using Dawiny.BuildingBlocks.Results;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Features.Pharmacies.DTOs;
using Pharmacy.Domain.Enums;
using PharmacyEntity = Pharmacy.Domain.Entities.Pharmacy;

namespace Pharmacy.Application.Features.Pharmacies.Services;

public interface IPharmacyService
{
    Task<Result<PharmacyDto>> RegisterAsync(Guid ownerUserId, RegisterPharmacyRequest request, CancellationToken ct = default);
    Task<Result<IReadOnlyList<PharmacyDto>>> GetByOwnerAsync(Guid ownerUserId, CancellationToken ct = default);
    Task<Result<PharmacyDto>> GetByIdAsync(Guid pharmacyId, Guid callerUserId, bool isAdmin, CancellationToken ct = default);
    Task<Result<PharmacyDto>> UpdateAsync(Guid ownerUserId, Guid pharmacyId, UpdatePharmacyRequest request, CancellationToken ct = default);
    Task<Result<PharmacyDto>> SetActiveAsync(Guid ownerUserId, Guid pharmacyId, bool isActive, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid ownerUserId, Guid pharmacyId, CancellationToken ct = default);
    Task<Result<PagedList<PharmacyDto>>> GetAllForAdminAsync(PharmacyApprovalStatus? status, int pageNumber = 1, int pageSize = 20, CancellationToken ct = default);
    Task<Result<PharmacyDto>> ReviewAsync(Guid adminUserId, Guid pharmacyId, ReviewPharmacyRequest request, CancellationToken ct = default);
}

public sealed class PharmacyService(
    IPharmacyRepository pharmacyRepository,
    IUnitOfWork unitOfWork) : IPharmacyService
{
    public async Task<Result<PharmacyDto>> RegisterAsync(
        Guid ownerUserId,
        RegisterPharmacyRequest request,
        CancellationToken ct = default)
    {
        var regNo = request.CommercialRegisterNo.Trim();
        if (await pharmacyRepository.ExistsByCommercialRegisterNoAsync(regNo, null, ct))
            return Result.Failure<PharmacyDto>(Error.Conflict("Pharmacy.CommercialRegisterExists", "Commercial register number is already registered."));

        var pharmacy = PharmacyEntity.Create(ownerUserId, request.Name, regNo, request.LicenseDocumentKey);
        await pharmacyRepository.AddAsync(pharmacy, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(pharmacy));
    }

    public async Task<Result<IReadOnlyList<PharmacyDto>>> GetByOwnerAsync(Guid ownerUserId, CancellationToken ct = default)
    {
        var list = await pharmacyRepository.GetByOwnerIdAsync(ownerUserId, ct);
        return Result.Success<IReadOnlyList<PharmacyDto>>(list.Select(Map).ToList());
    }

    public async Task<Result<PharmacyDto>> GetByIdAsync(
        Guid pharmacyId,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var pharmacy = await pharmacyRepository.GetByIdWithBranchesAsync(pharmacyId, ct);
        if (pharmacy is null)
            return Result.Failure<PharmacyDto>(Error.NotFound("Pharmacy.NotFound", "Pharmacy not found."));

        if (!isAdmin && pharmacy.OwnerUserId != callerUserId)
            return Result.Failure<PharmacyDto>(Error.Forbidden("Pharmacy.Forbidden", "You do not have access to this pharmacy."));

        return Result.Success(Map(pharmacy));
    }

    public async Task<Result<PharmacyDto>> UpdateAsync(
        Guid ownerUserId,
        Guid pharmacyId,
        UpdatePharmacyRequest request,
        CancellationToken ct = default)
    {
        var pharmacy = await pharmacyRepository.GetByIdWithBranchesAsync(pharmacyId, ct);
        if (pharmacy is null)
            return Result.Failure<PharmacyDto>(Error.NotFound("Pharmacy.NotFound", "Pharmacy not found."));

        if (pharmacy.OwnerUserId != ownerUserId)
            return Result.Failure<PharmacyDto>(Error.Forbidden("Pharmacy.Forbidden", "You do not own this pharmacy."));

        var regNo = request.CommercialRegisterNo.Trim();
        if (await pharmacyRepository.ExistsByCommercialRegisterNoAsync(regNo, pharmacy.Id, ct))
            return Result.Failure<PharmacyDto>(Error.Conflict("Pharmacy.CommercialRegisterExists", "Commercial register number is already registered."));

        pharmacy.UpdateDetails(request.Name, regNo, request.LicenseDocumentKey);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(pharmacy));
    }

    public async Task<Result<PharmacyDto>> SetActiveAsync(
        Guid ownerUserId,
        Guid pharmacyId,
        bool isActive,
        CancellationToken ct = default)
    {
        var pharmacy = await pharmacyRepository.GetByIdWithBranchesAsync(pharmacyId, ct);
        if (pharmacy is null)
            return Result.Failure<PharmacyDto>(Error.NotFound("Pharmacy.NotFound", "Pharmacy not found."));

        if (pharmacy.OwnerUserId != ownerUserId)
            return Result.Failure<PharmacyDto>(Error.Forbidden("Pharmacy.Forbidden", "You do not own this pharmacy."));

        pharmacy.SetActive(isActive);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(pharmacy));
    }

    public async Task<Result> DeleteAsync(Guid ownerUserId, Guid pharmacyId, CancellationToken ct = default)
    {
        var pharmacy = await pharmacyRepository.GetByIdWithBranchesAsync(pharmacyId, ct);
        if (pharmacy is null)
            return Result.Failure(Error.NotFound("Pharmacy.NotFound", "Pharmacy not found."));

        if (pharmacy.OwnerUserId != ownerUserId)
            return Result.Failure(Error.Forbidden("Pharmacy.Forbidden", "You do not own this pharmacy."));

        foreach (var branch in pharmacy.Branches)
            branch.SoftDelete();

        pharmacy.SoftDelete();
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    public async Task<Result<PagedList<PharmacyDto>>> GetAllForAdminAsync(
        PharmacyApprovalStatus? status,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var page = await pharmacyRepository.GetPagedAsync(status, pageNumber, pageSize, ct);
        var items = page.Items.Select(Map).ToList();

        return Result.Success(new PagedList<PharmacyDto>(items, page.PageNumber, page.PageSize, page.TotalCount));
    }

    public async Task<Result<PharmacyDto>> ReviewAsync(
        Guid adminUserId,
        Guid pharmacyId,
        ReviewPharmacyRequest request,
        CancellationToken ct = default)
    {
        var pharmacy = await pharmacyRepository.GetByIdWithBranchesAsync(pharmacyId, ct);
        if (pharmacy is null)
            return Result.Failure<PharmacyDto>(Error.NotFound("Pharmacy.NotFound", "Pharmacy not found."));

        switch (request.Decision)
        {
            case PharmacyApprovalStatus.Approved:
                pharmacy.Approve(adminUserId);
                break;

            case PharmacyApprovalStatus.Rejected:
                pharmacy.Reject(adminUserId, request.Reason ?? string.Empty);
                break;

            case PharmacyApprovalStatus.Suspended:
                pharmacy.Suspend(adminUserId, request.Reason ?? string.Empty);
                break;

            default:
                return Result.Failure<PharmacyDto>(Error.Validation("Pharmacy.InvalidDecision", "Unsupported review decision."));
        }

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(Map(pharmacy));
    }

    private static PharmacyDto Map(PharmacyEntity p) => new(
        p.Id,
        p.OwnerUserId,
        p.Name,
        p.CommercialRegisterNo,
        p.LicenseDocumentKey,
        p.ApprovalStatus.ToString(),
        p.ReviewedByUserId,
        p.RejectionReason,
        p.IsActive,
        p.Branches.Count,
        p.CreatedAt,
        p.UpdatedAt);
}
