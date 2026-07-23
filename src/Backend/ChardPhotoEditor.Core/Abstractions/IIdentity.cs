namespace ChardPhotoEditor.Core.Abstractions;

public sealed record LoginResult(bool Success, string? SessionToken, string? ErrorMessage);

public interface IIdentity
{
    Task<Guid> RegisterAsync(string email, string password, CancellationToken ct = default);
    Task<LoginResult> LoginAsync(string email, string password, CancellationToken ct = default);
    Task LogoutAsync(string sessionToken, CancellationToken ct = default);
    Task<Guid?> ValidateSessionAsync(string sessionToken, CancellationToken ct = default);
}
