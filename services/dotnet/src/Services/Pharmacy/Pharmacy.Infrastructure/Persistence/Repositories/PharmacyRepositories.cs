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
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<PharmacyBranch?> GetByAssignedStaffUserIdAsync(Guid staffUserId, CancellationToken ct = default)
        => db.PharmacyBranches
            .Include(x => x.Pharmacy)
            .FirstOrDefaultAsync(x => x.AssignedStaffUserId == staffUserId, ct);

    public async Task<IReadOnlyList<PharmacyBranch>> GetByPharmacyIdAsync(Guid pharmacyId, CancellationToken ct = default)
        => await db.PharmacyBranches
            .Where(x => x.PharmacyId == pharmacyId)
            .OrderBy(x => x.BranchName)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PharmacyBranch>> GetOperationalBranchesAsync(CancellationToken ct = default)
        => await db.PharmacyBranches
            .Include(x => x.Pharmacy)
            .AsNoTracking()
            .Where(b => b.IsActive &&
                        b.ApprovalStatus == PharmacyApprovalStatus.Approved &&
                        b.Pharmacy.IsActive &&
                        b.Pharmacy.ApprovalStatus == PharmacyApprovalStatus.Approved)
            .ToListAsync(ct);

    public async Task AddAsync(PharmacyBranch branch, CancellationToken ct = default)
        => await db.PharmacyBranches.AddAsync(branch, ct);
}
