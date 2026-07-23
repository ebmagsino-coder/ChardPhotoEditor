using ChardPhotoEditor.Core.Abstractions;

namespace ChardPhotoEditor.Core.Services;

/// <summary>
/// Thin orchestration wrapper over the Identity component (per application-design/services.md).
/// </summary>
public sealed class IdentityService
{
    private readonly IIdentity _identity;

    public IdentityService(IIdentity identity)
    {
        _identity = identity;
    }

    public Task<Guid> RegisterAsync(string email, string password, CancellationToken ct = default) =>
        _identity.RegisterAsync(email, password, ct);

    public Task<LoginResult> LoginAsync(string email, string password, CancellationToken ct = default) =>
        _identity.LoginAsync(email, password, ct);

    public Task LogoutAsync(string sessionToken, CancellationToken ct = default) =>
        _identity.LogoutAsync(sessionToken, ct);

    public Task<Guid?> ValidateSessionAsync(string sessionToken, CancellationToken ct = default) =>
        _identity.ValidateSessionAsync(sessionToken, ct);
}
