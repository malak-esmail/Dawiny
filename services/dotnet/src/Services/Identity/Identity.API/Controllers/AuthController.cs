using Asp.Versioning;
using FluentValidation;
using Identity.API.Extensions;
using Identity.Application.Features.Auth.DTOs;
using Identity.Application.Features.Auth.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Identity.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        [FromServices] IValidator<RegisterRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await authService.RegisterAsync(request, ct);
        return result.ToActionResult();
    }

    [HttpPost("register-pharmacy-owner")]
    public async Task<IActionResult> RegisterPharmacyOwner(
        [FromBody] RegisterRequest request,
        [FromServices] IValidator<RegisterRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await authService.RegisterPharmacyOwnerAsync(request, ct);
        return result.ToActionResult();
    }

    [Authorize(Roles = "PharmacyOwner,Admin")]
    [HttpPost("staff")]
    public async Task<IActionResult> CreateStaffUser(
        [FromBody] CreateStaffUserRequest request,
        [FromServices] IValidator<CreateStaffUserRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await authService.CreateStaffUserAsync(request, ct);
        return result.ToActionResult();
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        [FromServices] IValidator<LoginRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await authService.LoginAsync(request, ct);
        return result.ToActionResult();
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        var result = await authService.RefreshTokenAsync(request, ct);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
    {
        var result = await authService.LogoutAsync(request, ct);
        return result.ToActionResult();
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        var result = await authService.ForgotPasswordAsync(request, ct);
        return result.ToActionResult();
    }

    [HttpPost("resend-otp")]
    public async Task<IActionResult> ResendOtp([FromBody] ResendOtpRequest request, CancellationToken ct)
    {
        var result = await authService.ResendOtpAsync(request, ct);
        return result.ToActionResult();
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request, CancellationToken ct)
    {
        var result = await authService.VerifyOtpAsync(request, ct);
        return result.ToActionResult();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        [FromServices] IValidator<ResetPasswordRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await authService.ResetPasswordAsync(request, ct);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        [FromServices] IValidator<ChangePasswordRequest> validator,
        CancellationToken ct)
    {
        if (await validator.ValidateRequestAsync(request, ct) is { } invalid)
            return invalid;

        var result = await authService.ChangePasswordAsync(User.GetUserId(), request, ct);
        return result.ToActionResult();
    }

    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request, CancellationToken ct)
    {
        var result = await authService.GoogleLoginAsync(request, ct);
        return result.ToActionResult();
    }
}
