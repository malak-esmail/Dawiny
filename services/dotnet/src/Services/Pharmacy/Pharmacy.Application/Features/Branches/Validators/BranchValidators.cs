using FluentValidation;
using Pharmacy.Application.Features.Branches.DTOs;

namespace Pharmacy.Application.Features.Branches.Validators;

public sealed class CreateBranchRequestValidator : AbstractValidator<CreateBranchRequest>
{
    public CreateBranchRequestValidator()
    {
        RuleFor(x => x.BranchName).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.AddressText).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Latitude).InclusiveBetween(-90m, 90m);
        RuleFor(x => x.Longitude).InclusiveBetween(-180m, 180m);
        RuleFor(x => x.Phone).NotEmpty().Matches(@"^\+?[0-9\s\-]{7,20}$").WithMessage("Invalid phone number format.");
        RuleFor(x => x.DeliveryFee).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.ImageUrl).MaximumLength(1000);
        RuleFor(x => x.StaffFullName).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.StaffEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.StaffPhoneNumber)
            .Matches(@"^\+?[0-9]{10,15}$")
            .When(x => !string.IsNullOrWhiteSpace(x.StaffPhoneNumber))
            .WithMessage("Invalid staff phone number format.");
        RuleFor(x => x.StaffPassword).NotEmpty().MinimumLength(8);
    }
}

public sealed class UpdateBranchRequestValidator : AbstractValidator<UpdateBranchRequest>
{
    public UpdateBranchRequestValidator()
    {
        RuleFor(x => x.BranchName).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.AddressText).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Latitude).InclusiveBetween(-90m, 90m);
        RuleFor(x => x.Longitude).InclusiveBetween(-180m, 180m);
        RuleFor(x => x.Phone).NotEmpty().Matches(@"^\+?[0-9\s\-]{7,20}$").WithMessage("Invalid phone number format.");
        RuleFor(x => x.DeliveryFee).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.ImageUrl).MaximumLength(1000);
    }
}
