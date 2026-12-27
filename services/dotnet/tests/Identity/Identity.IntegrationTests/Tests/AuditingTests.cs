using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Identity.Application.Features.Addresses.DTOs;
using Identity.Application.Features.Auth.DTOs;
using Identity.Infrastructure.Persistence;
using Identity.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Identity.IntegrationTests.Tests;

public sealed class AuditingTests : IClassFixture<IdentityApiFactory>
{
    private readonly IdentityApiFactory _factory;
    private readonly HttpClient _client;

    public AuditingTests(IdentityApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<AuthResponse> RegisterUserAsync()
    {
        var email = $"audit_{Guid.NewGuid():N}@dawiny.com";
        var res = await _client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest("Audit User", email, null, "Password@123", "Password@123"));
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await res.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private Task<HttpResponseMessage> SendAuthedAsync(HttpMethod method, string url, string token, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            req.Content = JsonContent.Create(body);
        return _client.SendAsync(req);
    }

    [Fact]
    public async Task AuditLogs_ShouldRecordSoftDeletedAddress_ExcludeTokenSecrets_AndIsolateUsers()
    {
        var userA = await RegisterUserAsync();
        var userB = await RegisterUserAsync();

        var createAddr = await SendAuthedAsync(HttpMethod.Post, "/api/v1/addresses", userA.AccessToken,
            new CreateAddressRequest("Audit Addr", 31.2, 29.9, "B1", "1", "2", "Street", null, true));
        createAddr.StatusCode.Should().Be(HttpStatusCode.Created);
        var addr = (await createAddr.Content.ReadFromJsonAsync<AddressDto>())!;

        var deleteAddr = await SendAuthedAsync(HttpMethod.Delete, $"/api/v1/addresses/{addr.Id}", userA.AccessToken);
        deleteAddr.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await _client.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest(userA.User.Email));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var logsA = await db.AuditLogs.Where(l => l.UserId == userA.User.Id).ToListAsync();
        var logsB = await db.AuditLogs.Where(l => l.UserId == userB.User.Id).ToListAsync();
        var allLogs = await db.AuditLogs.ToListAsync();

        logsA.Should().Contain(l => l.EntityName == "UserAddress" && l.Action == "Created");
        logsA.Should().Contain(l => l.EntityName == "UserAddress" && l.Action == "SoftDeleted");

        allLogs.Should().Contain(l => l.EntityName == "User" && l.Action == "Created" && l.EntityId == userA.User.Id.ToString());
        allLogs.Should().Contain(l => l.EntityName == "RefreshToken" && l.Action == "Created");
        allLogs.Should().Contain(l => l.EntityName == "OtpVerification" && l.Action == "Created");
        allLogs.Should().OnlyContain(l =>
            (l.NewValues == null || (!l.NewValues.Contains("PasswordHash") && !l.NewValues.Contains("\"Token\"") && !l.NewValues.Contains("CodeHash") && !l.NewValues.Contains("ResetTokenHash"))) &&
            (l.OldValues == null || (!l.OldValues.Contains("PasswordHash") && !l.OldValues.Contains("\"Token\"") && !l.OldValues.Contains("CodeHash") && !l.OldValues.Contains("ResetTokenHash"))));

        logsB.Should().NotContain(l => l.EntityId == addr.Id.ToString());
        logsB.Should().NotContain(l => l.EntityId == userA.User.Id.ToString());
    }
}
