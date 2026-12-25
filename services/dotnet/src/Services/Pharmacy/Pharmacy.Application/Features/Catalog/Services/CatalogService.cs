using Dawiny.BuildingBlocks.Pagination;
using Dawiny.BuildingBlocks.Results;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Features.Catalog.DTOs;
using Pharmacy.Domain.Entities;
using Pharmacy.Domain.Enums;

namespace Pharmacy.Application.Features.Catalog.Services;

public interface ICategoryService
{
    Task<Result<IReadOnlyList<CategoryDto>>> GetAllAsync(bool includeInactive = false, CancellationToken ct = default);
    Task<Result<CategoryDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<CategoryDto>> CreateAsync(CreateCategoryRequest request, CancellationToken ct = default);
    Task<Result<CategoryDto>> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken ct = default);
    Task<Result<CategoryDto>> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface IProductService
{
    Task<Result<PagedList<ProductDto>>> GetPagedAsync(
        Guid? categoryId = null,
        string? categorySlug = null,
        ProductType? productType = null,
        string? search = null,
        bool? suggestedOnly = null,
        bool includeInactive = false,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken ct = default);

    Task<Result<IReadOnlyList<ProductDto>>> GetSuggestedAsync(int limit = 6, CancellationToken ct = default);
    Task<Result<ProductDto>> GetByIdAsync(Guid id, bool includeInactive = false, CancellationToken ct = default);
    Task<Result<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken ct = default);
    Task<Result<ProductDto>> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken ct = default);
    Task<Result<ProductDto>> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken ct = default);
}

public sealed class CategoryService(
    IProductCategoryRepository categoryRepository,
    IUnitOfWork unitOfWork) : ICategoryService
{
    public async Task<Result<IReadOnlyList<CategoryDto>>> GetAllAsync(bool includeInactive = false, CancellationToken ct = default)
    {
        var items = await categoryRepository.GetAllAsync(includeInactive, ct);
        return Result.Success<IReadOnlyList<CategoryDto>>(items.Select(Map).ToList());
    }

    public async Task<Result<CategoryDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var category = await categoryRepository.GetByIdAsync(id, ct);
        if (category is null)
            return Result.Failure<CategoryDto>(Error.NotFound("Category.NotFound", "Product category not found."));

        return Result.Success(Map(category));
    }

    public async Task<Result<CategoryDto>> CreateAsync(CreateCategoryRequest request, CancellationToken ct = default)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await categoryRepository.ExistsBySlugAsync(slug, null, ct))
            return Result.Failure<CategoryDto>(Error.Conflict("Category.SlugExists", "Category slug already exists."));

        var category = ProductCategory.Create(request.NameEn, request.NameAr, slug, request.ImageUrl);
        await categoryRepository.AddAsync(category, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(category));
    }

    public async Task<Result<CategoryDto>> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken ct = default)
    {
        var category = await categoryRepository.GetByIdAsync(id, ct);
        if (category is null)
            return Result.Failure<CategoryDto>(Error.NotFound("Category.NotFound", "Product category not found."));

        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await categoryRepository.ExistsBySlugAsync(slug, id, ct))
            return Result.Failure<CategoryDto>(Error.Conflict("Category.SlugExists", "Category slug already exists."));

        category.Update(request.NameEn, request.NameAr, slug, request.ImageUrl);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(category));
    }

    public async Task<Result<CategoryDto>> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default)
    {
        var category = await categoryRepository.GetByIdAsync(id, ct);
        if (category is null)
            return Result.Failure<CategoryDto>(Error.NotFound("Category.NotFound", "Product category not found."));

        category.SetActive(isActive);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(category));
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var category = await categoryRepository.GetByIdAsync(id, ct);
        if (category is null)
            return Result.Failure(Error.NotFound("Category.NotFound", "Product category not found."));

        if (await categoryRepository.HasActiveProductsAsync(id, ct))
            return Result.Failure(Error.Conflict("Category.HasProducts", "Cannot delete a category that still has products."));

        category.SoftDelete();
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    private static CategoryDto Map(ProductCategory c) => new(
        c.Id,
        c.NameEn,
        c.NameAr,
        c.Slug,
        c.ImageUrl,
        c.IsActive,
        c.CreatedAt,
        c.UpdatedAt);
}

