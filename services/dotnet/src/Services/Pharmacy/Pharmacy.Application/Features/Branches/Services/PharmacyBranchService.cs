using Dawiny.BuildingBlocks.Pagination;
using Dawiny.BuildingBlocks.Results;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Features.Branches.DTOs;
using Pharmacy.Domain.Entities;
using Pharmacy.Domain.Enums;

namespace Pharmacy.Application.Features.Branches.Services;

public interface IPharmacyBranchService
{
    Task<Result<BranchDto>> CreateAsync(Guid ownerUserId, Guid pharmacyId, CreateBranchRequest request, CancellationToken ct = default);
    Task<Result<IReadOnlyList<BranchDto>>> GetByPharmacyAsync(Guid pharmacyId, Guid callerUserId, bool isAdmin, CancellationToken ct = default);
    Task<Result<BranchDto>> UpdateAsync(Guid ownerUserId, Guid pharmacyId, Guid branchId, UpdateBranchRequest request, CancellationToken ct = default);
    Task<Result<BranchDto>> SetActiveAsync(Guid ownerUserId, Guid pharmacyId, Guid branchId, bool isActive, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid ownerUserId, Guid pharmacyId, Guid branchId, CancellationToken ct = default);
    Task<Result<BranchDto>> GetMyAssignedBranchAsync(Guid staffUserId, CancellationToken ct = default);
    Task<Result<BranchDto>> SetMyBranchActiveAsync(Guid staffUserId, bool isActive, CancellationToken ct = default);
    Task<Result<PagedList<NearbyBranchDto>>> GetNearbyAsync(decimal latitude, decimal longitude, double radiusKm = 10, bool onlyOpenNow = false, TimeOnly? currentTime = null, int pageNumber = 1, int pageSize = 20, CancellationToken ct = default);
    Task<Result<NearbyBranchDto>> GetPublicByIdAsync(Guid branchId, decimal? latitude = null, decimal? longitude = null, TimeOnly? currentTime = null, CancellationToken ct = default);
}

