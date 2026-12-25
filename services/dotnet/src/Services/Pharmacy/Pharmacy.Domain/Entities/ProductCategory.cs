using Dawiny.BuildingBlocks.Common;

namespace Pharmacy.Domain.Entities;

public class ProductCategory : BaseEntity, ISoftDeletable
{
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string? ImageUrl { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public ICollection<StoreProduct> Products { get; private set; } = new List<StoreProduct>();

    private ProductCategory() { }

    public static ProductCategory Create(string nameEn, string nameAr, string slug, string? imageUrl = null)
    {
        return new ProductCategory
        {
            NameEn = nameEn.Trim(),
            NameAr = nameAr.Trim(),
            Slug = slug.Trim().ToLowerInvariant(),
            ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim(),
            IsActive = true
        };
    }

    public void Update(string nameEn, string nameAr, string slug, string? imageUrl)
    {
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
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
