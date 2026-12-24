using FluentValidation;
using Pharmacy.Application.Features.Pharmacies.DTOs;
using Pharmacy.Domain.Enums;

namespace Pharmacy.Application.Features.Pharmacies.Validators;

public sealed class RegisterPharmacyRequestValidator : AbstractValidator<RegisterPharmacyRequest>
{
    public RegisterPharmacyRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.CommercialRegisterNo).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LicenseDocumentKey).NotEmpty().MaximumLength(500);
    }
}

public sealed class UpdatePharmacyRequestValidator : AbstractValidator<UpdatePharmacyRequest>
{
    public UpdatePharmacyRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.CommercialRegisterNo).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LicenseDocumentKey).NotEmpty().MaximumLength(500);
    }
}

public sealed class ReviewPharmacyRequestValidator : AbstractValidator<ReviewPharmacyRequest>
{
    public ReviewPharmacyRequestValidator()
    {
        RuleFor(x => x.Decision)
            .IsInEnum()
            .Must(d => d is PharmacyApprovalStatus.Approved or PharmacyApprovalStatus.Rejected or PharmacyApprovalStatus.Suspended)
            .WithMessage("Decision must be Approved, Rejected, or Suspended.");

        RuleFor(x => x.Reason)
            .NotEmpty()
            .MaximumLength(1000)
            .When(x => x.Decision is PharmacyApprovalStatus.Rejected or PharmacyApprovalStatus.Suspended)
            .WithMessage("Reason is required when rejecting or suspending a pharmacy.");
    }
}
