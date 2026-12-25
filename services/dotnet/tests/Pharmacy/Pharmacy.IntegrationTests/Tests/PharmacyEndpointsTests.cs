using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Dawiny.BuildingBlocks.Pagination;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pharmacy.Application.Features.Branches.DTOs;
using Pharmacy.Application.Features.Catalog.DTOs;
using Pharmacy.Application.Features.ExternalListings.DTOs;
using Pharmacy.Application.Features.Inventories.DTOs;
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

    [Fact]
    public async Task Catalog_SeededCategories_AdminOnlyMutations_SuggestedOrdering_Search_And_AuditLogs_ShouldWork()
    {
        var adminId = Guid.NewGuid();
        var ownerToken = PharmacyApiFactory.GenerateToken(Guid.NewGuid(), "PharmacyOwner", "owner@pharmacy.com");
        var adminToken = PharmacyApiFactory.GenerateToken(adminId, "Admin", "admin@dawiny.com");

        // Seeded categories are available publicly
        var catsRes = await _client.GetAsync("/api/v1/categories");
        catsRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var categories = (await catsRes.Content.ReadFromJsonAsync<List<CategoryDto>>())!;
        categories.Should().Contain(c => c.Slug == "medicines");
        categories.Should().Contain(c => c.Slug == "oral-care");
        categories.Should().Contain(c => c.Slug == "other");

        var oralCareId = categories.First(c => c.Slug == "oral-care").Id;

        // PharmacyOwner cannot create products (Admin-only)
        var nonAdminCreate = await SendAuthedAsync(
            HttpMethod.Post,
            "/api/v1/products",
            ownerToken,
            new CreateProductRequest(
                oralCareId, null, "Blocked", "ممنوع", null, null, "Brand",
                ProductType.PersonalCare, null, 10m, 4m, 1, null, false, 0));
        nonAdminCreate.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Admin creates 2 featured products with different display_rank
        var p1Res = await SendAuthedAsync(
            HttpMethod.Post,
            "/api/v1/products",
            adminToken,
            new CreateProductRequest(
                oralCareId, null, "Colgate Charcoal", "كولجيت", "Charcoal toothpaste", "معجون أسنان", "Colgate",
                ProductType.PersonalCare, $"BC-{Guid.NewGuid():N}"[..16], 22.00m, 4.7m, 50, "https://cdn.example.com/colgate.png", true, 2));
        p1Res.StatusCode.Should().Be(HttpStatusCode.Created);
        var colgate = (await p1Res.Content.ReadFromJsonAsync<ProductDto>())!;

        var p2Res = await SendAuthedAsync(
            HttpMethod.Post,
            "/api/v1/products",
            adminToken,
            new CreateProductRequest(
                oralCareId, null, "Signal Whitening", "سيجنال", "Whitening toothpaste", "معجون تبييض", "Signal",
                ProductType.PersonalCare, $"BC-{Guid.NewGuid():N}"[..16], 22.00m, 4.9m, 50, "https://cdn.example.com/signal.png", true, 1));
        p2Res.StatusCode.Should().Be(HttpStatusCode.Created);
        var signal = (await p2Res.Content.ReadFromJsonAsync<ProductDto>())!;

        // Suggested for you orders by display_rank ASC (Signal rank 1 before Colgate rank 2)
        var suggestedRes = await _client.GetAsync("/api/v1/products/suggested?limit=6");
        suggestedRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var suggested = (await suggestedRes.Content.ReadFromJsonAsync<List<ProductDto>>())!;
        suggested.Select(p => p.Id).Should().ContainInOrder(signal.Id, colgate.Id);

        // Search & filter by categorySlug
        var searchRes = await _client.GetAsync("/api/v1/products?categorySlug=oral-care&search=Signal");
        searchRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var searchPage = (await searchRes.Content.ReadFromJsonAsync<PagedList<ProductDto>>())!;
        searchPage.Items.Should().ContainSingle(p => p.Id == signal.Id);

        // Soft delete product records AuditLog and hides from public endpoints
        var delRes = await SendAuthedAsync(HttpMethod.Delete, $"/api/v1/products/{colgate.Id}", adminToken);
        delRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var afterDel = await _client.GetAsync($"/api/v1/products/{colgate.Id}");
        afterDel.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();
        var productLogs = await db.AuditLogs
            .Where(l => l.EntityId == colgate.Id.ToString())
            .ToListAsync();
        productLogs.Should().Contain(l => l.EntityName == "StoreProduct" && l.Action == "Created");
        productLogs.Should().Contain(l => l.EntityName == "StoreProduct" && l.Action == "SoftDeleted");
    }

    [Fact]
    public async Task BranchInventory_And_ExternalListings_EndToEnd_ShouldWork()
    {
        var ownerToken = PharmacyApiFactory.GenerateToken(Guid.NewGuid(), "PharmacyOwner", "owner@shifa.com");
        var adminToken = PharmacyApiFactory.GenerateToken(Guid.NewGuid(), "Admin", "admin@dawiny.com");

        // Setup approved pharmacy + branch with delivery fee & image
        var regRes = await SendAuthedAsync(
            HttpMethod.Post,
            "/api/v1/pharmacies",
            ownerToken,
            new RegisterPharmacyRequest("El Shifa", $"CR-{Guid.NewGuid():N}"[..16], "lic/shifa.pdf"));
        var pharmacy = (await regRes.Content.ReadFromJsonAsync<PharmacyDto>())!;
        await SendAuthedAsync(
            HttpMethod.Patch,
            $"/api/v1/pharmacies/{pharmacy.Id}/review",
            adminToken,
            new ReviewPharmacyRequest(PharmacyApprovalStatus.Approved, null));

        var staffEmail = $"staff_{Guid.NewGuid():N}@shifa.com";
        var branchRes = await SendAuthedAsync(
            HttpMethod.Post,
            $"/api/v1/pharmacies/{pharmacy.Id}/branches",
            ownerToken,
            new CreateBranchRequest(
                "El Shifa Main", "123 Al Giesh Road Street", 31.2001m, 29.9187m, "03 4406757",
                new TimeOnly(9, 0), new TimeOnly(23, 0),
                "Branch Staff", staffEmail, null, "Password@123",
                DeliveryFee: 20.00m, ImageUrl: "https://cdn.example.com/shifa.jpg"));
        branchRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var branch = (await branchRes.Content.ReadFromJsonAsync<BranchDto>())!;
        var staffToken = PharmacyApiFactory.GenerateToken(branch.AssignedStaffUserId, "PharmacyStaff", staffEmail);

        // Sync external listing -> appears on public branch lookup
        var syncRes = await SendAuthedAsync(
            HttpMethod.Post,
            $"/api/v1/branches/{branch.Id}/external-listings/sync",
            ownerToken,
            new SyncExternalListingRequest("GoogleMaps", "ChIJ-Shifa-1"));
        syncRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var listing = (await syncRes.Content.ReadFromJsonAsync<BranchExternalListingDto>())!;
        listing.ExternalRating.Should().Be(4.8m);
        listing.ExternalReviewCount.Should().Be(124);

        var publicBranchRes = await _client.GetAsync($"/api/v1/branches/{branch.Id}?latitude=31.205&longitude=29.920");
        publicBranchRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var publicBranch = (await publicBranchRes.Content.ReadFromJsonAsync<NearbyBranchDto>())!;
        publicBranch.DeliveryFee.Should().Be(20.00m);
        publicBranch.ImageUrl.Should().Be("https://cdn.example.com/shifa.jpg");
        publicBranch.Rating.Should().Be(4.8m);
        publicBranch.ReviewsCount.Should().Be(124);
        publicBranch.EstimatedMinutes.Should().BeGreaterThanOrEqualTo(5);

        // Admin adds a store product; branch staff adds it to inventory without specifying price (inherits DefaultPrice)
        var cats = (await (await _client.GetAsync("/api/v1/categories")).Content.ReadFromJsonAsync<List<CategoryDto>>())!;
        var medCatId = cats.First(c => c.Slug == "medicines").Id;
        var prodRes = await SendAuthedAsync(
            HttpMethod.Post,
            "/api/v1/products",
            adminToken,
            new CreateProductRequest(
                medCatId, null, "Orovex", "أوروفكس", "Anti-inflammatory", "مضاد للالتهاب", "Orovex",
                ProductType.OtcMedicine, $"BC-{Guid.NewGuid():N}"[..16], 22.00m, 4.9m, 50, null, true, 1));
        var product = (await prodRes.Content.ReadFromJsonAsync<ProductDto>())!;

        var addInvRes = await SendAuthedAsync(
            HttpMethod.Post,
            $"/api/v1/branches/{branch.Id}/inventory",
            staffToken,
            new AddBranchInventoryRequest(product.Id, Price: null, StockQuantity: 10));
        addInvRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var inv = (await addInvRes.Content.ReadFromJsonAsync<BranchInventoryDto>())!;
        inv.Price.Should().Be(22.00m);
        inv.IsAvailable.Should().BeTrue();

        // Update price and drop stock to 0 -> isAvailable turns false automatically and leaves public listing
        var zeroStockRes = await SendAuthedAsync(
            HttpMethod.Put,
            $"/api/v1/branches/{branch.Id}/inventory/{inv.Id}",
            staffToken,
            new UpdateBranchInventoryRequest(Price: 25.00m, StockQuantity: 0));
        zeroStockRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var updatedInv = (await zeroStockRes.Content.ReadFromJsonAsync<BranchInventoryDto>())!;
        updatedInv.Price.Should().Be(25.00m);
        updatedInv.IsAvailable.Should().BeFalse();

        var publicInvEmpty = (await (await _client.GetAsync($"/api/v1/branches/{branch.Id}/inventory"))
            .Content.ReadFromJsonAsync<PagedList<BranchInventoryDto>>())!;
        publicInvEmpty.Items.Should().BeEmpty();

        // Restock -> automatically available again and visible publicly with branch price 25.00
        var restockRes = await SendAuthedAsync(
            HttpMethod.Put,
            $"/api/v1/branches/{branch.Id}/inventory/{inv.Id}",
            ownerToken,
            new UpdateBranchInventoryRequest(Price: null, StockQuantity: 15));
        restockRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var publicInvNow = (await (await _client.GetAsync($"/api/v1/branches/{branch.Id}/inventory"))
            .Content.ReadFromJsonAsync<PagedList<BranchInventoryDto>>())!;
        publicInvNow.Items.Should().ContainSingle(i => i.Id == inv.Id && i.Price == 25.00m && i.AvailableQuantity == 15);

        // Price-only change does not create an InventoryLog, whereas stock movements do
        var priceOnlyRes = await SendAuthedAsync(
            HttpMethod.Put,
            $"/api/v1/branches/{branch.Id}/inventory/{inv.Id}",
            staffToken,
            new UpdateBranchInventoryRequest(Price: 27.50m, StockQuantity: 15));
        priceOnlyRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var logsRes = await SendAuthedAsync(
            HttpMethod.Get,
            $"/api/v1/branches/{branch.Id}/inventory/logs",
            staffToken);
        logsRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var logs = (await logsRes.Content.ReadFromJsonAsync<PagedList<InventoryLogDto>>())!;
        logs.TotalCount.Should().Be(3);
        logs.Items.Should().Contain(l => l.ChangeType == "InitialStock" && l.ChangeQuantity == 10 && l.StockAfter == 10);
        logs.Items.Should().Contain(l => l.ChangeType == "ManualAdjustment" && l.ChangeQuantity == -10 && l.StockAfter == 0);
        logs.Items.Should().Contain(l => l.ChangeType == "ManualRestock" && l.ChangeQuantity == 15 && l.StockAfter == 15);
    }
}