public sealed class PharmacyBranchService(
    IPharmacyRepository pharmacyRepository,
    IPharmacyBranchRepository branchRepository,
    IIdentityServiceClient identityClient,
    IUnitOfWork unitOfWork) : IPharmacyBranchService
{
    public async Task<Result<BranchDto>> CreateAsync(
        Guid ownerUserId,
        Guid pharmacyId,
        CreateBranchRequest request,
        CancellationToken ct = default)
    {
        var pharmacy = await pharmacyRepository.GetByIdAsync(pharmacyId, ct);
        if (pharmacy is null)
            return Result.Failure<BranchDto>(Error.NotFound("Pharmacy.NotFound", "Pharmacy not found."));

        if (pharmacy.OwnerUserId != ownerUserId)
            return Result.Failure<BranchDto>(Error.Forbidden("Pharmacy.Forbidden", "You do not own this pharmacy."));

        if (pharmacy.ApprovalStatus != PharmacyApprovalStatus.Approved)
            return Result.Failure<BranchDto>(Error.Validation("Pharmacy.NotApproved", "Branches can only be added to an approved pharmacy."));

        var staffResult = await identityClient.CreateBranchStaffAsync(
            new CreateBranchStaffRequest(
                request.StaffFullName,
                request.StaffEmail,
                request.StaffPhoneNumber,
                request.StaffPassword),
            ct);

        if (staffResult.IsFailure)
            return Result.Failure<BranchDto>(staffResult.Error);

        var branch = PharmacyBranch.Create(
            pharmacy.Id,
            staffResult.Value.UserId,
            request.BranchName,
            request.AddressText,
            request.Latitude,
            request.Longitude,
            request.Phone,
            request.OpenTime,
            request.CloseTime,
            request.DeliveryFee,
            request.ImageUrl);

        await branchRepository.AddAsync(branch, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(branch, pharmacy.Name, GetEgyptLocalTime()));
    }

    public async Task<Result<IReadOnlyList<BranchDto>>> GetByPharmacyAsync(
        Guid pharmacyId,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var pharmacy = await pharmacyRepository.GetByIdAsync(pharmacyId, ct);
        if (pharmacy is null)
            return Result.Failure<IReadOnlyList<BranchDto>>(Error.NotFound("Pharmacy.NotFound", "Pharmacy not found."));

        if (!isAdmin && pharmacy.OwnerUserId != callerUserId)
            return Result.Failure<IReadOnlyList<BranchDto>>(Error.Forbidden("Pharmacy.Forbidden", "You do not have access to this pharmacy."));

        var branches = await branchRepository.GetByPharmacyIdAsync(pharmacyId, ct);
        var now = GetEgyptLocalTime();

        return Result.Success<IReadOnlyList<BranchDto>>(
            branches.Select(b => Map(b, pharmacy.Name, now)).ToList());
    }

    public async Task<Result<BranchDto>> UpdateAsync(
        Guid ownerUserId,
        Guid pharmacyId,
        Guid branchId,
        UpdateBranchRequest request,
        CancellationToken ct = default)
    {
        var branch = await branchRepository.GetByIdWithPharmacyAsync(branchId, ct);
        if (branch is null || branch.PharmacyId != pharmacyId)
            return Result.Failure<BranchDto>(Error.NotFound("Branch.NotFound", "Pharmacy branch not found."));

        if (branch.Pharmacy.OwnerUserId != ownerUserId)
            return Result.Failure<BranchDto>(Error.Forbidden("Pharmacy.Forbidden", "You do not own this pharmacy."));

        branch.UpdateDetails(
            request.BranchName,
            request.AddressText,
            request.Latitude,
            request.Longitude,
            request.Phone,
            request.OpenTime,
            request.CloseTime,
            request.DeliveryFee,
            request.ImageUrl);

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(Map(branch, branch.Pharmacy.Name, GetEgyptLocalTime()));
    }

    public async Task<Result<BranchDto>> SetActiveAsync(
        Guid ownerUserId,
        Guid pharmacyId,
        Guid branchId,
        bool isActive,
        CancellationToken ct = default)
    {
        var branch = await branchRepository.GetByIdWithPharmacyAsync(branchId, ct);
        if (branch is null || branch.PharmacyId != pharmacyId)
            return Result.Failure<BranchDto>(Error.NotFound("Branch.NotFound", "Pharmacy branch not found."));

        if (branch.Pharmacy.OwnerUserId != ownerUserId)
            return Result.Failure<BranchDto>(Error.Forbidden("Pharmacy.Forbidden", "You do not own this pharmacy."));

        branch.SetActive(isActive);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(branch, branch.Pharmacy.Name, GetEgyptLocalTime()));
    }

    public async Task<Result> DeleteAsync(
        Guid ownerUserId,
        Guid pharmacyId,
        Guid branchId,
        CancellationToken ct = default)
    {
        var branch = await branchRepository.GetByIdWithPharmacyAsync(branchId, ct);
        if (branch is null || branch.PharmacyId != pharmacyId)
            return Result.Failure(Error.NotFound("Branch.NotFound", "Pharmacy branch not found."));

        if (branch.Pharmacy.OwnerUserId != ownerUserId)
            return Result.Failure(Error.Forbidden("Pharmacy.Forbidden", "You do not own this pharmacy."));

        branch.SoftDelete();
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    public async Task<Result<BranchDto>> GetMyAssignedBranchAsync(Guid staffUserId, CancellationToken ct = default)
    {
        var branch = await branchRepository.GetByAssignedStaffUserIdAsync(staffUserId, ct);
        if (branch is null)
            return Result.Failure<BranchDto>(Error.NotFound("Branch.NotFound", "Assigned pharmacy branch not found."));

        return Result.Success(Map(branch, branch.Pharmacy.Name, GetEgyptLocalTime()));
    }

    public async Task<Result<BranchDto>> SetMyBranchActiveAsync(Guid staffUserId, bool isActive, CancellationToken ct = default)
    {
        var branch = await branchRepository.GetByAssignedStaffUserIdAsync(staffUserId, ct);
        if (branch is null)
            return Result.Failure<BranchDto>(Error.NotFound("Branch.NotFound", "Assigned pharmacy branch not found."));

        branch.SetActive(isActive);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(branch, branch.Pharmacy.Name, GetEgyptLocalTime()));
    }

    public async Task<Result<PagedList<NearbyBranchDto>>> GetNearbyAsync(
        decimal latitude,
        decimal longitude,
        double radiusKm = 10,
        bool onlyOpenNow = false,
        TimeOnly? currentTime = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);
        radiusKm = Math.Clamp(radiusKm, 0.5, 200);

        var checkTime = currentTime ?? GetEgyptLocalTime();
        var candidates = await branchRepository.GetOperationalBranchesAsync(ct);

        var matches = candidates
            .Where(b => !onlyOpenNow || b.IsOpenAt(checkTime))
            .Select(b => new
            {
                Branch = b,
                DistanceKm = CalculateDistanceKm((double)latitude, (double)longitude, (double)b.Latitude, (double)b.Longitude)
            })
            .Where(x => x.DistanceKm <= radiusKm)
            .OrderBy(x => x.DistanceKm)
            .ToList();

        var totalCount = matches.Count;
        var items = matches
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => MapNearby(x.Branch, checkTime, x.DistanceKm))
            .ToList();

        return Result.Success(new PagedList<NearbyBranchDto>(items, pageNumber, pageSize, totalCount));
    }

    public async Task<Result<NearbyBranchDto>> GetPublicByIdAsync(
        Guid branchId,
        decimal? latitude = null,
        decimal? longitude = null,
        TimeOnly? currentTime = null,
        CancellationToken ct = default)
    {
        var branch = await branchRepository.GetByIdWithPharmacyAsync(branchId, ct);
        if (branch is null ||
            branch.Pharmacy.ApprovalStatus != PharmacyApprovalStatus.Approved ||
            !branch.Pharmacy.IsActive ||
            branch.ApprovalStatus != PharmacyApprovalStatus.Approved ||
            !branch.IsActive)
        {
            return Result.Failure<NearbyBranchDto>(Error.NotFound("Branch.NotFound", "Pharmacy branch not found."));
        }

        var checkTime = currentTime ?? GetEgyptLocalTime();
        var distanceKm = latitude.HasValue && longitude.HasValue
            ? CalculateDistanceKm((double)latitude.Value, (double)longitude.Value, (double)branch.Latitude, (double)branch.Longitude)
            : 0;

        return Result.Success(MapNearby(branch, checkTime, distanceKm));
    }

    private static BranchDto Map(PharmacyBranch b, string pharmacyName, TimeOnly checkTime)
    {
        var (rating, reviewsCount) = GetPrimaryRating(b);
        return new BranchDto(
            b.Id,
            b.PharmacyId,
            pharmacyName,
            b.AssignedStaffUserId,
            b.BranchName,
            b.AddressText,
            b.Latitude,
            b.Longitude,
            b.Phone,
            b.DeliveryFee,
            b.ImageUrl,
            b.OpenTime,
            b.CloseTime,
            b.Is24Hours,
            b.ApprovalStatus.ToString(),
            b.IsActive,
            b.IsOpenAt(checkTime),
            rating,
            reviewsCount,
            b.CreatedAt,
            b.UpdatedAt);
    }

    private static NearbyBranchDto MapNearby(PharmacyBranch b, TimeOnly checkTime, double distanceKm)
    {
        var (rating, reviewsCount) = GetPrimaryRating(b);
        var roundedKm = Math.Round(distanceKm, 2);
        var estimatedMinutes = Math.Max(5, (int)Math.Ceiling((distanceKm / 25.0) * 60.0) + 3);

        return new NearbyBranchDto(
            b.Id,
            b.PharmacyId,
            b.Pharmacy.Name,
            b.BranchName,
            b.AddressText,
            b.Latitude,
            b.Longitude,
            b.Phone,
            b.DeliveryFee,
            b.ImageUrl,
            b.OpenTime,
            b.CloseTime,
            b.Is24Hours,
            b.IsOpenAt(checkTime),
            rating,
            reviewsCount,
            roundedKm,
            estimatedMinutes);
    }

    private static (decimal? Rating, int ReviewsCount) GetPrimaryRating(PharmacyBranch branch)
    {
        var listing = branch.ExternalListings
            .OrderByDescending(l => l.ExternalReviewCount)
            .ThenByDescending(l => l.LastSyncedAt ?? l.UpdatedAt)
            .FirstOrDefault();

        return listing is null
            ? (null, 0)
            : (listing.ExternalRating, listing.ExternalReviewCount);
    }

    private static TimeOnly GetEgyptLocalTime()
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
            return TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
                return TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeOnly.FromDateTime(DateTime.UtcNow.AddHours(2));
            }
        }
    }

    private static double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusKm = 6371.0;
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return earthRadiusKm * c;
    }

    private static double ToRadians(double degrees) => degrees * (Math.PI / 180.0);
}
