namespace Pharmacy.Application.Features.ExternalListings.DTOs;

public sealed record UpsertExternalListingRequest(
    string Provider,
    string ExternalPlaceId,
    string? ExternalUrl,
    decimal? ExternalRating,
    int ExternalReviewCount);

public sealed record SyncExternalListingRequest(
    string Provider,
    string ExternalPlaceId);

public sealed record BranchExternalListingDto(
    Guid Id,
    Guid BranchId,
    string Provider,
    string ExternalPlaceId,
    string? ExternalUrl,
    decimal? ExternalRating,
    int ExternalReviewCount,
    DateTime? LastSyncedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt);
