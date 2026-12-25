using FluentValidation;
using Pharmacy.Application.Features.Inventories.DTOs;

namespace Pharmacy.Application.Features.Inventories.Validators;

public sealed class AddBranchInventoryRequestValidator : AbstractValidator<AddBranchInventoryRequest>
{
    public AddBranchInventoryRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0m).When(x => x.Price.HasValue);
        RuleFor(x => x.StockQuantity).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateBranchInventoryRequestValidator : AbstractValidator<UpdateBranchInventoryRequest>
{
    public UpdateBranchInventoryRequestValidator()
    {
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0m).When(x => x.Price.HasValue);
        RuleFor(x => x.StockQuantity).GreaterThanOrEqualTo(0);
    }
}
