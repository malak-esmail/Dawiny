using Dawiny.BuildingBlocks.Pagination;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;
using Pharmacy.Domain.Enums;
using PharmacyEntity = Pharmacy.Domain.Entities.Pharmacy;

namespace Pharmacy.Infrastructure.Persistence.Repositories;

public sealed class PharmacyRepository(PharmacyDbContext db) : IPharmacyRepository
{
    public Task<PharmacyEntity?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => db.Pharmacies.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<PharmacyEntity?> GetByIdWithBranchesAsync(Guid id, CancellationToken ct = default)
        => db.Pharmacies
            .Include(x => x.Branches)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<PharmacyEntity>> GetByOwnerIdAsync(Guid ownerUserId, CancellationToken ct = default)
        => await db.Pharmacies
            .Include(x => x.Branches)
            .Where(x => x.OwnerUserId == ownerUserId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);

    public async Task<PagedList<PharmacyEntity>> GetPagedAsync(
        PharmacyApprovalStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.Pharmacies.Include(x => x.Branches).AsNoTracking();
        if (status.HasValue)
            query = query.Where(x => x.ApprovalStatus == status.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedList<PharmacyEntity>(items, pageNumber, pageSize, total);
    }

    public Task<bool> ExistsByCommercialRegisterNoAsync(
        string commercialRegisterNo,
        Guid? excludePharmacyId = null,
        CancellationToken ct = default)
    {
        return db.Pharmacies.AnyAsync(
            x => x.CommercialRegisterNo == commercialRegisterNo &&
                 (!excludePharmacyId.HasValue || x.Id != excludePharmacyId.Value),
            ct);
    }

    public async Task AddAsync(PharmacyEntity pharmacy, CancellationToken ct = default)
        => await db.Pharmacies.AddAsync(pharmacy, ct);
}

public sealed class PharmacyBranchRepository(PharmacyDbContext db) : IPharmacyBranchRepository
{
    public Task<PharmacyBranch?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => db.PharmacyBranches.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<PharmacyBranch?> GetByIdWithPharmacyAsync(Guid id, CancellationToken ct = default)
        => db.PharmacyBranches
            .Include(x => x.Pharmacy)
            .Include(x => x.ExternalListings)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<PharmacyBranch?> GetByAssignedStaffUserIdAsync(Guid staffUserId, CancellationToken ct = default)
        => db.PharmacyBranches
            .Include(x => x.Pharmacy)
            .Include(x => x.ExternalListings)
            .FirstOrDefaultAsync(x => x.AssignedStaffUserId == staffUserId, ct);

    public async Task<IReadOnlyList<PharmacyBranch>> GetByPharmacyIdAsync(Guid pharmacyId, CancellationToken ct = default)
        => await db.PharmacyBranches
            .Include(x => x.ExternalListings)
            .Where(x => x.PharmacyId == pharmacyId)
            .OrderBy(x => x.BranchName)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PharmacyBranch>> GetOperationalBranchesAsync(CancellationToken ct = default)
        => await db.PharmacyBranches
            .Include(x => x.Pharmacy)
            .Include(x => x.ExternalListings)
            .AsNoTracking()
            .Where(b => b.IsActive &&
                        b.ApprovalStatus == PharmacyApprovalStatus.Approved &&
                        b.Pharmacy.IsActive &&
                        b.Pharmacy.ApprovalStatus == PharmacyApprovalStatus.Approved)
            .ToListAsync(ct);

    public async Task AddAsync(PharmacyBranch branch, CancellationToken ct = default)
        => await db.PharmacyBranches.AddAsync(branch, ct);
}

public sealed class ProductCategoryRepository(PharmacyDbContext db) : IProductCategoryRepository
{
    public Task<ProductCategory?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => db.ProductCategories.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<ProductCategory>> GetAllAsync(bool includeInactive = false, CancellationToken ct = default)
    {
        var query = db.ProductCategories.AsNoTracking();
        if (!includeInactive)
            query = query.Where(x => x.IsActive);

        return await query.OrderBy(x => x.NameEn).ToListAsync(ct);
    }

    public Task<bool> ExistsBySlugAsync(string slug, Guid? excludeCategoryId = null, CancellationToken ct = default)
        => db.ProductCategories.AnyAsync(
            x => x.Slug == slug && (!excludeCategoryId.HasValue || x.Id != excludeCategoryId.Value),
            ct);

    public Task<bool> HasActiveProductsAsync(Guid categoryId, CancellationToken ct = default)
        => db.StoreProducts.AnyAsync(x => x.CategoryId == categoryId, ct);

    public async Task AddAsync(ProductCategory category, CancellationToken ct = default)
        => await db.ProductCategories.AddAsync(category, ct);
}

public sealed class StoreProductRepository(PharmacyDbContext db) : IStoreProductRepository
{
    public Task<StoreProduct?> GetByIdWithCategoryAsync(Guid id, CancellationToken ct = default)
        => db.StoreProducts
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> ExistsByBarcodeAsync(string barcode, Guid? excludeProductId = null, CancellationToken ct = default)
        => db.StoreProducts.AnyAsync(
            x => x.Barcode == barcode && (!excludeProductId.HasValue || x.Id != excludeProductId.Value),
            ct);

