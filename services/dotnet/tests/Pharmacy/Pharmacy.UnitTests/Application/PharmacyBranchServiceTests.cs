using Dawiny.BuildingBlocks.Results;
using FluentAssertions;
using NSubstitute;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Features.Branches.DTOs;
using Pharmacy.Application.Features.Branches.Services;
using Pharmacy.Domain.Entities;
using Xunit;
using PharmacyEntity = Pharmacy.Domain.Entities.Pharmacy;

namespace Pharmacy.UnitTests.Application;

public sealed class PharmacyBranchServiceTests
{
    private readonly IPharmacyRepository _pharmacyRepo = Substitute.For<IPharmacyRepository>();
    private readonly IPharmacyBranchRepository _branchRepo = Substitute.For<IPharmacyBranchRepository>();
    private readonly IIdentityServiceClient _identityClient = Substitute.For<IIdentityServiceClient>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly PharmacyBranchService _sut;

    public PharmacyBranchServiceTests()
    {
        _sut = new PharmacyBranchService(_pharmacyRepo, _branchRepo, _identityClient, _uow);
    }

    [Fact]
    public async Task CreateAsync_WhenPharmacyIsPending_ShouldFailAndNotCallIdentity()
    {
        var ownerId = Guid.NewGuid();
        var pharmacy = PharmacyEntity.Create(ownerId, "Pending Brand", "CR-1", "lic/1.pdf");
        _pharmacyRepo.GetByIdAsync(pharmacy.Id, Arg.Any<CancellationToken>()).Returns(pharmacy);

        var req = new CreateBranchRequest(
            "Branch 1", "Addr", 30.0m, 31.2m, "01000000000",
            new TimeOnly(9, 0), new TimeOnly(23, 0),
            "Staff", "staff@pharmacy.com", null, "Password@123");

        var result = await _sut.CreateAsync(ownerId, pharmacy.Id, req);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Pharmacy.NotApproved");
        await _identityClient.DidNotReceive().CreateBranchStaffAsync(Arg.Any<CreateBranchStaffRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WhenPharmacyApproved_ShouldCreateStaffAndAutoApproveBranch()
    {
        var ownerId = Guid.NewGuid();
        var pharmacy = PharmacyEntity.Create(ownerId, "Approved Brand", "CR-2", "lic/2.pdf");
        pharmacy.Approve(Guid.NewGuid());
        _pharmacyRepo.GetByIdAsync(pharmacy.Id, Arg.Any<CancellationToken>()).Returns(pharmacy);

        var staffId = Guid.NewGuid();
        _identityClient.CreateBranchStaffAsync(Arg.Any<CreateBranchStaffRequest>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(new CreatedBranchStaffDto(staffId, "Staff", "staff@pharmacy.com", null, "PharmacyStaff")));

        var req = new CreateBranchRequest(
            "Maadi Branch", "Road 9", 29.96m, 31.26m, "01000000000",
            new TimeOnly(0, 0), new TimeOnly(0, 0),
            "Staff", "staff@pharmacy.com", null, "Password@123");

        var result = await _sut.CreateAsync(ownerId, pharmacy.Id, req);

        result.IsSuccess.Should().BeTrue();
        result.Value.AssignedStaffUserId.Should().Be(staffId);
        result.Value.ApprovalStatus.Should().Be("Approved");
        result.Value.Is24Hours.Should().BeTrue();
        await _branchRepo.Received(1).AddAsync(Arg.Any<PharmacyBranch>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WhenIdentityRejectsEmail_ShouldFailWithoutCreatingBranch()
    {
        var ownerId = Guid.NewGuid();
        var pharmacy = PharmacyEntity.Create(ownerId, "Approved Brand", "CR-3", "lic/3.pdf");
        pharmacy.Approve(Guid.NewGuid());
        _pharmacyRepo.GetByIdAsync(pharmacy.Id, Arg.Any<CancellationToken>()).Returns(pharmacy);
        _identityClient.CreateBranchStaffAsync(Arg.Any<CreateBranchStaffRequest>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<CreatedBranchStaffDto>(Error.Conflict("Auth.EmailExists", "Email is already registered.")));

        var req = new CreateBranchRequest(
            "Branch", "Addr", 30.0m, 31.2m, "01000000000",
            new TimeOnly(9, 0), new TimeOnly(23, 0),
            "Staff", "dup@pharmacy.com", null, "Password@123");

        var result = await _sut.CreateAsync(ownerId, pharmacy.Id, req);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Auth.EmailExists");
        await _branchRepo.DidNotReceive().AddAsync(Arg.Any<PharmacyBranch>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetNearbyAsync_ShouldOrderClosestFirstAndRespectOpenNowFilter()
    {
        var pharmacy = PharmacyEntity.Create(Guid.NewGuid(), "Chain", "CR-4", "lic/4.pdf");
        pharmacy.Approve(Guid.NewGuid());

        var nearClosed = CreateBranchWithPharmacy(pharmacy, "Near Closed", 30.0444m, 31.2357m, new TimeOnly(9, 0), new TimeOnly(22, 0));
        var farNightOpen = CreateBranchWithPharmacy(pharmacy, "Night Open", 30.0600m, 31.2500m, new TimeOnly(10, 0), new TimeOnly(2, 0));
        var closer24h = CreateBranchWithPharmacy(pharmacy, "Closer 24h", 30.0500m, 31.2400m, new TimeOnly(0, 0), new TimeOnly(0, 0));

        _branchRepo.GetOperationalBranchesAsync(Arg.Any<CancellationToken>())
            .Returns(new[] { farNightOpen, nearClosed, closer24h });

        var allRes = await _sut.GetNearbyAsync(30.0444m, 31.2357m, radiusKm: 10, onlyOpenNow: false, currentTime: new TimeOnly(1, 0));
        allRes.IsSuccess.Should().BeTrue();
        allRes.Value.Items.Select(x => x.BranchName).Should().ContainInOrder("Near Closed", "Closer 24h", "Night Open");

        var openRes = await _sut.GetNearbyAsync(30.0444m, 31.2357m, radiusKm: 10, onlyOpenNow: true, currentTime: new TimeOnly(1, 0));
        openRes.IsSuccess.Should().BeTrue();
        openRes.Value.Items.Select(x => x.BranchName).Should().ContainInOrder("Closer 24h", "Night Open");
        openRes.Value.Items.Should().NotContain(x => x.BranchName == "Near Closed");
    }

    private static PharmacyBranch CreateBranchWithPharmacy(
        PharmacyEntity pharmacy,
        string name,
        decimal lat,
        decimal lng,
        TimeOnly open,
        TimeOnly close)
    {
        var branch = PharmacyBranch.Create(pharmacy.Id, Guid.NewGuid(), name, "Addr", lat, lng, "01000000000", open, close);
        typeof(PharmacyBranch).GetProperty(nameof(PharmacyBranch.Pharmacy))!.SetValue(branch, pharmacy);
        return branch;
    }
}
