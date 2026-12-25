using Dawiny.BuildingBlocks.Results;
using FluentAssertions;
using NSubstitute;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Features.ExternalListings.DTOs;
using Pharmacy.Application.Features.ExternalListings.Services;
using Pharmacy.Application.Features.Inventories.DTOs;
using Pharmacy.Application.Features.Inventories.Services;
using Pharmacy.Domain.Entities;
using Pharmacy.Domain.Enums;
using Xunit;
using PharmacyEntity = Pharmacy.Domain.Entities.Pharmacy;

namespace Pharmacy.UnitTests.Application;

public sealed class BranchInventoryAndListingServiceTests
{
    private readonly IPharmacyBranchRepository _branchRepo = Substitute.For<IPharmacyBranchRepository>();
    private readonly IStoreProductRepository _productRepo = Substitute.For<IStoreProductRepository>();
    private readonly IBranchInventoryRepository _inventoryRepo = Substitute.For<IBranchInventoryRepository>();
    private readonly IInventoryLogRepository _logRepo = Substitute.For<IInventoryLogRepository>();
    private readonly IBranchExternalListingRepository _listingRepo = Substitute.For<IBranchExternalListingRepository>();
    private readonly IExternalListingSyncClient _syncClient = Substitute.For<IExternalListingSyncClient>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    private static (PharmacyBranch Branch, Guid OwnerId, Guid StaffId) CreateApprovedBranch()
    {
        var ownerId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var pharmacy = PharmacyEntity.Create(ownerId, "El Shifa", "CR-100", "lic/shifa.pdf");
        pharmacy.Approve(Guid.NewGuid());
        var branch = PharmacyBranch.Create(
            pharmacy.Id, staffId, "El Shifa Main", "123 Al Giesh", 31.2m, 29.9m, "03 4406757",
            new TimeOnly(9, 0), new TimeOnly(23, 0), 20m, "https://cdn.example.com/shifa.jpg");
        typeof(PharmacyBranch).GetProperty(nameof(PharmacyBranch.Pharmacy))!.SetValue(branch, pharmacy);
        return (branch, ownerId, staffId);
    }

    private static StoreProduct CreateActiveProduct(decimal defaultPrice = 22.00m)
    {
        var cat = ProductCategory.Create("Oral Care", "أسنان", "oral-care");
        var prod = StoreProduct.Create(
            cat.Id, null, "Signal", "سيجنال", "Whitening", "تبييض", "Signal",
            ProductType.PersonalCare, "6220001", defaultPrice, 4.8m, 50, null, true, 1);
        typeof(StoreProduct).GetProperty(nameof(StoreProduct.Category))!.SetValue(prod, cat);
        return prod;
    }

    [Fact]
    public async Task AddItemAsync_WhenPriceOmitted_ShouldUseProductDefaultPrice_AndAutoDisableOnZeroStock()
    {
        var (branch, _, staffId) = CreateApprovedBranch();
        var product = CreateActiveProduct(defaultPrice: 35.50m);
        _branchRepo.GetByIdWithPharmacyAsync(branch.Id, Arg.Any<CancellationToken>()).Returns(branch);
        _productRepo.GetByIdWithCategoryAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);
        _inventoryRepo.GetByBranchAndProductAsync(branch.Id, product.Id, Arg.Any<CancellationToken>()).Returns((BranchInventory?)null);

        var sut = new BranchInventoryService(_branchRepo, _productRepo, _inventoryRepo, _logRepo, _uow);

        var resZero = await sut.AddItemAsync(
            staffId, isOwner: false, isStaff: true, branch.Id,
            new AddBranchInventoryRequest(product.Id, Price: null, StockQuantity: 0));

