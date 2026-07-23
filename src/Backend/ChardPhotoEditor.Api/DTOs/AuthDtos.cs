using System.ComponentModel.DataAnnotations;

namespace ChardPhotoEditor.Api.DTOs;

public sealed record RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MinLength(8), MaxLength(128)]
    public required string Password { get; init; }
}

public sealed record LoginRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MaxLength(128)]
    public required string Password { get; init; }
}

public sealed record LoginResponse(string Token);

public sealed record RegisterResponse(Guid UserId);
