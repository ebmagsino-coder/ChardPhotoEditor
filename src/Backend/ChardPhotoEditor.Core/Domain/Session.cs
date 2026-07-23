namespace ChardPhotoEditor.Core.Domain;

/// <summary>
/// A custom session/token record (per NFR Requirements decision: custom-built auth,
/// not ASP.NET Core Identity). Sliding 7-day expiration per BR10.1.
/// </summary>
public sealed record Session
{
    public required string Token { get; init; }
    public Guid UserId { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
}
