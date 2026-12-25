using Dawiny.BuildingBlocks.Common;
using Pharmacy.Domain.Enums;

namespace Pharmacy.Domain.Entities;

public class PharmacyBranch : BaseEntity, ISoftDeletable
{
    public Guid PharmacyId { get; private set; }
    public Guid AssignedStaffUserId { get; private set; }
    public string BranchName { get; private set; } = string.Empty;
    public string AddressText { get; private set; } = string.Empty;
    public decimal Latitude { get; private set; }
    public decimal Longitude { get; private set; }
    public string Phone { get; private set; } = string.Empty;
    public decimal DeliveryFee { get; private set; }
    public string? ImageUrl { get; private set; }
    public TimeOnly OpenTime { get; private set; }
    public TimeOnly CloseTime { get; private set; }
    public PharmacyApprovalStatus ApprovalStatus { get; private set; } = PharmacyApprovalStatus.Approved;
    public bool IsActive { get; private set; } = true;
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public Pharmacy Pharmacy { get; private set; } = null!;
    public ICollection<BranchExternalListing> ExternalListings { get; private set; } = new List<BranchExternalListing>();
    public ICollection<BranchInventory> Inventories { get; private set; } = new List<BranchInventory>();

    public bool Is24Hours => OpenTime == CloseTime;

    private PharmacyBranch() { }

    public static PharmacyBranch Create(
        Guid pharmacyId,
        Guid assignedStaffUserId,
        string branchName,
        string addressText,
        decimal latitude,
        decimal longitude,
        string phone,
        TimeOnly openTime,
        TimeOnly closeTime,
        decimal deliveryFee = 0m,
        string? imageUrl = null)
    {
        return new PharmacyBranch
        {
            PharmacyId = pharmacyId,
            AssignedStaffUserId = assignedStaffUserId,
            BranchName = branchName.Trim(),
            AddressText = addressText.Trim(),
            Latitude = latitude,
            Longitude = longitude,
            Phone = phone.Trim(),
            DeliveryFee = decimal.Round(Math.Max(0m, deliveryFee), 2),
            ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim(),
            OpenTime = openTime,
            CloseTime = closeTime,
            ApprovalStatus = PharmacyApprovalStatus.Approved,
            IsActive = true
        };
    }

    public void UpdateDetails(
        string branchName,
        string addressText,
        decimal latitude,
        decimal longitude,
        string phone,
        TimeOnly openTime,
        TimeOnly closeTime,
        decimal deliveryFee = 0m,
        string? imageUrl = null)
    {
        BranchName = branchName.Trim();
        AddressText = addressText.Trim();
        Latitude = latitude;
        Longitude = longitude;
        Phone = phone.Trim();
        DeliveryFee = decimal.Round(Math.Max(0m, deliveryFee), 2);
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        OpenTime = openTime;
        CloseTime = closeTime;
        Touch();
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        Touch();
    }

    public void SetApprovalStatus(PharmacyApprovalStatus status)
    {
        ApprovalStatus = status;
        Touch();
    }

    public bool IsOpenAt(TimeOnly time)
    {
        if (Is24Hours)
            return true;

        if (CloseTime > OpenTime)
            return time >= OpenTime && time < CloseTime;

        // Crosses midnight (e.g. 10:00 -> 02:00)
        return time >= OpenTime || time < CloseTime;
    }

    public bool IsOperationalAt(TimeOnly time)
    {
        return Pharmacy is not null &&
               !Pharmacy.IsDeleted &&
               Pharmacy.IsActive &&
               Pharmacy.ApprovalStatus == PharmacyApprovalStatus.Approved &&
               !IsDeleted &&
               IsActive &&
               ApprovalStatus == PharmacyApprovalStatus.Approved &&
               IsOpenAt(time);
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
