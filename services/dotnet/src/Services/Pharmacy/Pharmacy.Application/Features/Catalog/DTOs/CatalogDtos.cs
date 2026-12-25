using Pharmacy.Domain.Enums;

namespace Pharmacy.Application.Features.Catalog.DTOs;

public sealed record CreateCategoryRequest(
    string NameEn,
    string NameAr,
    string Slug,
    string? ImageUrl);

public sealed record UpdateCategoryRequest(
    string NameEn,
    string NameAr,
    string Slug,
    string? ImageUrl);

public sealed record CategoryDto(
    Guid Id,
    string NameEn,
    string NameAr,
    string Slug,
    string? ImageUrl,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record CreateProductRequest(
    Guid CategoryId,
    Guid? CoreCatalogItemId,
    string NameEn,
    string NameAr,
    string? DescriptionEn,
    string? DescriptionAr,
    string BrandName,
    ProductType ProductType,
    string? Barcode,
    decimal DefaultPrice,
    decimal Rating,
    int ReviewsCount,
    string? ImageUrl,
    bool IsFeatured,
    int DisplayRank);

public sealed record UpdateProductRequest(
    Guid CategoryId,
    Guid? CoreCatalogItemId,
    string NameEn,
    string NameAr,
    string? DescriptionEn,
    string? DescriptionAr,
    string BrandName,
    ProductType ProductType,
    string? Barcode,
    decimal DefaultPrice,
    decimal Rating,
    int ReviewsCount,
    string? ImageUrl,
    bool IsFeatured,
    int DisplayRank);

public sealed record ProductDto(
    Guid Id,
    Guid CategoryId,
    string CategoryNameEn,
    string CategoryNameAr,
    string CategorySlug,
    Guid? CoreCatalogItemId,
    string NameEn,
    string NameAr,
    string? DescriptionEn,
    string? DescriptionAr,
    string BrandName,
    string ProductType,
    string? Barcode,
    decimal DefaultPrice,
    decimal Rating,
    int ReviewsCount,
    string? ImageUrl,
    bool IsActive,
    bool IsFeatured,
    int DisplayRank,
    DateTime CreatedAt,
    DateTime UpdatedAt);
