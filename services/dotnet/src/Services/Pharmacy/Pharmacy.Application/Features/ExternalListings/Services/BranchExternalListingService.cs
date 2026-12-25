using Dawiny.BuildingBlocks.Results;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Features.ExternalListings.DTOs;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Application.Features.ExternalListings.Services;

public interface IBranchExternalListingService
{
    Task<Result<IReadOnlyList<BranchExternalListingDto>>> GetByBranchAsync(Guid branchId, CancellationToken ct = default);
    Task<Result<BranchExternalListingDto>> UpsertAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        bool isAdmin,
        Guid branchId,
        UpsertExternalListingRequest request,
        CancellationToken ct = default);
    Task<Result<BranchExternalListingDto>> SyncAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        bool isAdmin,
        Guid branchId,
        SyncExternalListingRequest request,
        CancellationToken ct = default);
    Task<Result> DeleteAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        bool isAdmin,
        Guid branchId,
        Guid listingId,
        CancellationToken ct = default);
}

public sealed class BranchExternalListingService(
    IPharmacyBranchRepository branchRepository,
    IBranchExternalListingRepository listingRepository,
    IExternalListingSyncClient syncClient,
    IUnitOfWork unitOfWork) : IBranchExternalListingService
{
    public async Task<Result<IReadOnlyList<BranchExternalListingDto>>> GetByBranchAsync(Guid branchId, CancellationToken ct = default)
    {
        var branch = await branchRepository.GetByIdAsync(branchId, ct);
        if (branch is null)
            return Result.Failure<IReadOnlyList<BranchExternalListingDto>>(Error.NotFound("Branch.NotFound", "Pharmacy branch not found."));

        var items = await listingRepository.GetByBranchIdAsync(branchId, ct);
        return Result.Success<IReadOnlyList<BranchExternalListingDto>>(items.Select(Map).ToList());
    }

    public async Task<Result<BranchExternalListingDto>> UpsertAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        bool isAdmin,
        Guid branchId,
        UpsertExternalListingRequest request,
        CancellationToken ct = default)
    {
        var access = await VerifyBranchAccessAsync(callerUserId, isOwner, isStaff, isAdmin, branchId, ct);
        if (access.IsFailure)
            return Result.Failure<BranchExternalListingDto>(access.Error);

        var provider = request.Provider.Trim();
        var existing = await listingRepository.GetByBranchAndProviderAsync(branchId, provider, ct);
        var now = DateTime.UtcNow;

        if (existing is null)
        {
            existing = BranchExternalListing.Create(
                branchId,
                provider,
                request.ExternalPlaceId,
                request.ExternalUrl,
                request.ExternalRating,
                request.ExternalReviewCount,
                now);
            await listingRepository.AddAsync(existing, ct);
        }
        else
        {
            existing.UpdateSyncData(
                request.ExternalPlaceId,
                request.ExternalUrl,
                request.ExternalRating,
                request.ExternalReviewCount,
                now);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(Map(existing));
    }

    public async Task<Result<BranchExternalListingDto>> SyncAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        bool isAdmin,
        Guid branchId,
        SyncExternalListingRequest request,
        CancellationToken ct = default)
    {
        var access = await VerifyBranchAccessAsync(callerUserId, isOwner, isStaff, isAdmin, branchId, ct);
        if (access.IsFailure)
            return Result.Failure<BranchExternalListingDto>(access.Error);

        var fetched = await syncClient.FetchPlaceDetailsAsync(request.Provider.Trim(), request.ExternalPlaceId.Trim(), ct);
        if (fetched.IsFailure)
            return Result.Failure<BranchExternalListingDto>(fetched.Error);

        var data = fetched.Value;
        var provider = request.Provider.Trim();
        var existing = await listingRepository.GetByBranchAndProviderAsync(branchId, provider, ct);

        if (existing is null)
        {
            existing = BranchExternalListing.Create(
                branchId,
                provider,
                data.ExternalPlaceId,
                data.ExternalUrl,
                data.Rating,
                data.ReviewCount,
                data.SyncedAt);
            await listingRepository.AddAsync(existing, ct);
        }
        else
        {
            existing.UpdateSyncData(
                data.ExternalPlaceId,
                data.ExternalUrl,
                data.Rating,
                data.ReviewCount,
                data.SyncedAt);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(Map(existing));
    }

    public async Task<Result> DeleteAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        bool isAdmin,
        Guid branchId,
        Guid listingId,
        CancellationToken ct = default)
    {
        var access = await VerifyBranchAccessAsync(callerUserId, isOwner, isStaff, isAdmin, branchId, ct);
        if (access.IsFailure)
            return Result.Failure(access.Error);

        var listing = await listingRepository.GetByIdAsync(listingId, ct);
        if (listing is null || listing.BranchId != branchId)
            return Result.Failure(Error.NotFound("ExternalListing.NotFound", "External listing not found."));

        listing.SoftDelete();
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    private async Task<Result<PharmacyBranch>> VerifyBranchAccessAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        bool isAdmin,
        Guid branchId,
        CancellationToken ct)
    {
        var branch = await branchRepository.GetByIdWithPharmacyAsync(branchId, ct);
        if (branch is null)
            return Result.Failure<PharmacyBranch>(Error.NotFound("Branch.NotFound", "Pharmacy branch not found."));

        if (isAdmin)
            return Result.Success(branch);

        if (isOwner && branch.Pharmacy.OwnerUserId == callerUserId)
            return Result.Success(branch);

        if (isStaff && branch.AssignedStaffUserId == callerUserId)
            return Result.Success(branch);

        return Result.Failure<PharmacyBranch>(Error.Forbidden("Branch.Forbidden", "You do not have permission to manage this branch."));
    }

    private static BranchExternalListingDto Map(BranchExternalListing l) => new(
        l.Id,
        l.BranchId,
        l.Provider,
        l.ExternalPlaceId,
        l.ExternalUrl,
        l.ExternalRating,
        l.ExternalReviewCount,
        l.LastSyncedAt,
        l.CreatedAt,
        l.UpdatedAt);
}