public sealed class ProductService(
    IStoreProductRepository productRepository,
    IProductCategoryRepository categoryRepository,
    IUnitOfWork unitOfWork) : IProductService
{
    public async Task<Result<PagedList<ProductDto>>> GetPagedAsync(
        Guid? categoryId = null,
        string? categorySlug = null,
        ProductType? productType = null,
        string? search = null,
        bool? suggestedOnly = null,
        bool includeInactive = false,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var page = await productRepository.GetPagedAsync(
            categoryId,
            categorySlug,
            productType,
            search,
            suggestedOnly,
            includeInactive,
            pageNumber,
            pageSize,
            ct);

        return Result.Success(new PagedList<ProductDto>(
            page.Items.Select(p => Map(p)).ToList(),
            page.PageNumber,
            page.PageSize,
            page.TotalCount));
    }

    public async Task<Result<IReadOnlyList<ProductDto>>> GetSuggestedAsync(int limit = 6, CancellationToken ct = default)
    {
        limit = Math.Clamp(limit, 1, 50);
        var items = await productRepository.GetSuggestedAsync(limit, ct);
        return Result.Success<IReadOnlyList<ProductDto>>(items.Select(p => Map(p)).ToList());
    }

    public async Task<Result<ProductDto>> GetByIdAsync(Guid id, bool includeInactive = false, CancellationToken ct = default)
    {
        var product = await productRepository.GetByIdWithCategoryAsync(id, ct);
        if (product is null || (!includeInactive && (!product.IsActive || !product.Category.IsActive)))
            return Result.Failure<ProductDto>(Error.NotFound("Product.NotFound", "Product not found."));

        return Result.Success(Map(product));
    }

    public async Task<Result<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken ct = default)
    {
        var category = await categoryRepository.GetByIdAsync(request.CategoryId, ct);
        if (category is null)
            return Result.Failure<ProductDto>(Error.NotFound("Category.NotFound", "Product category not found."));

        if (!string.IsNullOrWhiteSpace(request.Barcode) &&
            await productRepository.ExistsByBarcodeAsync(request.Barcode.Trim(), null, ct))
        {
            return Result.Failure<ProductDto>(Error.Conflict("Product.BarcodeExists", "A product with this barcode already exists."));
        }

        var product = StoreProduct.Create(
            category.Id,
            request.CoreCatalogItemId,
            request.NameEn,
            request.NameAr,
            request.DescriptionEn,
            request.DescriptionAr,
            request.BrandName,
            request.ProductType,
            request.Barcode,
            request.DefaultPrice,
            request.Rating,
            request.ReviewsCount,
            request.ImageUrl,
            request.IsFeatured,
            request.DisplayRank);

        await productRepository.AddAsync(product, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(product, category));
    }

    public async Task<Result<ProductDto>> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken ct = default)
    {
        var product = await productRepository.GetByIdWithCategoryAsync(id, ct);
        if (product is null)
            return Result.Failure<ProductDto>(Error.NotFound("Product.NotFound", "Product not found."));

        var category = product.CategoryId == request.CategoryId
            ? product.Category
            : await categoryRepository.GetByIdAsync(request.CategoryId, ct);

        if (category is null)
            return Result.Failure<ProductDto>(Error.NotFound("Category.NotFound", "Product category not found."));

        if (!string.IsNullOrWhiteSpace(request.Barcode) &&
            await productRepository.ExistsByBarcodeAsync(request.Barcode.Trim(), product.Id, ct))
        {
            return Result.Failure<ProductDto>(Error.Conflict("Product.BarcodeExists", "A product with this barcode already exists."));
        }

        product.Update(
            category.Id,
            request.CoreCatalogItemId,
            request.NameEn,
            request.NameAr,
            request.DescriptionEn,
            request.DescriptionAr,
            request.BrandName,
            request.ProductType,
            request.Barcode,
            request.DefaultPrice,
            request.Rating,
            request.ReviewsCount,
            request.ImageUrl,
            request.IsFeatured,
            request.DisplayRank);

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(Map(product, category));
    }

    public async Task<Result<ProductDto>> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default)
    {
        var product = await productRepository.GetByIdWithCategoryAsync(id, ct);
        if (product is null)
            return Result.Failure<ProductDto>(Error.NotFound("Product.NotFound", "Product not found."));

        product.SetActive(isActive);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(product));
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var product = await productRepository.GetByIdWithCategoryAsync(id, ct);
        if (product is null)
            return Result.Failure(Error.NotFound("Product.NotFound", "Product not found."));

        product.SoftDelete();
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    private static ProductDto Map(StoreProduct p, ProductCategory? categoryOverride = null)
    {
        var cat = categoryOverride ?? p.Category;
        return new ProductDto(
            p.Id,
            p.CategoryId,
            cat.NameEn,
            cat.NameAr,
            cat.Slug,
            p.CoreCatalogItemId,
            p.NameEn,
            p.NameAr,
            p.DescriptionEn,
            p.DescriptionAr,
            p.BrandName,
            p.ProductType.ToString(),
            p.Barcode,
            p.DefaultPrice,
            p.Rating,
            p.ReviewsCount,
            p.ImageUrl,
            p.IsActive,
            p.IsFeatured,
            p.DisplayRank,
            p.CreatedAt,
            p.UpdatedAt);
    }
}
