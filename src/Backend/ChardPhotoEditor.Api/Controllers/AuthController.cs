using ChardPhotoEditor.Api.DTOs;
using ChardPhotoEditor.Api.Middleware;
using ChardPhotoEditor.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChardPhotoEditor.Api.Controllers;

/// <summary>
/// Authentication endpoints (AUTH-1, AUTH-2). Public — exempt from auth middleware.
/// </summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IdentityService _identity;

    public AuthController(IdentityService identity) => _identity = identity;

    /// <summary>Register a new user account (AUTH-1).</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var userId = await _identity.RegisterAsync(request.Email, request.Password, ct);
        return Created("", new RegisterResponse(userId));
    }

    /// <summary>Log in with email and password (AUTH-2).</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await _identity.LoginAsync(request.Email, request.Password, ct);
        if (!result.Success)
            return Unauthorized(new { error = result.ErrorMessage });

        return Ok(new LoginResponse(result.SessionToken!));
    }

    /// <summary>Log out / invalidate the current session (AUTH-2).</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var token = HttpContext.GetSessionToken();
        await _identity.LogoutAsync(token, ct);
        return NoContent();
    }
}
