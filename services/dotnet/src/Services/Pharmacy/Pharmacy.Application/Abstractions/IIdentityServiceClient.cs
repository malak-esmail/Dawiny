using Dawiny.BuildingBlocks.Results;

namespace Pharmacy.Application.Abstractions;

public sealed record CreateBranchStaffRequest(
    string FullName,
    string Email,
    string? PhoneNumber,
    string Password);

public sealed record CreatedBranchStaffDto(
    Guid UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role);

public interface IIdentityServiceClient
{
    Task<Result<CreatedBranchStaffDto>> CreateBranchStaffAsync(
        CreateBranchStaffRequest request,
        CancellationToken ct = default);
}
