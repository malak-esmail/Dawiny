using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Pharmacy.Application.Features.Branches.Services;
using Pharmacy.Application.Features.Pharmacies.Services;

namespace Pharmacy.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddPharmacyApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IPharmacyService, PharmacyService>();
        services.AddScoped<IPharmacyBranchService, PharmacyBranchService>();

        return services;
    }
}
