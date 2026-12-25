using System.Text.Json;
using Dawiny.BuildingBlocks.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Pharmacy.Application.Abstractions;

namespace Pharmacy.Infrastructure.Clients;

public sealed class GooglePlacesListingClient(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<GooglePlacesListingClient> logger) : IExternalListingSyncClient
{
    public async Task<Result<ExternalPlaceMetadata>> FetchPlaceDetailsAsync(
        string provider,
        string externalPlaceId,
        CancellationToken ct = default)
    {
        if (!string.Equals(provider, "GoogleMaps", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(provider, "GooglePlaces", StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure<ExternalPlaceMetadata>(
                new Error("ExternalListing.UnsupportedProvider", $"Provider '{provider}' auto-sync is not configured yet. Use manual upsert or GoogleMaps.", StatusCodes.Status501NotImplemented));
        }

        var apiKey = configuration["ExternalListings:GooglePlacesApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return Result.Failure<ExternalPlaceMetadata>(
                new Error("ExternalListing.ProviderNotConfigured", "ExternalListings:GooglePlacesApiKey is not configured yet.", StatusCodes.Status501NotImplemented));
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://places.googleapis.com/v1/places/{Uri.EscapeDataString(externalPlaceId)}");
        request.Headers.Add("X-Goog-Api-Key", apiKey);
        request.Headers.Add("X-Goog-FieldMask", "id,rating,userRatingCount,googleMapsUri");

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error calling Google Places API for {PlaceId}.", externalPlaceId);
            return Result.Failure<ExternalPlaceMetadata>(
                new Error("ExternalListing.Unavailable", "External listing provider is currently unavailable.", StatusCodes.Status503ServiceUnavailable));
        }

        if (!response.IsSuccessStatusCode)
        {
            return Result.Failure<ExternalPlaceMetadata>(
                new Error("ExternalListing.FetchFailed", $"External provider returned status {(int)response.StatusCode}.", (int)response.StatusCode));
        }

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var rating = root.TryGetProperty("rating", out var r) && r.TryGetDecimal(out var dec) ? dec : (decimal?)null;
        var count = root.TryGetProperty("userRatingCount", out var c) && c.TryGetInt32(out var cnt) ? cnt : 0;
        var uri = root.TryGetProperty("googleMapsUri", out var u) ? u.GetString() : null;

        return Result.Success(new ExternalPlaceMetadata(externalPlaceId, uri, rating, count, DateTime.UtcNow));
    }
}
