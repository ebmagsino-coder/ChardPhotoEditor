using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Domain;
using Dapper;

namespace ChardPhotoEditor.Infrastructure.Persistence;

public sealed class EditHistoryRepository : IEditHistoryRepository
{
    private readonly SqlConnectionFactory _db;

    public EditHistoryRepository(SqlConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<EditHistoryEntry>> GetHistoryAsync(Guid photoId, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        var entries = await conn.QueryAsync<EditHistoryEntry>(
            "SELECT EntryId, PhotoId, SequenceNumber, ChangeType, DeltaPayload, CreatedAt, IsCurrentPosition FROM EditHistoryEntries WHERE PhotoId = @PhotoId ORDER BY SequenceNumber ASC",
            new { PhotoId = photoId });
        return entries.ToList();
    }

    public async Task AppendAsync(EditHistoryEntry entry, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        // Un-mark previous current position
        await conn.ExecuteAsync(
            "UPDATE EditHistoryEntries SET IsCurrentPosition = 0 WHERE PhotoId = @PhotoId AND IsCurrentPosition = 1",
            new { entry.PhotoId });

        await conn.ExecuteAsync(
            @"INSERT INTO EditHistoryEntries (EntryId, PhotoId, SequenceNumber, ChangeType, DeltaPayload, CreatedAt, IsCurrentPosition)
              VALUES (@EntryId, @PhotoId, @SequenceNumber, @ChangeType, @DeltaPayload, @CreatedAt, @IsCurrentPosition)",
            entry);
    }

    public async Task TruncateAfterAsync(Guid photoId, int sequenceNumber, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync(
            "DELETE FROM EditHistoryEntries WHERE PhotoId = @PhotoId AND SequenceNumber > @Seq",
            new { PhotoId = photoId, Seq = sequenceNumber });
    }

    public async Task SetCurrentPositionAsync(Guid photoId, int? sequenceNumber, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        // Clear all current-position flags for this photo
        await conn.ExecuteAsync(
            "UPDATE EditHistoryEntries SET IsCurrentPosition = 0 WHERE PhotoId = @PhotoId",
            new { PhotoId = photoId });

        if (sequenceNumber is not null)
        {
            await conn.ExecuteAsync(
                "UPDATE EditHistoryEntries SET IsCurrentPosition = 1 WHERE PhotoId = @PhotoId AND SequenceNumber = @Seq",
                new { PhotoId = photoId, Seq = sequenceNumber.Value });
        }
    }
}
