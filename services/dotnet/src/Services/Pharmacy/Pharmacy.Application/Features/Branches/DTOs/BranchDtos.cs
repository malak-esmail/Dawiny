namespace Pharmacy.Application.Features.Branches.DTOs;

public sealed record CreateBranchRequest(
    string BranchName,
    string AddressText,
    decimal Latitude,
    decimal Longitude,
    string Phone,
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    string StaffFullName,
    string StaffEmail,
    string? StaffPhoneNumber,
    string StaffPassword);

public sealed record UpdateBranchRequest(
    string BranchName,
    string AddressText,
    decimal Latitude,
    decimal Longitude,
    string Phone,
    TimeOnly OpenTime,
    TimeOnly CloseTime);

public sealed record BranchDto(
    Guid Id,
    Guid PharmacyId,
    string PharmacyName,
    Guid AssignedStaffUserId,
    string BranchName,
    string AddressText,
    decimal Latitude,
    decimal Longitude,
    string Phone,
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    bool Is24Hours,
    string ApprovalStatus,
    bool IsActive,
    bool IsOpenNow,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record NearbyBranchDto(
    Guid Id,
    Guid PharmacyId,
    string PharmacyName,
    string BranchName,
    string AddressText,
    decimal Latitude,
    decimal Longitude,
    string Phone,
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    bool Is24Hours,
    bool IsOpenNow,
    double DistanceKm);
