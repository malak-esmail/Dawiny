using Dawiny.BuildingBlocks.Pagination;
using Dawiny.BuildingBlocks.Results;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Features.Inventories.DTOs;
using Pharmacy.Domain.Entities;
using Pharmacy.Domain.Enums;

namespace Pharmacy.Application.Features.Inventories.Services;

public interface IBranchInventoryService
{
    Task<Result<BranchInventoryDto>> AddItemAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        Guid branchId,
        AddBranchInventoryRequest request,
        CancellationToken ct = default);

    Task<Result<BranchInventoryDto>> UpdateItemAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        Guid branchId,
        Guid inventoryId,
        UpdateBranchInventoryRequest request,
        CancellationToken ct = default);

    Task<Result> DeleteItemAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        Guid branchId,
        Guid inventoryId,
        CancellationToken ct = default);

    Task<Result<PagedList<BranchInventoryDto>>> GetForManagementAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        Guid branchId,
        Guid? categoryId = null,
        string? search = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken ct = default);

    Task<Result<PagedList<BranchInventoryDto>>> GetPublicForBranchAsync(
        Guid branchId,
        Guid? categoryId = null,
        string? search = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken ct = default);

    Task<Result<PagedList<InventoryLogDto>>> GetLogsAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        Guid branchId,
        Guid? inventoryId = null,
        InventoryChangeType? changeType = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken ct = default);
}

