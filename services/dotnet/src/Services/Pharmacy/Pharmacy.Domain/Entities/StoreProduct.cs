using Dawiny.BuildingBlocks.Common;
using Pharmacy.Domain.Enums;

namespace Pharmacy.Domain.Entities;

public class StoreProduct : BaseEntity, ISoftDeletable
{
    public Guid CategoryId { get; private set; }
    public Guid? CoreCatalogItemId { get; private set; }
    public string NameEn { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string? DescriptionEn { get; private set; }
    public string? DescriptionAr { get; private set; }
    public string BrandName { get; private set; } = string.Empty;
    public ProductType ProductType { get; private set; } = ProductType.OtcMedicine;
    public string? Barcode { get; private set; }
    public decimal DefaultPrice { get; private set; }
    public decimal Rating { get; private set; }
    public int ReviewsCount { get; private set; }
    public string? ImageUrl { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsFeatured { get; private set; }
    public int DisplayRank { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public ProductCategory Category { get; private set; } = null!;

    private StoreProduct() { }

    public static StoreProduct Create(
        Guid categoryId,
        Guid? coreCatalogItemId,
        string nameEn,
        string nameAr,
        string? descriptionEn,
        string? descriptionAr,
        string brandName,
        ProductType productType,
        string? barcode,
        decimal defaultPrice,
        decimal rating,
        int reviewsCount,
        string? imageUrl,
        bool isFeatured,
        int displayRank)
    {
        return new StoreProduct
        {
            CategoryId = categoryId,
            CoreCatalogItemId = coreCatalogItemId,
            NameEn = nameEn.Trim(),
            NameAr = nameAr.Trim(),
            DescriptionEn = string.IsNullOrWhiteSpace(descriptionEn) ? null : descriptionEn.Trim(),
            DescriptionAr = string.IsNullOrWhiteSpace(descriptionAr) ? null : descriptionAr.Trim(),
            BrandName = brandName.Trim(),
            ProductType = productType,
            Barcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim(),
            DefaultPrice = decimal.Round(defaultPrice, 2),
            Rating = decimal.Clamp(rating, 0m, 5m),
            ReviewsCount = Math.Max(0, reviewsCount),
            ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim(),
            IsActive = true,
            IsFeatured = isFeatured,
            DisplayRank = displayRank
        };
    }

    public void Update(
        Guid categoryId,
        Guid? coreCatalogItemId,
        string nameEn,
        string nameAr,
        string? descriptionEn,
        string? descriptionAr,
        string brandName,
        ProductType productType,
        string? barcode,
        decimal defaultPrice,
        decimal rating,
        int reviewsCount,
        string? imageUrl,
        bool isFeatured,
        int displayRank)
    {
        CategoryId = categoryId;
        CoreCatalogItemId = coreCatalogItemId;
        NameEn = nameEn.Trim();
        NameAr = nameAr.Trim();
        DescriptionEn = string.IsNullOrWhiteSpace(descriptionEn) ? null : descriptionEn.Trim();
        DescriptionAr = string.IsNullOrWhiteSpace(descriptionAr) ? null : descriptionAr.Trim();
        BrandName = brandName.Trim();
        ProductType = productType;
        Barcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();
        DefaultPrice = decimal.Round(defaultPrice, 2);
        Rating = decimal.Clamp(rating, 0m, 5m);
        ReviewsCount = Math.Max(0, reviewsCount);
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        IsFeatured = isFeatured;
        DisplayRank = displayRank;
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
