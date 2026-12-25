using Dawiny.BuildingBlocks.Common;

namespace Pharmacy.Domain.Entities;

public class BranchExternalListing : BaseEntity, ISoftDeletable
{
    public Guid BranchId { get; private set; }
    public string Provider { get; private set; } = string.Empty;
    public string ExternalPlaceId { get; private set; } = string.Empty;
    public string? ExternalUrl { get; private set; }
    public decimal? ExternalRating { get; private set; }
    public int ExternalReviewCount { get; private set; }
    public DateTime? LastSyncedAt { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public PharmacyBranch Branch { get; private set; } = null!;

    private BranchExternalListing() { }

    public static BranchExternalListing Create(
        Guid branchId,
        string provider,
        string externalPlaceId,
        string? externalUrl,
        decimal? externalRating,
        int externalReviewCount,
        DateTime? lastSyncedAt = null)
    {
        return new BranchExternalListing
        {
            BranchId = branchId,
            Provider = provider.Trim(),
            ExternalPlaceId = externalPlaceId.Trim(),
            ExternalUrl = string.IsNullOrWhiteSpace(externalUrl) ? null : externalUrl.Trim(),
            ExternalRating = externalRating.HasValue ? decimal.Clamp(decimal.Round(externalRating.Value, 2), 0m, 5m) : null,
            ExternalReviewCount = Math.Max(0, externalReviewCount),
            LastSyncedAt = lastSyncedAt
        };
    }

    public void UpdateSyncData(
        string externalPlaceId,
        string? externalUrl,
        decimal? externalRating,
        int externalReviewCount,
        DateTime? syncedAt = null)
    {
        ExternalPlaceId = externalPlaceId.Trim();
        ExternalUrl = string.IsNullOrWhiteSpace(externalUrl) ? null : externalUrl.Trim();
        ExternalRating = externalRating.HasValue ? decimal.Clamp(decimal.Round(externalRating.Value, 2), 0m, 5m) : null;
        ExternalReviewCount = Math.Max(0, externalReviewCount);
        LastSyncedAt = syncedAt ?? DateTime.UtcNow;
        Touch();
    }

    public void SoftDelete()
    {
        if (IsDeleted)
            return;

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        Touch();
    }
}
