using Dawiny.BuildingBlocks.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain.Entities;
using Pharmacy.Domain.Enums;
using PharmacyEntity = Pharmacy.Domain.Entities.Pharmacy;

namespace Pharmacy.Infrastructure.Persistence.Configurations;

public sealed class PharmacyConfiguration : IEntityTypeConfiguration<PharmacyEntity>
{
    public void Configure(EntityTypeBuilder<PharmacyEntity> builder)
    {
        builder.ToTable("pharmacies");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OwnerUserId).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.CommercialRegisterNo).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LicenseDocumentKey).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ApprovalStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(x => x.RejectionReason).HasColumnType("text");

        builder.HasQueryFilter(x => !x.IsDeleted);

        builder.HasIndex(x => x.OwnerUserId);
        builder.HasIndex(x => x.ApprovalStatus);
        builder.HasIndex(x => x.CommercialRegisterNo)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");
    }
}

public sealed class PharmacyBranchConfiguration : IEntityTypeConfiguration<PharmacyBranch>
{
    public void Configure(EntityTypeBuilder<PharmacyBranch> builder)
    {
        builder.ToTable("pharmacy_branches");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.BranchName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.AddressText).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Latitude).HasPrecision(9, 6).IsRequired();
        builder.Property(x => x.Longitude).HasPrecision(9, 6).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        builder.Property(x => x.DeliveryFee).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.ImageUrl).HasColumnType("text");
        builder.Property(x => x.OpenTime).IsRequired();
        builder.Property(x => x.CloseTime).IsRequired();
        builder.Property(x => x.ApprovalStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.HasQueryFilter(x => !x.IsDeleted && !x.Pharmacy.IsDeleted);

        builder.HasIndex(x => x.PharmacyId);
        builder.HasIndex(x => x.AssignedStaffUserId)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.HasOne(x => x.Pharmacy)
            .WithMany(p => p.Branches)
            .HasForeignKey(x => x.PharmacyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserEmail).HasMaxLength(256);
        builder.Property(x => x.EntityName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityId).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Action).HasMaxLength(30).IsRequired();
        builder.Property(x => x.IpAddress).HasMaxLength(64);

        builder.HasIndex(x => new { x.EntityName, x.EntityId });
        builder.HasIndex(x => new { x.UserId, x.Timestamp });
    }
}

public sealed class ProductCategoryConfiguration : IEntityTypeConfiguration<ProductCategory>
{
    private static readonly DateTime SeedTimestamp = new(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<ProductCategory> builder)
    {
        builder.ToTable("product_categories");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.NameEn).HasMaxLength(150).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ImageUrl).HasColumnType("text");

        builder.HasQueryFilter(x => !x.IsDeleted);

        builder.HasIndex(x => x.Slug)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.HasData(
            Seed(Guid.Parse("00000000-0000-0000-0000-000000000101"), "Medicines", "الأدوية", "medicines"),
            Seed(Guid.Parse("00000000-0000-0000-0000-000000000102"), "Vitamins & Supplements", "فيتامينات ومكملات", "vitamins-supplements"),
            Seed(Guid.Parse("00000000-0000-0000-0000-000000000103"), "Pain Relief", "مسكنات", "pain-relief"),
            Seed(Guid.Parse("00000000-0000-0000-0000-000000000104"), "First Aid", "إسعافات أولية", "first-aid"),
            Seed(Guid.Parse("00000000-0000-0000-0000-000000000105"), "Skin Care", "العناية بالبشرة", "skin-care"),
            Seed(Guid.Parse("00000000-0000-0000-0000-000000000106"), "Oral & Dental Care", "العناية بالأسنان والفم", "oral-care"),
            Seed(Guid.Parse("00000000-0000-0000-0000-000000000107"), "Baby & Mother Care", "العناية بالأم والطفل", "baby-mother-care"),
            Seed(Guid.Parse("00000000-0000-0000-0000-000000000108"), "Medical Devices", "أجهزة ومستلزمات طبية", "medical-devices"),
            Seed(Guid.Parse("00000000-0000-0000-0000-000000000109"), "Other", "أخرى", "other"));
    }

    private static object Seed(Guid id, string nameEn, string nameAr, string slug) => new
    {
        Id = id,
        NameEn = nameEn,
        NameAr = nameAr,
        Slug = slug,
        ImageUrl = (string?)null,
        IsActive = true,
        IsDeleted = false,
        DeletedAt = (DateTime?)null,
        CreatedAt = SeedTimestamp,
        UpdatedAt = SeedTimestamp
    };
}

