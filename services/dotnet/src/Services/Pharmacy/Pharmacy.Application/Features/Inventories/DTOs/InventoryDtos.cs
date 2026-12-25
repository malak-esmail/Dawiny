namespace Pharmacy.Application.Features.Inventories.DTOs;

public sealed record AddBranchInventoryRequest(
    Guid ProductId,
    decimal? Price,
    int StockQuantity,
    bool? IsAvailable = null);

public sealed record UpdateBranchInventoryRequest(
    decimal? Price,
    int StockQuantity,
    bool? IsAvailable = null);

public sealed record BranchInventoryDto(
    Guid Id,
    Guid BranchId,
    Guid ProductId,
    string ProductNameSnapshot,
    string ProductNameEn,
    string ProductNameAr,
    string? DescriptionEn,
    string BrandName,
    string ProductType,
    string CategoryNameEn,
    string? ImageUrl,
    decimal Price,
    decimal DefaultProductPrice,
    int StockQuantity,
    int ReservedQuantity,
    int AvailableQuantity,
    bool IsAvailable,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record InventoryLogDto(
    Guid Id,
    Guid InventoryId,
    Guid ProductId,
    string ProductNameSnapshot,
    int ChangeQuantity,
    int StockAfter,
    string ChangeType,
    string Source,
    Guid? ActorUserId,
    Guid? OrderId,
    DateTime CreatedAt);
