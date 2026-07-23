using ChardPhotoEditor.Core.Abstractions;

namespace ChardPhotoEditor.Infrastructure.Security;

/// <summary>
/// BCrypt-based password hasher (SECURITY-12: adaptive hashing, per-password salt).
/// </summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    public string Hash(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, workFactor: WorkFactor);

    public bool Verify(string password, string hash) =>
        BCrypt.Net.BCrypt.Verify(password, hash);
}