    public async Task<PagedList<StoreProduct>> GetPagedAsync(
        Guid? categoryId,
        string? categorySlug,
        ProductType? productType,
        string? search,
        bool? suggestedOnly,
        bool includeInactive,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.StoreProducts
            .Include(x => x.Category)
            .AsNoTracking();

        if (!includeInactive)
            query = query.Where(x => x.IsActive && x.Category.IsActive);

        if (categoryId.HasValue)
            query = query.Where(x => x.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(categorySlug))
        {
            var normalizedSlug = categorySlug.Trim().ToLowerInvariant();
            query = query.Where(x => x.Category.Slug == normalizedSlug);
        }

        if (productType.HasValue)
            query = query.Where(x => x.ProductType == productType.Value);

        if (suggestedOnly == true)
            query = query.Where(x => x.IsFeatured);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.NameEn.ToLower().Contains(term) ||
                x.NameAr.ToLower().Contains(term) ||
                x.BrandName.ToLower().Contains(term) ||
                (x.Barcode != null && x.Barcode.ToLower().Contains(term)) ||
                (x.DescriptionEn != null && x.DescriptionEn.ToLower().Contains(term)) ||
                (x.DescriptionAr != null && x.DescriptionAr.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(ct);

        var orderedQuery = suggestedOnly == true
            ? query.OrderBy(x => x.DisplayRank).ThenBy(x => x.NameEn)
            : query.OrderByDescending(x => x.IsFeatured).ThenBy(x => x.DisplayRank).ThenBy(x => x.NameEn);

        var items = await orderedQuery
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedList<StoreProduct>(items, pageNumber, pageSize, total);
    }

    public async Task<IReadOnlyList<StoreProduct>> GetSuggestedAsync(int limit, CancellationToken ct = default)
        => await db.StoreProducts
            .Include(x => x.Category)
            .AsNoTracking()
            .Where(x => x.IsActive && x.Category.IsActive && x.IsFeatured)
            .OrderBy(x => x.DisplayRank)
            .ThenBy(x => x.NameEn)
            .Take(limit)
            .ToListAsync(ct);

    public async Task AddAsync(StoreProduct product, CancellationToken ct = default)
        => await db.StoreProducts.AddAsync(product, ct);
}

public sealed class BranchExternalListingRepository(PharmacyDbContext db) : IBranchExternalListingRepository
{
    public Task<BranchExternalListing?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => db.BranchExternalListings.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<BranchExternalListing?> GetByBranchAndProviderAsync(Guid branchId, string provider, CancellationToken ct = default)
        => db.BranchExternalListings.FirstOrDefaultAsync(
            x => x.BranchId == branchId && x.Provider.ToLower() == provider.ToLower(),
            ct);

    public async Task<IReadOnlyList<BranchExternalListing>> GetByBranchIdAsync(Guid branchId, CancellationToken ct = default)
        => await db.BranchExternalListings
            .AsNoTracking()
            .Where(x => x.BranchId == branchId)
            .OrderByDescending(x => x.UpdatedAt)
            .ToListAsync(ct);

    public async Task AddAsync(BranchExternalListing listing, CancellationToken ct = default)
        => await db.BranchExternalListings.AddAsync(listing, ct);
}

public sealed class BranchInventoryRepository(PharmacyDbContext db) : IBranchInventoryRepository
{
    public Task<BranchInventory?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default)
        => db.BranchInventories
            .Include(x => x.Product)
            .ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<BranchInventory?> GetByBranchAndProductAsync(Guid branchId, Guid productId, CancellationToken ct = default)
        => db.BranchInventories
            .Include(x => x.Product)
            .ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(x => x.BranchId == branchId && x.ProductId == productId, ct);

    public async Task<PagedList<BranchInventory>> GetPagedByBranchAsync(
        Guid branchId,
        Guid? categoryId,
        string? search,
        bool onlyAvailable,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.BranchInventories
            .Include(x => x.Product)
            .ThenInclude(p => p.Category)
            .AsNoTracking()
            .Where(x => x.BranchId == branchId);

        if (onlyAvailable)
        {
            query = query.Where(x =>
                x.IsAvailable &&
                x.StockQuantity - x.ReservedQuantity > 0 &&
                x.Product.IsActive &&
                x.Product.Category.IsActive);
        }

        if (categoryId.HasValue)
            query = query.Where(x => x.Product.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.ProductNameSnapshot.ToLower().Contains(term) ||
                x.Product.NameEn.ToLower().Contains(term) ||
                x.Product.NameAr.ToLower().Contains(term) ||
                x.Product.BrandName.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.Product.NameEn)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedList<BranchInventory>(items, pageNumber, pageSize, total);
    }

    public async Task AddAsync(BranchInventory item, CancellationToken ct = default)
        => await db.BranchInventories.AddAsync(item, ct);
}

public sealed class InventoryLogRepository(PharmacyDbContext db) : IInventoryLogRepository
{
    public async Task AddAsync(InventoryLog log, CancellationToken ct = default)
        => await db.InventoryLogs.AddAsync(log, ct);

    public async Task<PagedList<InventoryLog>> GetPagedByBranchAsync(
        Guid branchId,
        Guid? inventoryId,
        InventoryChangeType? changeType,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.InventoryLogs
            .Include(x => x.Inventory)
            .AsNoTracking()
            .Where(x => x.Inventory.BranchId == branchId);

        if (inventoryId.HasValue)
            query = query.Where(x => x.InventoryId == inventoryId.Value);

        if (changeType.HasValue)
            query = query.Where(x => x.ChangeType == changeType.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedList<InventoryLog>(items, pageNumber, pageSize, total);
    }
}
