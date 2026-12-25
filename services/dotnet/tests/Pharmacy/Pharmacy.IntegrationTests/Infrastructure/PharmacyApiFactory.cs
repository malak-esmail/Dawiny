using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Dawiny.BuildingBlocks.Results;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Pharmacy.Application.Abstractions;
using Pharmacy.Infrastructure.Persistence;
using Xunit;

namespace Pharmacy.IntegrationTests.Infrastructure;

public sealed class FakeIdentityServiceClient : IIdentityServiceClient
{
    public ConcurrentDictionary<string, Guid> CreatedStaffByEmail { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Task<Result<CreatedBranchStaffDto>> CreateBranchStaffAsync(
        CreateBranchStaffRequest request,
        CancellationToken ct = default)
    {
        var normalized = request.Email.Trim().ToLowerInvariant();
        if (CreatedStaffByEmail.ContainsKey(normalized))
        {
            return Task.FromResult(Result.Failure<CreatedBranchStaffDto>(
                Error.Conflict("Auth.EmailExists", "Email is already registered.")));
        }

        var userId = Guid.NewGuid();
        CreatedStaffByEmail[normalized] = userId;

        return Task.FromResult(Result.Success(new CreatedBranchStaffDto(
            userId,
            request.FullName,
            normalized,
            request.PhoneNumber,
            "PharmacyStaff")));
    }
}

public sealed class FakeExternalListingSyncClient : IExternalListingSyncClient
{
    public Task<Result<ExternalPlaceMetadata>> FetchPlaceDetailsAsync(
        string provider,
        string externalPlaceId,
        CancellationToken ct = default)
    {
        return Task.FromResult(Result.Success(new ExternalPlaceMetadata(
            externalPlaceId,
            $"https://maps.google.com/?cid={externalPlaceId}",
            4.8m,
            124,
            DateTime.UtcNow)));
    }
}

public sealed class PharmacyApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string TestIssuer = "Dawiny.Identity";
    private const string TestAudience = "Dawiny.Clients";
    private const string TestSecretKey = "DEV-ONLY-CHANGE-IN-USER-SECRETS-OR-ENV-MIN-32-CHARS";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    public FakeIdentityServiceClient FakeIdentityClient { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<PharmacyDbContext>>();
            services.RemoveAll<PharmacyDbContext>();

            services.AddDbContext<PharmacyDbContext>(options =>
                options.UseSqlite(_connection));

            services.RemoveAll<IIdentityServiceClient>();
            services.AddSingleton<IIdentityServiceClient>(FakeIdentityClient);

            services.RemoveAll<IExternalListingSyncClient>();
            services.AddSingleton<IExternalListingSyncClient, FakeExternalListingSyncClient>();
        });
    }

    public static string GenerateToken(Guid userId, string role, string? email = null)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email ?? $"{role.ToLowerInvariant()}@dawiny.com"),
            new(ClaimTypes.Role, role),
            new("role", role)
        };

        var token = new JwtSecurityToken(
            issuer: TestIssuer,
            audience: TestAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    public new async Task DisposeAsync()
    {
        await _connection.DisposeAsync();
        await base.DisposeAsync();
    }
}
