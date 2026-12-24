using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Dawiny.BuildingBlocks.Pagination;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pharmacy.Application.Features.Branches.DTOs;
using Pharmacy.Application.Features.Pharmacies.DTOs;
using Pharmacy.Domain.Enums;
using Pharmacy.Infrastructure.Persistence;
using Pharmacy.IntegrationTests.Infrastructure;
using Xunit;

namespace Pharmacy.IntegrationTests.Tests;

public sealed class PharmacyEndpointsTests : IClassFixture<PharmacyApiFactory>
{
    private readonly PharmacyApiFactory _factory;
    private readonly HttpClient _client;

    public PharmacyEndpointsTests(PharmacyApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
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
    public async Task HealthCheck_ShouldReturnHealthy()
    {
        var res = await _client.GetAsync("/health");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        (await res.Content.ReadAsStringAsync()).Should().Be("Healthy");
    }

    [Fact]
    public async Task FullLifecycle_OwnerRegistration_AdminReview_Branches_StaffToggle_Nearby_And_SoftDelete()
    {
        var ownerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var patientId = Guid.NewGuid();

        var ownerToken = PharmacyApiFactory.GenerateToken(ownerId, "PharmacyOwner", "owner@pharmacy.com");
        var adminToken = PharmacyApiFactory.GenerateToken(adminId, "Admin", "admin@dawiny.com");
        var patientToken = PharmacyApiFactory.GenerateToken(patientId, "Patient", "patient@dawiny.com");

        // Patient cannot register a pharmacy
        var regNo1 = $"CR-{Guid.NewGuid():N}"[..16];
        var patientAttempt = await SendAuthedAsync(
            HttpMethod.Post,
            "/api/v1/pharmacies",
            patientToken,
            new RegisterPharmacyRequest("Blocked", regNo1, "lic/1.pdf"));
        patientAttempt.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Owner registers two pharmacies under the same owner_user_id
        var reg1 = await SendAuthedAsync(
            HttpMethod.Post,
            "/api/v1/pharmacies",
            ownerToken,
            new RegisterPharmacyRequest("El Ezaby", regNo1, "lic/ezaby.pdf"));
        reg1.StatusCode.Should().Be(HttpStatusCode.Created);
        var pharmacy1 = (await reg1.Content.ReadFromJsonAsync<PharmacyDto>())!;
        pharmacy1.ApprovalStatus.Should().Be("Pending");

        var regNo2 = $"CR-{Guid.NewGuid():N}"[..16];
        var reg2 = await SendAuthedAsync(
            HttpMethod.Post,
            "/api/v1/pharmacies",
            ownerToken,
            new RegisterPharmacyRequest("Seif", regNo2, "lic/seif.pdf"));
        reg2.StatusCode.Should().Be(HttpStatusCode.Created);

        // Duplicate commercial register fails with 409
        var dupReg = await SendAuthedAsync(
            HttpMethod.Post,
            "/api/v1/pharmacies",
            ownerToken,
            new RegisterPharmacyRequest("Dup", regNo1, "lic/dup.pdf"));
        dupReg.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Cannot add a branch while pharmacy is still Pending
        var pendingBranchAttempt = await SendAuthedAsync(
            HttpMethod.Post,
            $"/api/v1/pharmacies/{pharmacy1.Id}/branches",
            ownerToken,
            new CreateBranchRequest(
                "Nasr City", "Abbas El Akkad", 30.0561m, 31.3301m, "+201011112222",
                new TimeOnly(0, 0), new TimeOnly(0, 0),
                "Branch Manager", $"staff_{Guid.NewGuid():N}@ezaby.com", null, "Password@123"));
        pendingBranchAttempt.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Owner cannot self-approve
        var ownerApproveAttempt = await SendAuthedAsync(
            HttpMethod.Patch,
            $"/api/v1/pharmacies/{pharmacy1.Id}/review",
            ownerToken,
            new ReviewPharmacyRequest(PharmacyApprovalStatus.Approved, null));
        ownerApproveAttempt.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Admin approves Pharmacy 1
        var adminApprove = await SendAuthedAsync(
            HttpMethod.Patch,
            $"/api/v1/pharmacies/{pharmacy1.Id}/review",
            adminToken,
            new ReviewPharmacyRequest(PharmacyApprovalStatus.Approved, null));
        adminApprove.StatusCode.Should().Be(HttpStatusCode.OK);
        var approvedPharmacy = (await adminApprove.Content.ReadFromJsonAsync<PharmacyDto>())!;
        approvedPharmacy.ApprovalStatus.Should().Be("Approved");
        approvedPharmacy.ReviewedByUserId.Should().Be(adminId);

        // Owner adds a branch; staff user is provisioned and branch is auto-approved
        var staffEmail = $"staff_{Guid.NewGuid():N}@ezaby.com";
        var createBranch = await SendAuthedAsync(
            HttpMethod.Post,
            $"/api/v1/pharmacies/{pharmacy1.Id}/branches",
            ownerToken,
            new CreateBranchRequest(
                "Nasr City 24h", "Abbas El Akkad", 30.0561m, 31.3301m, "+201011112222",
                new TimeOnly(0, 0), new TimeOnly(0, 0),
                "Mona Ali", staffEmail, "+201022223333", "Password@123"));
        createBranch.StatusCode.Should().Be(HttpStatusCode.Created);
        var branch = (await createBranch.Content.ReadFromJsonAsync<BranchDto>())!;
        branch.ApprovalStatus.Should().Be("Approved");
        branch.Is24Hours.Should().BeTrue();
        branch.IsOpenNow.Should().BeTrue();

        // Public nearby finds the approved operational branch
        var nearbyRes = await _client.GetAsync("/api/v1/branches/nearby?latitude=30.0560&longitude=31.3300&radiusKm=5&onlyOpenNow=true");
        nearbyRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var nearby = (await nearbyRes.Content.ReadFromJsonAsync<PagedList<NearbyBranchDto>>())!;
        nearby.Items.Should().Contain(b => b.Id == branch.Id);

        // Staff views assigned branch and temporarily marks it inactive
        var staffToken = PharmacyApiFactory.GenerateToken(branch.AssignedStaffUserId, "PharmacyStaff", staffEmail);
        var myBranchRes = await SendAuthedAsync(HttpMethod.Get, "/api/v1/branches/my", staffToken);
        myBranchRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var deactivateByStaff = await SendAuthedAsync(
            HttpMethod.Patch,
            "/api/v1/branches/my/status",
            staffToken,
            new SetActiveStatusRequest(false));
        deactivateByStaff.StatusCode.Should().Be(HttpStatusCode.OK);
        (await deactivateByStaff.Content.ReadFromJsonAsync<BranchDto>())!.IsActive.Should().BeFalse();

        // Inactive branch is hidden from public lookup
        var publicHidden = await _client.GetAsync($"/api/v1/branches/{branch.Id}");
        publicHidden.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Re-activate branch, then Admin suspends pharmacy -> branch becomes unavailable publicly
        await SendAuthedAsync(HttpMethod.Patch, "/api/v1/branches/my/status", staffToken, new SetActiveStatusRequest(true));
        var suspendRes = await SendAuthedAsync(
            HttpMethod.Patch,
            $"/api/v1/pharmacies/{pharmacy1.Id}/review",
            adminToken,
            new ReviewPharmacyRequest(PharmacyApprovalStatus.Suspended, "Inspection pending"));
        suspendRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var publicSuspended = await _client.GetAsync($"/api/v1/branches/{branch.Id}");
        publicSuspended.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Owner soft-deletes pharmacy -> audit logs record Created, Updated, SoftDeleted
        var deleteRes = await SendAuthedAsync(HttpMethod.Delete, $"/api/v1/pharmacies/{pharmacy1.Id}", ownerToken);
        deleteRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();
        var auditLogs = await db.AuditLogs
            .Where(l => l.EntityId == pharmacy1.Id.ToString())
            .ToListAsync();
        auditLogs.Should().Contain(l => l.Action == "Created");
        auditLogs.Should().Contain(l => l.Action == "Updated");
        auditLogs.Should().Contain(l => l.Action == "SoftDeleted");
    }
}
