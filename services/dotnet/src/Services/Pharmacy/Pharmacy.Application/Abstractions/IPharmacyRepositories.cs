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

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
