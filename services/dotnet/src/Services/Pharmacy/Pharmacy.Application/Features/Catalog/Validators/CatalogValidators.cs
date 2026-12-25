using FluentValidation;
using Pharmacy.Application.Features.Catalog.DTOs;

namespace Pharmacy.Application.Features.Catalog.Validators;

public sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(x => x.NameEn).NotEmpty().MaximumLength(150);
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Slug)
            .NotEmpty()
            .MaximumLength(150)
            .Matches(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")
            .WithMessage("Slug must be lowercase alphanumeric with hyphens.");
    }
}

public sealed class UpdateCategoryRequestValidator : AbstractValidator<UpdateCategoryRequest>
{
    public UpdateCategoryRequestValidator()
    {
        RuleFor(x => x.NameEn).NotEmpty().MaximumLength(150);
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Slug)
            .NotEmpty()
            .MaximumLength(150)
            .Matches(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")
            .WithMessage("Slug must be lowercase alphanumeric with hyphens.");
    }
}

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.NameEn).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DescriptionEn).MaximumLength(500);
        RuleFor(x => x.DescriptionAr).MaximumLength(500);
        RuleFor(x => x.BrandName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ProductType).IsInEnum();
        RuleFor(x => x.Barcode).MaximumLength(100);
        RuleFor(x => x.DefaultPrice).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Rating).InclusiveBetween(0m, 5m);
        RuleFor(x => x.ReviewsCount).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.NameEn).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DescriptionEn).MaximumLength(500);
        RuleFor(x => x.DescriptionAr).MaximumLength(500);
        RuleFor(x => x.BrandName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ProductType).IsInEnum();
        RuleFor(x => x.Barcode).MaximumLength(100);
        RuleFor(x => x.DefaultPrice).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Rating).InclusiveBetween(0m, 5m);
        RuleFor(x => x.ReviewsCount).GreaterThanOrEqualTo(0);
    }
}
