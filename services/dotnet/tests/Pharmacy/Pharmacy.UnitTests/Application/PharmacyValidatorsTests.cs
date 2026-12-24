using FluentAssertions;
using Pharmacy.Application.Features.Branches.DTOs;
using Pharmacy.Application.Features.Branches.Validators;
using Pharmacy.Application.Features.Pharmacies.DTOs;
using Pharmacy.Application.Features.Pharmacies.Validators;
using Pharmacy.Domain.Enums;
using Xunit;

namespace Pharmacy.UnitTests.Application;

public sealed class PharmacyValidatorsTests
{
    private readonly RegisterPharmacyRequestValidator _registerValidator = new();
    private readonly ReviewPharmacyRequestValidator _reviewValidator = new();
    private readonly CreateBranchRequestValidator _createBranchValidator = new();

    [Fact]
    public void RegisterPharmacy_WithValidData_ShouldPass()
    {
        var result = _registerValidator.Validate(new RegisterPharmacyRequest("El Ezaby", "CR-123", "licenses/1.pdf"));
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void ReviewPharmacy_WhenRejectingWithoutReason_ShouldFail()
    {
        var result = _reviewValidator.Validate(new ReviewPharmacyRequest(PharmacyApprovalStatus.Rejected, ""));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void ReviewPharmacy_WhenSuspendingWithReason_ShouldPass()
    {
        var result = _reviewValidator.Validate(new ReviewPharmacyRequest(PharmacyApprovalStatus.Suspended, "Expired license"));
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void ReviewPharmacy_WhenPending_ShouldFail()
    {
        var result = _reviewValidator.Validate(new ReviewPharmacyRequest(PharmacyApprovalStatus.Pending, null));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void CreateBranch_WithInvalidCoordinatesOrShortPassword_ShouldFail()
    {
        var result = _createBranchValidator.Validate(new CreateBranchRequest(
            "Nasr City",
            "10 Abbas El Akkad",
            120m,
            31.3m,
            "+201012345678",
            new TimeOnly(9, 0),
            new TimeOnly(23, 0),
            "Ali",
            "ali@pharmacy.com",
            null,
            "123"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateBranchRequest.Latitude));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateBranchRequest.StaffPassword));
    }
}
