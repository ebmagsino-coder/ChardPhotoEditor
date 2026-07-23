using System.Text.Json;
using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Domain;
using Dapper;

namespace ChardPhotoEditor.Infrastructure.Persistence;

public sealed class PhotoRepository : IPhotoRepository
{
    private readonly SqlConnectionFactory _db;

    public PhotoRepository(SqlConnectionFactory db) => _db = db;

    public async Task<Photo?> GetByIdAsync(Guid photoId, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        var row = await conn.QuerySingleOrDefaultAsync<PhotoRow>(
            "SELECT PhotoId, OwnerUserId, OriginalImageData, OriginalContentType, OriginalFileName, UploadedAt, ThumbnailData, CurrentEditStateJson FROM Photos WHERE PhotoId = @PhotoId",
            new { PhotoId = photoId });
        return row?.ToDomain();
    }

    public async Task<IReadOnlyList<Photo>> ListByOwnerAsync(Guid ownerUserId, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        var rows = await conn.QueryAsync<PhotoRow>(
            "SELECT PhotoId, OwnerUserId, OriginalImageData, OriginalContentType, OriginalFileName, UploadedAt, ThumbnailData, CurrentEditStateJson FROM Photos WHERE OwnerUserId = @OwnerUserId ORDER BY UploadedAt DESC",
            new { OwnerUserId = ownerUserId });
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task AddAsync(Photo photo, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync(
            @"INSERT INTO Photos (PhotoId, OwnerUserId, OriginalImageData, OriginalContentType, OriginalFileName, UploadedAt, ThumbnailData, CurrentEditStateJson)
              VALUES (@PhotoId, @OwnerUserId, @OriginalImageData, @OriginalContentType, @OriginalFileName, @UploadedAt, @ThumbnailData, @CurrentEditStateJson)",
            PhotoRow.FromDomain(photo));
    }

    public async Task UpdateCurrentEditStateAsync(Guid photoId, EditState newState, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        var json = JsonSerializer.Serialize(newState);
        await conn.ExecuteAsync(
            "UPDATE Photos SET CurrentEditStateJson = @Json WHERE PhotoId = @PhotoId",
            new { PhotoId = photoId, Json = json });
    }

    public async Task DeleteAsync(Guid photoId, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        // Cascade: delete history entries first (FK), then the photo.
        await conn.ExecuteAsync("DELETE FROM EditHistoryEntries WHERE PhotoId = @PhotoId", new { PhotoId = photoId });
        await conn.ExecuteAsync("DELETE FROM Photos WHERE PhotoId = @PhotoId", new { PhotoId = photoId });
    }

    /// <summary>Internal DTO for Dapper mapping (flat columns, JSON for EditState).</summary>
    private sealed class PhotoRow
    {
        public Guid PhotoId { get; init; }
        public Guid OwnerUserId { get; init; }
        public byte[] OriginalImageData { get; init; } = [];
        public string OriginalContentType { get; init; } = "";
        public string OriginalFileName { get; init; } = "";
        public DateTimeOffset UploadedAt { get; init; }
        public byte[] ThumbnailData { get; init; } = [];
        public string? CurrentEditStateJson { get; init; }

        public Photo ToDomain() => new()
        {
            PhotoId = PhotoId,
            OwnerUserId = OwnerUserId,
            OriginalImageData = OriginalImageData,
            OriginalContentType = OriginalContentType,
            OriginalFileName = OriginalFileName,
            UploadedAt = UploadedAt,
            ThumbnailData = ThumbnailData,
            CurrentEditState = string.IsNullOrEmpty(CurrentEditStateJson)
                ? EditState.Default
                : JsonSerializer.Deserialize<EditState>(CurrentEditStateJson) ?? EditState.Default
        };

        public static PhotoRow FromDomain(Photo p) => new()
        {
            PhotoId = p.PhotoId,
            OwnerUserId = p.OwnerUserId,
            OriginalImageData = p.OriginalImageData,
            OriginalContentType = p.OriginalContentType,
            OriginalFileName = p.OriginalFileName,
            UploadedAt = p.UploadedAt,
            ThumbnailData = p.ThumbnailData,
            CurrentEditStateJson = JsonSerializer.Serialize(p.CurrentEditState)
        };
    }
}