        resZero.IsSuccess.Should().BeTrue();
        resZero.Value.Price.Should().Be(35.50m);
        resZero.Value.ProductNameSnapshot.Should().Be("Signal");
        resZero.Value.IsAvailable.Should().BeFalse();
        await _logRepo.Received(1).AddAsync(
            Arg.Is<InventoryLog>(l => l.ChangeType == InventoryChangeType.InitialStock && l.ChangeQuantity == 0 && l.StockAfter == 0),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateItemAsync_ZeroStockDisables_AndRestockReopens()
    {
        var (branch, ownerId, _) = CreateApprovedBranch();
        var product = CreateActiveProduct(defaultPrice: 22.00m);
        var item = BranchInventory.Create(branch.Id, product.Id, product.NameEn, 25.00m, 10);
        typeof(BranchInventory).GetProperty(nameof(BranchInventory.Product))!.SetValue(item, product);

        _branchRepo.GetByIdWithPharmacyAsync(branch.Id, Arg.Any<CancellationToken>()).Returns(branch);
        _inventoryRepo.GetByIdWithDetailsAsync(item.Id, Arg.Any<CancellationToken>()).Returns(item);

        var sut = new BranchInventoryService(_branchRepo, _productRepo, _inventoryRepo, _logRepo, _uow);

        var depleted = await sut.UpdateItemAsync(
            ownerId, isOwner: true, isStaff: false, branch.Id, item.Id,
            new UpdateBranchInventoryRequest(Price: 28.00m, StockQuantity: 0));

        depleted.IsSuccess.Should().BeTrue();
        depleted.Value.Price.Should().Be(28.00m);
        depleted.Value.IsAvailable.Should().BeFalse();

        var restocked = await sut.UpdateItemAsync(
            ownerId, isOwner: true, isStaff: false, branch.Id, item.Id,
            new UpdateBranchInventoryRequest(Price: null, StockQuantity: 5));

        restocked.IsSuccess.Should().BeTrue();
        restocked.Value.Price.Should().Be(28.00m);
        restocked.Value.IsAvailable.Should().BeTrue();

        var priceOnly = await sut.UpdateItemAsync(
            ownerId, isOwner: true, isStaff: false, branch.Id, item.Id,
            new UpdateBranchInventoryRequest(Price: 30.00m, StockQuantity: 5));
        priceOnly.IsSuccess.Should().BeTrue();

        await _logRepo.Received(1).AddAsync(
            Arg.Is<InventoryLog>(l => l.ChangeType == InventoryChangeType.ManualAdjustment && l.ChangeQuantity == -10 && l.StockAfter == 0),
            Arg.Any<CancellationToken>());
        await _logRepo.Received(1).AddAsync(
            Arg.Is<InventoryLog>(l => l.ChangeType == InventoryChangeType.ManualRestock && l.ChangeQuantity == 5 && l.StockAfter == 5),
            Arg.Any<CancellationToken>());
        await _logRepo.Received(2).AddAsync(Arg.Any<InventoryLog>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddItemAsync_WhenWrongStaff_ShouldReturnForbidden()
    {
        var (branch, _, _) = CreateApprovedBranch();
        _branchRepo.GetByIdWithPharmacyAsync(branch.Id, Arg.Any<CancellationToken>()).Returns(branch);

        var sut = new BranchInventoryService(_branchRepo, _productRepo, _inventoryRepo, _logRepo, _uow);

        var res = await sut.AddItemAsync(
            Guid.NewGuid(), isOwner: false, isStaff: true, branch.Id,
            new AddBranchInventoryRequest(Guid.NewGuid(), 10m, 5));

        res.IsFailure.Should().BeTrue();
        res.Error.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task SyncAsync_ShouldStoreFetchedRatingAndReviewCount()
    {
        var (branch, ownerId, _) = CreateApprovedBranch();
        _branchRepo.GetByIdWithPharmacyAsync(branch.Id, Arg.Any<CancellationToken>()).Returns(branch);
        _listingRepo.GetByBranchAndProviderAsync(branch.Id, "GoogleMaps", Arg.Any<CancellationToken>()).Returns((BranchExternalListing?)null);
        _syncClient.FetchPlaceDetailsAsync("GoogleMaps", "ChIJ123", Arg.Any<CancellationToken>())
            .Returns(Result.Success(new ExternalPlaceMetadata("ChIJ123", "https://maps.google.com/?q=1", 4.8m, 124, DateTime.UtcNow)));

        var sut = new BranchExternalListingService(_branchRepo, _listingRepo, _syncClient, _uow);

        var res = await sut.SyncAsync(
            ownerId, isOwner: true, isStaff: false, isAdmin: false, branch.Id,
            new SyncExternalListingRequest("GoogleMaps", "ChIJ123"));

        res.IsSuccess.Should().BeTrue();
        res.Value.ExternalRating.Should().Be(4.8m);
        res.Value.ExternalReviewCount.Should().Be(124);
        await _listingRepo.Received(1).AddAsync(Arg.Any<BranchExternalListing>(), Arg.Any<CancellationToken>());
    }
}
