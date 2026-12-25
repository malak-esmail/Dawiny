using Dawiny.BuildingBlocks.Pagination;
using Pharmacy.Domain.Entities;
using Pharmacy.Domain.Enums;
using PharmacyEntity = Pharmacy.Domain.Entities.Pharmacy;

namespace Pharmacy.Application.Abstractions;

public interface IPharmacyRepository
{
    Task<PharmacyEntity?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<PharmacyEntity?> GetByIdWithBranchesAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<PharmacyEntity>> GetByOwnerIdAsync(Guid ownerUserId, CancellationToken ct = default);
    Task<PagedList<PharmacyEntity>> GetPagedAsync(PharmacyApprovalStatus? status, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<bool> ExistsByCommercialRegisterNoAsync(string commercialRegisterNo, Guid? excludePharmacyId = null, CancellationToken ct = default);
    Task AddAsync(PharmacyEntity pharmacy, CancellationToken ct = default);
}

public interface IPharmacyBranchRepository
{
    Task<PharmacyBranch?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<PharmacyBranch?> GetByIdWithPharmacyAsync(Guid id, CancellationToken ct = default);
    Task<PharmacyBranch?> GetByAssignedStaffUserIdAsync(Guid staffUserId, CancellationToken ct = default);
    Task<IReadOnlyList<PharmacyBranch>> GetByPharmacyIdAsync(Guid pharmacyId, CancellationToken ct = default);
    Task<IReadOnlyList<PharmacyBranch>> GetOperationalBranchesAsync(CancellationToken ct = default);
    Task AddAsync(PharmacyBranch branch, CancellationToken ct = default);
}

public interface IProductCategoryRepository
{
    Task<ProductCategory?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ProductCategory>> GetAllAsync(bool includeInactive = false, CancellationToken ct = default);
    Task<bool> ExistsBySlugAsync(string slug, Guid? excludeCategoryId = null, CancellationToken ct = default);
    Task<bool> HasActiveProductsAsync(Guid categoryId, CancellationToken ct = default);
    Task AddAsync(ProductCategory category, CancellationToken ct = default);
}

public interface IStoreProductRepository
{
    Task<StoreProduct?> GetByIdWithCategoryAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByBarcodeAsync(string barcode, Guid? excludeProductId = null, CancellationToken ct = default);
    Task<PagedList<StoreProduct>> GetPagedAsync(
        Guid? categoryId,
        string? categorySlug,
        ProductType? productType,
        string? search,
        bool? suggestedOnly,
        bool includeInactive,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);
    Task<IReadOnlyList<StoreProduct>> GetSuggestedAsync(int limit, CancellationToken ct = default);
    Task AddAsync(StoreProduct product, CancellationToken ct = default);
}

public interface IBranchExternalListingRepository
{
    Task<BranchExternalListing?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<BranchExternalListing?> GetByBranchAndProviderAsync(Guid branchId, string provider, CancellationToken ct = default);
    Task<IReadOnlyList<BranchExternalListing>> GetByBranchIdAsync(Guid branchId, CancellationToken ct = default);
    Task AddAsync(BranchExternalListing listing, CancellationToken ct = default);
}

public interface IBranchInventoryRepository
{
    Task<BranchInventory?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);
    Task<BranchInventory?> GetByBranchAndProductAsync(Guid branchId, Guid productId, CancellationToken ct = default);
    Task<PagedList<BranchInventory>> GetPagedByBranchAsync(
        Guid branchId,
        Guid? categoryId,
        string? search,
        bool onlyAvailable,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);
    Task AddAsync(BranchInventory item, CancellationToken ct = default);
}

public interface IInventoryLogRepository
{
    Task AddAsync(InventoryLog log, CancellationToken ct = default);
    Task<PagedList<InventoryLog>> GetPagedByBranchAsync(
        Guid branchId,
        Guid? inventoryId,
        InventoryChangeType? changeType,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
