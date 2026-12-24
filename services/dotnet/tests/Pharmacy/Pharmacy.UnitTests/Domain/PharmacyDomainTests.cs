using FluentAssertions;
using Pharmacy.Domain.Entities;
using Pharmacy.Domain.Enums;
using Xunit;
using PharmacyEntity = Pharmacy.Domain.Entities.Pharmacy;

namespace Pharmacy.UnitTests.Domain;

public sealed class PharmacyDomainTests
{
    [Fact]
    public void PharmacyCreate_ShouldStartPendingAndActive()
    {
        var ownerId = Guid.NewGuid();
        var pharmacy = PharmacyEntity.Create(ownerId, "El Ezaby", "CR-1001", "licenses/ezaby.pdf");

        pharmacy.OwnerUserId.Should().Be(ownerId);
        pharmacy.ApprovalStatus.Should().Be(PharmacyApprovalStatus.Pending);
        pharmacy.IsActive.Should().BeTrue();
        pharmacy.IsDeleted.Should().BeFalse();
        pharmacy.ReviewedByUserId.Should().BeNull();
    }

    [Fact]
    public void PharmacyReviewTransitions_ShouldSetReviewerAndReason()
    {
        var pharmacy = PharmacyEntity.Create(Guid.NewGuid(), "Seif", "CR-1002", "licenses/seif.pdf");
        var adminId = Guid.NewGuid();

        pharmacy.Reject(adminId, "Missing stamp");
        pharmacy.ApprovalStatus.Should().Be(PharmacyApprovalStatus.Rejected);
        pharmacy.ReviewedByUserId.Should().Be(adminId);
        pharmacy.RejectionReason.Should().Be("Missing stamp");

        pharmacy.Approve(adminId);
        pharmacy.ApprovalStatus.Should().Be(PharmacyApprovalStatus.Approved);
        pharmacy.RejectionReason.Should().BeNull();

        pharmacy.Suspend(adminId, "License expired");
        pharmacy.ApprovalStatus.Should().Be(PharmacyApprovalStatus.Suspended);
        pharmacy.RejectionReason.Should().Be("License expired");
    }

    [Fact]
    public void BranchIsOpenAt_ShouldHandleDaytime_CrossMidnight_And_24Hours()
    {
        var pharmacyId = Guid.NewGuid();
        var staffId = Guid.NewGuid();

        var daytime = PharmacyBranch.Create(
            pharmacyId, staffId, "Day", "Addr", 30.0m, 31.0m, "01000000000",
            new TimeOnly(9, 0), new TimeOnly(23, 0));
        daytime.Is24Hours.Should().BeFalse();
        daytime.IsOpenAt(new TimeOnly(12, 0)).Should().BeTrue();
        daytime.IsOpenAt(new TimeOnly(8, 59)).Should().BeFalse();
        daytime.IsOpenAt(new TimeOnly(23, 0)).Should().BeFalse();

        var crossMidnight = PharmacyBranch.Create(
            pharmacyId, Guid.NewGuid(), "Night", "Addr", 30.0m, 31.0m, "01000000001",
            new TimeOnly(10, 0), new TimeOnly(2, 0));
        crossMidnight.Is24Hours.Should().BeFalse();
        crossMidnight.IsOpenAt(new TimeOnly(23, 30)).Should().BeTrue();
        crossMidnight.IsOpenAt(new TimeOnly(1, 30)).Should().BeTrue();
        crossMidnight.IsOpenAt(new TimeOnly(2, 0)).Should().BeFalse();
        crossMidnight.IsOpenAt(new TimeOnly(9, 0)).Should().BeFalse();

        var open24 = PharmacyBranch.Create(
            pharmacyId, Guid.NewGuid(), "24/7", "Addr", 30.0m, 31.0m, "01000000002",
            new TimeOnly(0, 0), new TimeOnly(0, 0));
        open24.Is24Hours.Should().BeTrue();
        open24.IsOpenAt(new TimeOnly(3, 15)).Should().BeTrue();
        open24.IsOpenAt(new TimeOnly(23, 59)).Should().BeTrue();
    }

    [Fact]
    public void SoftDelete_ShouldMarkDeletedAndDeactivate()
    {
        var pharmacy = PharmacyEntity.Create(Guid.NewGuid(), "Roshdy", "CR-1003", "licenses/roshdy.pdf");

        pharmacy.SoftDelete();

        pharmacy.IsDeleted.Should().BeTrue();
        pharmacy.DeletedAt.Should().NotBeNull();
        pharmacy.IsActive.Should().BeFalse();
    }
}
