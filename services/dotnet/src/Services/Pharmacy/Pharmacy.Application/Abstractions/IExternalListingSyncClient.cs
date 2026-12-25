using Dawiny.BuildingBlocks.Results;

namespace Pharmacy.Application.Abstractions;

public sealed record ExternalPlaceMetadata(
    string ExternalPlaceId,
    string? ExternalUrl,
    decimal? Rating,
    int ReviewCount,
    DateTime SyncedAt);

public interface IExternalListingSyncClient
{
    Task<Result<ExternalPlaceMetadata>> FetchPlaceDetailsAsync(
        string provider,
        string externalPlaceId,
        CancellationToken ct = default);
}
