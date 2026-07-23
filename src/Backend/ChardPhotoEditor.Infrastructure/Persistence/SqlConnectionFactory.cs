using Microsoft.Data.SqlClient;

namespace ChardPhotoEditor.Infrastructure.Persistence;

/// <summary>
/// Creates SqlConnection instances with the configured connection string (Encrypt=True per SECURITY-01).
/// Wrapped by the retry decorator (nfr-design-patterns.md: 3 attempts, 200ms backoff) at a higher level.
/// </summary>
public sealed class SqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    public SqlConnection Create() => new(_connectionString);
}
