namespace ChardPhotoEditor.Core.Abstractions;

/// <summary>Adaptive password hashing abstraction. Implemented in Infrastructure using BCrypt (SECURITY-12).</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}
