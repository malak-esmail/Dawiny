using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Dawiny.BuildingBlocks.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Pharmacy.Application.Abstractions;

namespace Pharmacy.Infrastructure.Clients;

public sealed class IdentityServiceClient(
    HttpClient httpClient,
    IHttpContextAccessor httpContextAccessor,
    ILogger<IdentityServiceClient> logger) : IIdentityServiceClient
{
    public async Task<Result<CreatedBranchStaffDto>> CreateBranchStaffAsync(
        CreateBranchStaffRequest request,
        CancellationToken ct = default)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "api/v1/auth/staff")
        {
            Content = JsonContent.Create(request)
        };

        var authHeader = httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(authHeader) &&
            AuthenticationHeaderValue.TryParse(authHeader, out var parsedHeader))
        {
            message.Headers.Authorization = parsedHeader;
        }

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(message, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed calling Identity.API to create branch staff user.");
            return Result.Failure<CreatedBranchStaffDto>(
                new Error("Identity.Unavailable", "Identity service is currently unavailable.", StatusCodes.Status503ServiceUnavailable));
        }

        if (response.IsSuccessStatusCode)
        {
            var created = await response.Content.ReadFromJsonAsync<CreatedBranchStaffDto>(cancellationToken: ct);
            return created is not null
                ? Result.Success(created)
                : Result.Failure<CreatedBranchStaffDto>(new Error("Identity.InvalidResponse", "Empty response from Identity service.", StatusCodes.Status502BadGateway));
        }

        var error = await ReadProblemAsync(response, ct);
        return Result.Failure<CreatedBranchStaffDto>(error);
    }

    private static async Task<Error> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var status = (int)response.StatusCode;
        try
        {
            var json = await response.Content.ReadAsStringAsync(ct);
            if (!string.IsNullOrWhiteSpace(json))
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                var code = root.TryGetProperty("title", out var t) ? t.GetString() : null;
                var detail = root.TryGetProperty("detail", out var d) ? d.GetString() : null;
                if (!string.IsNullOrWhiteSpace(code) || !string.IsNullOrWhiteSpace(detail))
                    return new Error(code ?? "Identity.RequestFailed", detail ?? "Staff user creation failed.", status);
            }
        }
        catch
        {
            // Fall through to generic status error
        }

        return new Error("Identity.RequestFailed", $"Identity service returned status {status}.", status);
    }
}
