using FluentAssertions;
using NSubstitute;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Features.Catalog.DTOs;
using Pharmacy.Application.Features.Catalog.Services;
using Pharmacy.Domain.Entities;
using Pharmacy.Domain.Enums;
using Xunit;

namespace Pharmacy.UnitTests.Application;

public sealed class CatalogServiceTests
{
    private readonly IProductCategoryRepository _categoryRepo = Substitute.For<IProductCategoryRepository>();
    private readonly IStoreProductRepository _productRepo = Substitute.For<IStoreProductRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task CreateCategoryAsync_WhenSlugExists_ShouldReturnConflict()
    {
        _categoryRepo.ExistsBySlugAsync("skin-care", null, Arg.Any<CancellationToken>()).Returns(true);
        var sut = new CategoryService(_categoryRepo, _uow);

        var result = await sut.CreateAsync(new CreateCategoryRequest("Skin Care", "بشرة", "skin-care", null));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Category.SlugExists");
        result.Error.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task DeleteCategoryAsync_WhenHasProducts_ShouldReturnConflict()
    {
        var category = ProductCategory.Create("Medicines", "أدوية", "medicines");
        _categoryRepo.GetByIdAsync(category.Id, Arg.Any<CancellationToken>()).Returns(category);
        _categoryRepo.HasActiveProductsAsync(category.Id, Arg.Any<CancellationToken>()).Returns(true);
        var sut = new CategoryService(_categoryRepo, _uow);

        var result = await sut.DeleteAsync(category.Id);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Category.HasProducts");
    }

    [Fact]
    public async Task CreateProductAsync_WhenValid_ShouldSaveAndReturnProduct()
    {
        var category = ProductCategory.Create("Oral Care", "العناية بالأسنان", "oral-care");
        _categoryRepo.GetByIdAsync(category.Id, Arg.Any<CancellationToken>()).Returns(category);
        _productRepo.ExistsByBarcodeAsync("622100001", null, Arg.Any<CancellationToken>()).Returns(false);
        var sut = new ProductService(_productRepo, _categoryRepo, _uow);

        var result = await sut.CreateAsync(new CreateProductRequest(
            category.Id,
            null,
            "Signal",
            "سيجنال",
            "Whitening toothpaste",
            "معجون تبييض",
            "Signal",
            ProductType.PersonalCare,
            "622100001",
            22.00m,
            4.8m,
            50,
            "https://cdn.example.com/signal.png",
            true,
            1));

        result.IsSuccess.Should().BeTrue();
        result.Value.DefaultPrice.Should().Be(22.00m);
        result.Value.CoreCatalogItemId.Should().BeNull();
        result.Value.IsFeatured.Should().BeTrue();
        result.Value.DisplayRank.Should().Be(1);
        await _productRepo.Received(1).AddAsync(Arg.Any<StoreProduct>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateProductAsync_WhenBarcodeExists_ShouldReturnConflict()
    {
        var category = ProductCategory.Create("Medicines", "أدوية", "medicines");
        _categoryRepo.GetByIdAsync(category.Id, Arg.Any<CancellationToken>()).Returns(category);
        _productRepo.ExistsByBarcodeAsync("622999", null, Arg.Any<CancellationToken>()).Returns(true);
        var sut = new ProductService(_productRepo, _categoryRepo, _uow);

        var result = await sut.CreateAsync(new CreateProductRequest(
            category.Id,
            Guid.NewGuid(),
            "Panadol",
            "بنادول",
            "Pain relief",
            "مسكن",
            "GSK",
            ProductType.OtcMedicine,
            "622999",
            45.00m,
            4.9m,
            120,
            null,
            true,
            2));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.BarcodeExists");
        result.Error.StatusCode.Should().Be(409);
    }
}
