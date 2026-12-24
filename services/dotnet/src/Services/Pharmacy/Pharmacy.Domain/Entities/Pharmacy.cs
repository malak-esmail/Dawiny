using Dawiny.BuildingBlocks.Common;
using Pharmacy.Domain.Enums;

namespace Pharmacy.Domain.Entities;

public class Pharmacy : BaseEntity, ISoftDeletable
{
    public Guid OwnerUserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string CommercialRegisterNo { get; private set; } = string.Empty;
    public string LicenseDocumentKey { get; private set; } = string.Empty;
    public PharmacyApprovalStatus ApprovalStatus { get; private set; } = PharmacyApprovalStatus.Pending;
    public Guid? ReviewedByUserId { get; private set; }
    public string? RejectionReason { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public ICollection<PharmacyBranch> Branches { get; private set; } = new List<PharmacyBranch>();

    private Pharmacy() { }

    public static Pharmacy Create(
        Guid ownerUserId,
        string name,
        string commercialRegisterNo,
        string licenseDocumentKey)
    {
        return new Pharmacy
        {
            OwnerUserId = ownerUserId,
            Name = name.Trim(),
            CommercialRegisterNo = commercialRegisterNo.Trim(),
            LicenseDocumentKey = licenseDocumentKey.Trim(),
            ApprovalStatus = PharmacyApprovalStatus.Pending,
            IsActive = true
        };
    }

    public void UpdateDetails(string name, string commercialRegisterNo, string licenseDocumentKey)
    {
        Name = name.Trim();
        CommercialRegisterNo = commercialRegisterNo.Trim();
        LicenseDocumentKey = licenseDocumentKey.Trim();
        Touch();
    }

    public void Approve(Guid adminUserId)
    {
        ApprovalStatus = PharmacyApprovalStatus.Approved;
        ReviewedByUserId = adminUserId;
        RejectionReason = null;
        Touch();
    }

    public void Reject(Guid adminUserId, string reason)
    {
        ApprovalStatus = PharmacyApprovalStatus.Rejected;
        ReviewedByUserId = adminUserId;
        RejectionReason = reason.Trim();
        Touch();
    }

    public void Suspend(Guid adminUserId, string reason)
    {
        ApprovalStatus = PharmacyApprovalStatus.Suspended;
        ReviewedByUserId = adminUserId;
        RejectionReason = reason.Trim();
        Touch();
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        Touch();
    }

    public void SoftDelete()
    {
        if (IsDeleted)
            return;

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        IsActive = false;
        Touch();
    }
}
