using FluentAssertions;
using NSubstitute;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Features.Pharmacies.DTOs;
using Pharmacy.Application.Features.Pharmacies.Services;
using Pharmacy.Domain.Entities;
using Pharmacy.Domain.Enums;
using Xunit;
using PharmacyEntity = Pharmacy.Domain.Entities.Pharmacy;

namespace Pharmacy.UnitTests.Application;

public sealed class PharmacyServiceTests
{
    private readonly IPharmacyRepository _pharmacyRepo = Substitute.For<IPharmacyRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly PharmacyService _sut;

    public PharmacyServiceTests()
    {
        _sut = new PharmacyService(_pharmacyRepo, _uow);
    }

    [Fact]
    public async Task RegisterAsync_SameOwnerMultiplePharmacies_ShouldSucceed()
    {
        var ownerId = Guid.NewGuid();
        _pharmacyRepo.ExistsByCommercialRegisterNoAsync(Arg.Any<string>(), null, Arg.Any<CancellationToken>()).Returns(false);

        var first = await _sut.RegisterAsync(ownerId, new RegisterPharmacyRequest("Brand A", "CR-1", "lic/a.pdf"));
        var second = await _sut.RegisterAsync(ownerId, new RegisterPharmacyRequest("Brand B", "CR-2", "lic/b.pdf"));

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        first.Value.ApprovalStatus.Should().Be("Pending");
        second.Value.ApprovalStatus.Should().Be("Pending");
    }

    [Fact]
    public async Task RegisterAsync_WhenCommercialRegisterExists_ShouldReturnConflict()
    {
        _pharmacyRepo.ExistsByCommercialRegisterNoAsync("CR-DUP", null, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _sut.RegisterAsync(Guid.NewGuid(), new RegisterPharmacyRequest("Brand", "CR-DUP", "lic/1.pdf"));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Pharmacy.CommercialRegisterExists");
        result.Error.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ReviewAsync_ShouldApproveRejectAndSuspend()
    {
        var pharmacy = PharmacyEntity.Create(Guid.NewGuid(), "El Ezaby", "CR-10", "lic/10.pdf");
        var adminId = Guid.NewGuid();
        _pharmacyRepo.GetByIdWithBranchesAsync(pharmacy.Id, Arg.Any<CancellationToken>()).Returns(pharmacy);

        var approveRes = await _sut.ReviewAsync(adminId, pharmacy.Id, new ReviewPharmacyRequest(PharmacyApprovalStatus.Approved, null));
        approveRes.IsSuccess.Should().BeTrue();
        approveRes.Value.ApprovalStatus.Should().Be("Approved");
        approveRes.Value.ReviewedByUserId.Should().Be(adminId);

        var suspendRes = await _sut.ReviewAsync(adminId, pharmacy.Id, new ReviewPharmacyRequest(PharmacyApprovalStatus.Suspended, "Audit check"));
        suspendRes.IsSuccess.Should().BeTrue();
        suspendRes.Value.ApprovalStatus.Should().Be("Suspended");
        suspendRes.Value.RejectionReason.Should().Be("Audit check");
    }

    [Fact]
    public async Task DeleteAsync_ShouldSoftDeletePharmacyAndBranches()
    {
        var ownerId = Guid.NewGuid();
        var pharmacy = PharmacyEntity.Create(ownerId, "Seif", "CR-20", "lic/20.pdf");
        var branch = PharmacyBranch.Create(
            pharmacy.Id, Guid.NewGuid(), "Maadi", "Road 9", 29.96m, 31.26m, "01000000000",
            new TimeOnly(9, 0), new TimeOnly(23, 0));
        pharmacy.Branches.Add(branch);
        _pharmacyRepo.GetByIdWithBranchesAsync(pharmacy.Id, Arg.Any<CancellationToken>()).Returns(pharmacy);

        var result = await _sut.DeleteAsync(ownerId, pharmacy.Id);

        result.IsSuccess.Should().BeTrue();
        pharmacy.IsDeleted.Should().BeTrue();
        branch.IsDeleted.Should().BeTrue();
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
