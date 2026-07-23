using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Core.Abstractions;

public interface IEditHistoryRepository
{
    /// <summary>All history entries for a photo, in ascending SequenceNumber order.</summary>
    Task<IReadOnlyList<EditHistoryEntry>> GetHistoryAsync(Guid photoId, CancellationToken ct = default);

    /// <summary>Appends a new entry, marking it as the current position, and un-marks the previous current entry.</summary>
    Task AppendAsync(EditHistoryEntry entry, CancellationToken ct = default);

    /// <summary>Removes all entries with SequenceNumber greater than the given value (BR7.4 truncate-on-diverge).</summary>
    Task TruncateAfterAsync(Guid photoId, int sequenceNumber, CancellationToken ct = default);

    /// <summary>Moves the IsCurrentPosition marker to the entry with the given sequence number (or to "before all entries" if null).</summary>
    Task SetCurrentPositionAsync(Guid photoId, int? sequenceNumber, CancellationToken ct = default);
}
