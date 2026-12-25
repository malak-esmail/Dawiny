using FluentValidation;
using Pharmacy.Application.Features.ExternalListings.DTOs;

namespace Pharmacy.Application.Features.ExternalListings.Validators;

public sealed class UpsertExternalListingRequestValidator : AbstractValidator<UpsertExternalListingRequest>
{
    public UpsertExternalListingRequestValidator()
    {
        RuleFor(x => x.Provider).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ExternalPlaceId).NotEmpty().MaximumLength(255);
        RuleFor(x => x.ExternalUrl).MaximumLength(1000);
        RuleFor(x => x.ExternalRating).InclusiveBetween(0m, 5m).When(x => x.ExternalRating.HasValue);
        RuleFor(x => x.ExternalReviewCount).GreaterThanOrEqualTo(0);
    }
}

public sealed class SyncExternalListingRequestValidator : AbstractValidator<SyncExternalListingRequest>
{
    public SyncExternalListingRequestValidator()
    {
        RuleFor(x => x.Provider).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ExternalPlaceId).NotEmpty().MaximumLength(255);
    }
}
