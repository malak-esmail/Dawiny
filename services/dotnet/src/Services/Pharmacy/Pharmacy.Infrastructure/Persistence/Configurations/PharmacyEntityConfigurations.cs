using Dawiny.BuildingBlocks.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain.Entities;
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
