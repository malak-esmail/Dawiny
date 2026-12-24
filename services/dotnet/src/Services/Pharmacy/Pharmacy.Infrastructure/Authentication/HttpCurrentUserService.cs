using System.Security.Claims;
using Dawiny.BuildingBlocks.Auditing;
using Microsoft.AspNetCore.Http;

namespace Pharmacy.Infrastructure.Authentication;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; init; } = "Dawiny.Identity";
    public string Audience { get; init; } = "Dawiny.Clients";
    public string SecretKey { get; init; } = string.Empty;
}

public sealed class HttpCurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public Guid? UserId
    {
        get
        {
            var raw = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? httpContextAccessor.HttpContext?.User.FindFirstValue("sub");

            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public string? Email
        => httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Email)
           ?? httpContextAccessor.HttpContext?.User.FindFirstValue("email");

    public string? IpAddress
        => httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
}