public sealed class BranchInventoryService(
    IPharmacyBranchRepository branchRepository,
    IStoreProductRepository productRepository,
    IBranchInventoryRepository inventoryRepository,
    IInventoryLogRepository inventoryLogRepository,
    IUnitOfWork unitOfWork) : IBranchInventoryService
{
    public async Task<Result<BranchInventoryDto>> AddItemAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        Guid branchId,
        AddBranchInventoryRequest request,
        CancellationToken ct = default)
    {
        var access = await VerifyManagementAccessAsync(callerUserId, isOwner, isStaff, branchId, ct);
        if (access.IsFailure)
            return Result.Failure<BranchInventoryDto>(access.Error);

        var product = await productRepository.GetByIdWithCategoryAsync(request.ProductId, ct);
        if (product is null || !product.IsActive || !product.Category.IsActive)
            return Result.Failure<BranchInventoryDto>(Error.NotFound("Product.NotFound", "Store product not found or inactive."));

        var existing = await inventoryRepository.GetByBranchAndProductAsync(branchId, product.Id, ct);
        if (existing is not null)
            return Result.Failure<BranchInventoryDto>(Error.Conflict("Inventory.ProductAlreadyExists", "Product already exists in this branch inventory."));

        if (request.StockQuantity == 0 && request.IsAvailable == true)
            return Result.Failure<BranchInventoryDto>(Error.Validation("Inventory.OutOfStockCannotEnable", "Item cannot be marked available when stock quantity is 0."));

        var effectivePrice = request.Price ?? product.DefaultPrice;
        var item = BranchInventory.Create(
            branchId,
            product.Id,
            product.NameEn,
            effectivePrice,
            request.StockQuantity,
            request.IsAvailable);

        await inventoryRepository.AddAsync(item, ct);

        var log = InventoryLog.Create(
            item.Id,
            item.StockQuantity,
            item.StockQuantity,
            InventoryChangeType.InitialStock,
            InventoryChangeSource.Dashboard,
            callerUserId);
        await inventoryLogRepository.AddAsync(log, ct);

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(Map(item, product));
    }

    public async Task<Result<BranchInventoryDto>> UpdateItemAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        Guid branchId,
        Guid inventoryId,
        UpdateBranchInventoryRequest request,
        CancellationToken ct = default)
    {
        var access = await VerifyManagementAccessAsync(callerUserId, isOwner, isStaff, branchId, ct);
        if (access.IsFailure)
            return Result.Failure<BranchInventoryDto>(access.Error);

        var item = await inventoryRepository.GetByIdWithDetailsAsync(inventoryId, ct);
        if (item is null || item.BranchId != branchId)
            return Result.Failure<BranchInventoryDto>(Error.NotFound("Inventory.NotFound", "Inventory item not found."));

        if (request.StockQuantity < item.ReservedQuantity)
            return Result.Failure<BranchInventoryDto>(Error.Validation("Inventory.StockBelowReserved", "Stock quantity cannot be lower than currently reserved quantity."));

        if (request.StockQuantity - item.ReservedQuantity == 0 && request.IsAvailable == true)
            return Result.Failure<BranchInventoryDto>(Error.Validation("Inventory.OutOfStockCannotEnable", "Item cannot be marked available when available quantity is 0."));

        var oldStock = item.StockQuantity;
        var effectivePrice = request.Price ?? item.Price;
        item.UpdateInventory(effectivePrice, request.StockQuantity, request.IsAvailable);

        var delta = item.StockQuantity - oldStock;
        if (delta != 0)
        {
            var changeType = delta > 0
                ? InventoryChangeType.ManualRestock
                : InventoryChangeType.ManualAdjustment;

            var log = InventoryLog.Create(
                item.Id,
                delta,
                item.StockQuantity,
                changeType,
                InventoryChangeSource.Dashboard,
                callerUserId);
            await inventoryLogRepository.AddAsync(log, ct);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(Map(item, item.Product));
    }

    public async Task<Result> DeleteItemAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        Guid branchId,
        Guid inventoryId,
        CancellationToken ct = default)
    {
        var access = await VerifyManagementAccessAsync(callerUserId, isOwner, isStaff, branchId, ct);
        if (access.IsFailure)
            return Result.Failure(access.Error);

        var item = await inventoryRepository.GetByIdWithDetailsAsync(inventoryId, ct);
        if (item is null || item.BranchId != branchId)
            return Result.Failure(Error.NotFound("Inventory.NotFound", "Inventory item not found."));

        if (item.ReservedQuantity > 0)
            return Result.Failure(Error.Conflict("Inventory.HasReservations", "Cannot delete an inventory item that has active order reservations."));

        item.SoftDelete();
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    public async Task<Result<PagedList<BranchInventoryDto>>> GetForManagementAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        Guid branchId,
        Guid? categoryId = null,
        string? search = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var access = await VerifyManagementAccessAsync(callerUserId, isOwner, isStaff, branchId, ct);
        if (access.IsFailure)
            return Result.Failure<PagedList<BranchInventoryDto>>(access.Error);

        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var page = await inventoryRepository.GetPagedByBranchAsync(
            branchId, categoryId, search, onlyAvailable: false, pageNumber, pageSize, ct);

        return Result.Success(new PagedList<BranchInventoryDto>(
            page.Items.Select(x => Map(x, x.Product)).ToList(),
            page.PageNumber,
            page.PageSize,
            page.TotalCount));
    }

    public async Task<Result<PagedList<BranchInventoryDto>>> GetPublicForBranchAsync(
        Guid branchId,
        Guid? categoryId = null,
        string? search = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var branch = await branchRepository.GetByIdWithPharmacyAsync(branchId, ct);
        if (branch is null ||
            branch.Pharmacy.ApprovalStatus != PharmacyApprovalStatus.Approved ||
            !branch.Pharmacy.IsActive ||
            branch.ApprovalStatus != PharmacyApprovalStatus.Approved ||
            !branch.IsActive)
        {
            return Result.Failure<PagedList<BranchInventoryDto>>(Error.NotFound("Branch.NotFound", "Pharmacy branch not found."));
        }

        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var page = await inventoryRepository.GetPagedByBranchAsync(
            branchId, categoryId, search, onlyAvailable: true, pageNumber, pageSize, ct);

        return Result.Success(new PagedList<BranchInventoryDto>(
            page.Items.Select(x => Map(x, x.Product)).ToList(),
            page.PageNumber,
            page.PageSize,
            page.TotalCount));
    }

    public async Task<Result<PagedList<InventoryLogDto>>> GetLogsAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        Guid branchId,
        Guid? inventoryId = null,
        InventoryChangeType? changeType = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var access = await VerifyManagementAccessAsync(callerUserId, isOwner, isStaff, branchId, ct);
        if (access.IsFailure)
            return Result.Failure<PagedList<InventoryLogDto>>(access.Error);

        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var page = await inventoryLogRepository.GetPagedByBranchAsync(
            branchId, inventoryId, changeType, pageNumber, pageSize, ct);

        return Result.Success(new PagedList<InventoryLogDto>(
            page.Items.Select(MapLog).ToList(),
            page.PageNumber,
            page.PageSize,
            page.TotalCount));
    }

    private async Task<Result<PharmacyBranch>> VerifyManagementAccessAsync(
        Guid callerUserId,
        bool isOwner,
        bool isStaff,
        Guid branchId,
        CancellationToken ct)
    {
        var branch = await branchRepository.GetByIdWithPharmacyAsync(branchId, ct);
        if (branch is null)
            return Result.Failure<PharmacyBranch>(Error.NotFound("Branch.NotFound", "Pharmacy branch not found."));

        if (isOwner && branch.Pharmacy.OwnerUserId == callerUserId)
            return Result.Success(branch);

        if (isStaff && branch.AssignedStaffUserId == callerUserId)
            return Result.Success(branch);

        return Result.Failure<PharmacyBranch>(Error.Forbidden("Branch.Forbidden", "You do not have permission to manage inventory for this branch."));
    }

    private static BranchInventoryDto Map(BranchInventory item, StoreProduct product) => new(
        item.Id,
        item.BranchId,
        item.ProductId,
        item.ProductNameSnapshot,
        product.NameEn,
        product.NameAr,
        product.DescriptionEn,
        product.BrandName,
        product.ProductType.ToString(),
        product.Category?.NameEn ?? string.Empty,
        product.ImageUrl,
        item.Price,
        product.DefaultPrice,
        item.StockQuantity,
        item.ReservedQuantity,
        item.AvailableQuantity,
        item.IsAvailable,
        item.CreatedAt,
        item.UpdatedAt);

    private static InventoryLogDto MapLog(InventoryLog l) => new(
        l.Id,
        l.InventoryId,
        l.Inventory?.ProductId ?? Guid.Empty,
        l.Inventory?.ProductNameSnapshot ?? string.Empty,
        l.ChangeQuantity,
        l.StockAfter,
        l.ChangeType.ToString(),
        l.Source.ToString(),
        l.ActorUserId,
        l.OrderId,
        l.CreatedAt);
}
