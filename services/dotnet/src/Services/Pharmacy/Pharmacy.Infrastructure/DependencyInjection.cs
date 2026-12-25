using Dawiny.BuildingBlocks.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pharmacy.Application.Abstractions;
using Pharmacy.Infrastructure.Authentication;
using Pharmacy.Infrastructure.Clients;
using Pharmacy.Infrastructure.Persistence;
using Pharmacy.Infrastructure.Persistence.Repositories;

namespace Pharmacy.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPharmacyInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, HttpCurrentUserService>();

        services.AddDbContext<PharmacyDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("PharmacyDb")));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<PharmacyDbContext>());
        services.AddScoped<IPharmacyRepository, PharmacyRepository>();
        services.AddScoped<IPharmacyBranchRepository, PharmacyBranchRepository>();
        services.AddScoped<IProductCategoryRepository, ProductCategoryRepository>();
        services.AddScoped<IStoreProductRepository, StoreProductRepository>();
        services.AddScoped<IBranchExternalListingRepository, BranchExternalListingRepository>();
        services.AddScoped<IBranchInventoryRepository, BranchInventoryRepository>();
        services.AddScoped<IInventoryLogRepository, InventoryLogRepository>();

        var identityBaseUrl = configuration["Services:IdentityUrl"] ?? "https://localhost:7230/";
        services.AddHttpClient<IIdentityServiceClient, IdentityServiceClient>(client =>
        {
            client.BaseAddress = new Uri(identityBaseUrl.EndsWith('/') ? identityBaseUrl : identityBaseUrl + "/");
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddHttpClient<IExternalListingSyncClient, GooglePlacesListingClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        return services;
    }
}