public sealed class StoreProductConfiguration : IEntityTypeConfiguration<StoreProduct>
{
    public void Configure(EntityTypeBuilder<StoreProduct> builder)
    {
        builder.ToTable("store_products");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        builder.Property(x => x.DescriptionEn).HasMaxLength(500);
        builder.Property(x => x.DescriptionAr).HasMaxLength(500);
        builder.Property(x => x.BrandName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ProductType)
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired();
        builder.Property(x => x.Barcode).HasMaxLength(100);
        builder.Property(x => x.DefaultPrice).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Rating).HasPrecision(3, 2).IsRequired();
        builder.Property(x => x.ImageUrl).HasColumnType("text");

        builder.HasQueryFilter(x => !x.IsDeleted && !x.Category.IsDeleted);

        builder.HasIndex(x => x.CategoryId);
        builder.HasIndex(x => x.CoreCatalogItemId);
        builder.HasIndex(x => new { x.IsFeatured, x.DisplayRank });
        builder.HasIndex(x => x.Barcode)
            .IsUnique()
            .HasFilter("\"Barcode\" IS NOT NULL AND \"IsDeleted\" = FALSE");

        builder.HasOne(x => x.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BranchExternalListingConfiguration : IEntityTypeConfiguration<BranchExternalListing>
{
    public void Configure(EntityTypeBuilder<BranchExternalListing> builder)
    {
        builder.ToTable("branch_external_listings");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Provider).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ExternalPlaceId).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ExternalUrl).HasColumnType("text");
        builder.Property(x => x.ExternalRating).HasPrecision(3, 2);

        builder.HasQueryFilter(x => !x.IsDeleted && !x.Branch.IsDeleted);

        builder.HasIndex(x => x.BranchId);
        builder.HasIndex(x => new { x.BranchId, x.Provider })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.HasOne(x => x.Branch)
            .WithMany(b => b.ExternalListings)
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class BranchInventoryConfiguration : IEntityTypeConfiguration<BranchInventory>
{
    public void Configure(EntityTypeBuilder<BranchInventory> builder)
    {
        builder.ToTable("branch_inventories");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProductNameSnapshot).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Price).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.StockQuantity).IsRequired();
        builder.Property(x => x.ReservedQuantity).IsRequired();
        builder.Property(x => x.IsAvailable).IsRequired();

        builder.HasQueryFilter(x => !x.IsDeleted && !x.Branch.IsDeleted && !x.Product.IsDeleted);

        builder.HasIndex(x => x.BranchId);
        builder.HasIndex(x => x.ProductId);
        builder.HasIndex(x => new { x.BranchId, x.ProductId })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.HasOne(x => x.Branch)
            .WithMany(b => b.Inventories)
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InventoryLogConfiguration : IEntityTypeConfiguration<InventoryLog>
{
    public void Configure(EntityTypeBuilder<InventoryLog> builder)
    {
        builder.ToTable("inventory_logs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ChangeQuantity).IsRequired();
        builder.Property(x => x.StockAfter).IsRequired();
        builder.Property(x => x.ChangeType)
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired();
        builder.Property(x => x.Source)
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired();

        builder.HasQueryFilter(x => !x.Inventory.IsDeleted && !x.Inventory.Branch.IsDeleted && !x.Inventory.Product.IsDeleted);

        builder.HasIndex(x => x.InventoryId);
        builder.HasIndex(x => new { x.InventoryId, x.CreatedAt });
        builder.HasIndex(x => x.OrderId);
        builder.HasIndex(x => x.ChangeType);

        builder.HasOne(x => x.Inventory)
            .WithMany(i => i.Logs)
            .HasForeignKey(x => x.InventoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
