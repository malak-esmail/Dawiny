using Pharmacy.Domain.Enums;

namespace Pharmacy.Application.Features.Pharmacies.DTOs;

public sealed record RegisterPharmacyRequest(
    string Name,
    string CommercialRegisterNo,
    string LicenseDocumentKey);

public sealed record UpdatePharmacyRequest(
    string Name,
    string CommercialRegisterNo,
    string LicenseDocumentKey);

public sealed record SetActiveStatusRequest(bool IsActive);

public sealed record ReviewPharmacyRequest(
    PharmacyApprovalStatus Decision,
    string? Reason);

public sealed record PharmacyDto(
    Guid Id,
    Guid OwnerUserId,
    string Name,
    string CommercialRegisterNo,
    string LicenseDocumentKey,
    string ApprovalStatus,
    Guid? ReviewedByUserId,
    string? RejectionReason,
    bool IsActive,
    int BranchesCount,
    DateTime CreatedAt,
    DateTime UpdatedAt);
