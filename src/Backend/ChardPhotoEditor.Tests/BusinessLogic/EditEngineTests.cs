using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.BusinessLogic;
using ChardPhotoEditor.Core.Domain;
using FsCheck;
using FsCheck.Xunit;

namespace ChardPhotoEditor.Tests.BusinessLogic;

/// <summary>
/// Example-based and property-based tests for the EditEngine component.
/// Covers BR1-BR7 business rules and PBT-01 properties:
/// - Preset partial-overwrite invariants (crop/rotation/flip untouched)
/// - Undo/Redo inverse round-trip
/// - Reset idempotence
/// </summary>
public sealed class EditEngineTests
{
    // --- Helper: in-memory test doubles ---

    private static (EditEngine engine, InMemoryPhotoRepo photos, InMemoryEditHistoryRepo history, InMemoryPresetRepo presets) CreateEngine()
    {
        var photos = new InMemoryPhotoRepo();
        var history = new InMemoryEditHistoryRepo();
        var presets = new InMemoryPresetRepo();
        var engine = new EditEngine(photos, history, presets);
        return (engine, photos, history, presets);
    }

    private static Guid SetupPhoto(InMemoryPhotoRepo photos)
    {
        var photoId = Guid.NewGuid();
        photos.Store[photoId] = new Photo
        {
            PhotoId = photoId,
            OwnerUserId = Guid.NewGuid(),
            OriginalImageData = [0xFF, 0xD8, 0xFF], // dummy JPEG
            OriginalContentType = "image/jpeg",
            OriginalFileName = "test.jpg",
            ThumbnailData = [0x01],
            CurrentEditState = EditState.Default
        };
        return photoId;
    }

    // --- Example-based tests ---

    [Fact]
    public async Task SetAdjustment_ClampsValue_StoresResult()
    {
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        var result = await engine.SetAdjustmentAsync(photoId, AdjustmentType.Exposure, 150);

        Assert.Equal(100, result.Adjustments[AdjustmentType.Exposure]); // clamped to 100
    }

    [Fact]
    public async Task SetAdjustment_ThenUndo_RestoresOriginal()
    {
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Contrast, 42);
        var undone = await engine.UndoAsync(photoId);

        Assert.Equal(0, undone.Adjustments[AdjustmentType.Contrast]);
    }

    [Fact]
    public async Task Undo_ThenRedo_RestoresState()
    {
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Saturation, 75);
        await engine.UndoAsync(photoId);
        var redone = await engine.RedoAsync(photoId);

        Assert.Equal(75, redone.Adjustments[AdjustmentType.Saturation]);
    }

    [Fact]
    public async Task RevertToOriginal_ThenUndo_RestoresPreRevertState()
    {
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Brightness, 30);
        await engine.RevertToOriginalAsync(photoId);
        var undone = await engine.UndoAsync(photoId);

        Assert.Equal(30, undone.Adjustments[AdjustmentType.Brightness]);
    }

    [Fact]
    public async Task ApplyPreset_NeverMutatesManualAdjustments()
    {
        // Per approved change: applying a preset never overwrites the manual
        // Adjustments dictionary. It only records AppliedPresetId + PresetIntensity;
        // the preset's visual effect is applied at render time only.
        var (engine, photos, _, presets) = CreateEngine();
        var photoId = SetupPhoto(photos);
        var presetId = Guid.NewGuid();

        presets.Store[presetId] = new Preset
        {
            PresetId = presetId,
            Name = "Warm",
            IsBuiltIn = true,
            OwnerUserId = null,
            AdjustmentValues = new Dictionary<AdjustmentType, double>
            {
                [AdjustmentType.Temperature] = 60
            },
            CreatedAt = DateTimeOffset.UtcNow
        };

        // Set exposure manually first
        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Exposure, 25);

        // Apply preset that defines Temperature
        var result = await engine.ApplyPresetAsync(photoId, presetId);

        Assert.Equal(0, result.Adjustments[AdjustmentType.Temperature]); // manual value untouched (still default)
        Assert.Equal(25, result.Adjustments[AdjustmentType.Exposure]); // manual value untouched
        Assert.Equal(presetId, result.AppliedPresetId);
        Assert.Equal(100, result.PresetIntensity); // defaults to full strength
    }

    [Fact]
    public async Task SetPresetIntensity_ChangesIntensityWithoutTouchingAdjustments()
    {
        var (engine, photos, _, presets) = CreateEngine();
        var photoId = SetupPhoto(photos);
        var presetId = Guid.NewGuid();

        presets.Store[presetId] = new Preset
        {
            PresetId = presetId,
            Name = "Warm",
            IsBuiltIn = true,
            OwnerUserId = null,
            AdjustmentValues = new Dictionary<AdjustmentType, double> { [AdjustmentType.Temperature] = 60 },
            CreatedAt = DateTimeOffset.UtcNow
        };

        await engine.ApplyPresetAsync(photoId, presetId);
        var result = await engine.SetPresetIntensityAsync(photoId, 40);

        Assert.Equal(40, result.PresetIntensity);
        Assert.Equal(0, result.Adjustments[AdjustmentType.Temperature]); // still untouched
    }

    [Fact]
    public async Task SetPresetIntensity_WithoutAppliedPreset_Throws()
    {
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        await Assert.ThrowsAsync<ValidationException>(() => engine.SetPresetIntensityAsync(photoId, 50));
    }

    [Fact]
    public async Task SetPresetIntensity_OutOfRange_Clamps()
    {
        var (engine, photos, _, presets) = CreateEngine();
        var photoId = SetupPhoto(photos);
        var presetId = Guid.NewGuid();
        presets.Store[presetId] = new Preset
        {
            PresetId = presetId, Name = "P", IsBuiltIn = true, OwnerUserId = null,
            AdjustmentValues = new Dictionary<AdjustmentType, double>(), CreatedAt = DateTimeOffset.UtcNow
        };
        await engine.ApplyPresetAsync(photoId, presetId);

        var over = await engine.SetPresetIntensityAsync(photoId, 150);
        Assert.Equal(100, over.PresetIntensity);

        var under = await engine.SetPresetIntensityAsync(photoId, -20);
        Assert.Equal(0, under.PresetIntensity);
    }

    // --- Scope expansion: advanced adjustments (FilmGrain, Clarity, Texture, Dehaze, PortraitBlur) ---

    [Theory]
    [InlineData(AdjustmentType.FilmGrain)]
    [InlineData(AdjustmentType.Clarity)]
    [InlineData(AdjustmentType.Texture)]
    [InlineData(AdjustmentType.Dehaze)]
    public async Task SetAdjustment_NewStandardTypes_ClampToStandardRange(AdjustmentType type)
    {
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        var result = await engine.SetAdjustmentAsync(photoId, type, 200);
        Assert.Equal(100, result.Adjustments[type]);
    }

    [Fact]
    public async Task SetAdjustment_PortraitBlur_ClampsToZeroToHundred()
    {
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        var negativeResult = await engine.SetAdjustmentAsync(photoId, AdjustmentType.PortraitBlur, -50);
        Assert.Equal(0, negativeResult.Adjustments[AdjustmentType.PortraitBlur]);

        var overResult = await engine.SetAdjustmentAsync(photoId, AdjustmentType.PortraitBlur, 150);
        Assert.Equal(100, overResult.Adjustments[AdjustmentType.PortraitBlur]);
    }

    [Fact]
    public async Task ApplyPreset_WithNewAdjustmentTypes_StillDoesNotMutateManualAdjustments()
    {
        var (engine, photos, _, presets) = CreateEngine();
        var photoId = SetupPhoto(photos);
        var presetId = Guid.NewGuid();

        presets.Store[presetId] = new Preset
        {
            PresetId = presetId,
            Name = "Cinematic",
            IsBuiltIn = true,
            OwnerUserId = null,
            AdjustmentValues = new Dictionary<AdjustmentType, double>
            {
                [AdjustmentType.FilmGrain] = 15,
                [AdjustmentType.Dehaze] = -10
            },
            CreatedAt = DateTimeOffset.UtcNow
        };

        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Clarity, 40); // manual value

        var result = await engine.ApplyPresetAsync(photoId, presetId);

        Assert.Equal(0, result.Adjustments[AdjustmentType.FilmGrain]); // still manual default
        Assert.Equal(0, result.Adjustments[AdjustmentType.Dehaze]); // still manual default
        Assert.Equal(40, result.Adjustments[AdjustmentType.Clarity]); // manual value preserved
        Assert.Equal(presetId, result.AppliedPresetId);
    }

    [Fact]
    public async Task ApplyPreset_NeverModifiesCropOrRotation()
    {
        var (engine, photos, _, presets) = CreateEngine();
        var photoId = SetupPhoto(photos);
        var presetId = Guid.NewGuid();

        presets.Store[presetId] = new Preset
        {
            PresetId = presetId,
            Name = "Full",
            IsBuiltIn = true,
            OwnerUserId = null,
            AdjustmentValues = Enum.GetValues<AdjustmentType>().ToDictionary(t => t, _ => 50.0),
            CreatedAt = DateTimeOffset.UtcNow
        };

        // Set crop and rotation first
        var crop = new CropRegion { X = 10, Y = 10, Width = 100, Height = 100, AspectRatioLock = AspectRatioLock.FreeForm };
        await engine.CropPhotoAsync(photoId, crop, 1000, 800);
        await engine.RotatePhotoAsync(photoId, 90);

        // Apply preset
        var result = await engine.ApplyPresetAsync(photoId, presetId);

        Assert.Equal(crop, result.Crop); // BR4.3: crop untouched
        Assert.Equal(90, result.Rotation); // BR4.3: rotation untouched
    }

    [Fact]
    public async Task ResetAllAdjustments_IsIdempotent()
    {
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Exposure, 50);
        var first = await engine.ResetAllAdjustmentsAsync(photoId);
        var second = await engine.ResetAllAdjustmentsAsync(photoId);

        Assert.Equal(first.Adjustments, second.Adjustments);
    }

    [Fact]
    public async Task Undo_AtOriginalState_ThrowsInvalidOperation()
    {
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        await Assert.ThrowsAsync<InvalidOperationException>(() => engine.UndoAsync(photoId));
    }

    [Fact]
    public async Task Redo_AtLatestState_ThrowsInvalidOperation()
    {
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Exposure, 10);
        await Assert.ThrowsAsync<InvalidOperationException>(() => engine.RedoAsync(photoId));
    }

    [Fact]
    public async Task NewEdit_AfterUndo_TruncatesFutureHistory()
    {
        var (engine, photos, history, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Exposure, 10);
        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Contrast, 20);
        await engine.UndoAsync(photoId); // back to Exposure=10
        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Brightness, 30); // diverge

        // Redo should now fail because future was truncated
        await Assert.ThrowsAsync<InvalidOperationException>(() => engine.RedoAsync(photoId));
    }

    [Fact]
    public async Task NewEdit_AfterUndoingAllTheWayBack_DoesNotThrowDuplicateSequence()
    {
        // Regression test: undoing back to the ORIGINAL state (currentSeq == null),
        // then making any new edit, must not throw a duplicate-sequence-number error.
        // This previously failed because AppendEntryAsync skipped truncation entirely
        // when currentSeq was null, leaving stale future entries that collided with
        // the newly inserted entry's sequence number.
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Exposure, 10);
        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Contrast, 20);
        await engine.UndoAsync(photoId); // back to Exposure=10 (seq 1)
        await engine.UndoAsync(photoId); // back to original (currentSeq == null)

        // This should succeed without throwing, and should also work via RevertToOriginal
        var result = await engine.SetAdjustmentAsync(photoId, AdjustmentType.Brightness, 30);
        Assert.Equal(30, result.Adjustments[AdjustmentType.Brightness]);
    }

    [Fact]
    public async Task RevertToOriginal_AfterUndoingAllTheWayBack_DoesNotThrow()
    {
        var (engine, photos, _, _) = CreateEngine();
        var photoId = SetupPhoto(photos);

        await engine.SetAdjustmentAsync(photoId, AdjustmentType.Exposure, 10);
        await engine.UndoAsync(photoId); // back to original (currentSeq == null)

        // Reproduces the exact scenario from the reported bug: revert after being fully undone
        var result = await engine.RevertToOriginalAsync(photoId);
        Assert.Equal(0, result.Adjustments[AdjustmentType.Exposure]);
    }

    // --- Property-based tests ---

    [Property(MaxTest = 50)]
    public Property ApplyPreset_NeverModifiesCrop_ForAnyPreset()
    {
        return Prop.ForAll(
            PresetAdjustmentsArb(),
            adjustments =>
            {
                var (engine, photos, _, presets) = CreateEngine();
                var photoId = SetupPhoto(photos);
                var presetId = Guid.NewGuid();

                presets.Store[presetId] = new Preset
                {
                    PresetId = presetId,
                    Name = "Gen",
                    IsBuiltIn = false,
                    OwnerUserId = Guid.NewGuid(),
                    AdjustmentValues = adjustments,
                    CreatedAt = DateTimeOffset.UtcNow
                };

                var crop = new CropRegion { X = 5, Y = 5, Width = 50, Height = 50, AspectRatioLock = AspectRatioLock.FreeForm };
                engine.CropPhotoAsync(photoId, crop, 100, 100).GetAwaiter().GetResult();

                var result = engine.ApplyPresetAsync(photoId, presetId).GetAwaiter().GetResult();
                return result.Crop == crop;
            });
    }

    [Property(MaxTest = 50)]
    public Property SetAdjustment_ThenUndo_IsInverse()
    {
        return Prop.ForAll(
            Arb.From(Gen.Elements(Enum.GetValues<AdjustmentType>())),
            Arb.From(Gen.Choose(-100, 100).Select(v => (double)v)),
            (type, value) =>
            {
                var (engine, photos, _, _) = CreateEngine();
                var photoId = SetupPhoto(photos);

                var before = engine.GetCurrentEditStateAsync(photoId).GetAwaiter().GetResult();
                engine.SetAdjustmentAsync(photoId, type, value).GetAwaiter().GetResult();
                var after = engine.UndoAsync(photoId).GetAwaiter().GetResult();
                return before.Adjustments[type] == after.Adjustments[type];
            });
    }

    // --- Custom generators (PBT-07) ---

    private static Arbitrary<IReadOnlyDictionary<AdjustmentType, double>> PresetAdjustmentsArb()
    {
        var gen =
            from types in Gen.SubListOf(Enum.GetValues<AdjustmentType>())
            from values in Gen.ArrayOf(types.Count, Gen.Choose(-100, 100).Select(v => (double)v))
            select types.Zip(values).ToDictionary(x => x.First, x => x.Second) as IReadOnlyDictionary<AdjustmentType, double>;
        return Arb.From(gen);
    }

    // --- In-memory test doubles ---

    private sealed class InMemoryPhotoRepo : IPhotoRepository
    {
        public Dictionary<Guid, Photo> Store { get; } = new();

        public Task<Photo?> GetByIdAsync(Guid photoId, CancellationToken ct = default) =>
            Task.FromResult(Store.GetValueOrDefault(photoId));

        public Task<IReadOnlyList<Photo>> ListByOwnerAsync(Guid ownerUserId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Photo>>(Store.Values.Where(p => p.OwnerUserId == ownerUserId).ToList());

        public Task AddAsync(Photo photo, CancellationToken ct = default)
        {
            Store[photo.PhotoId] = photo;
            return Task.CompletedTask;
        }

        public Task UpdateCurrentEditStateAsync(Guid photoId, EditState newState, CancellationToken ct = default)
        {
            if (Store.TryGetValue(photoId, out var photo))
                Store[photoId] = new Photo
                {
                    PhotoId = photo.PhotoId,
                    OwnerUserId = photo.OwnerUserId,
                    OriginalImageData = photo.OriginalImageData,
                    OriginalContentType = photo.OriginalContentType,
                    OriginalFileName = photo.OriginalFileName,
                    UploadedAt = photo.UploadedAt,
                    ThumbnailData = photo.ThumbnailData,
                    CurrentEditState = newState
                };
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Guid photoId, CancellationToken ct = default)
        {
            Store.Remove(photoId);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryEditHistoryRepo : IEditHistoryRepository
    {
        private readonly List<EditHistoryEntry> _entries = new();

        public Task<IReadOnlyList<EditHistoryEntry>> GetHistoryAsync(Guid photoId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EditHistoryEntry>>(
                _entries.Where(e => e.PhotoId == photoId).OrderBy(e => e.SequenceNumber).ToList());

        public Task AppendAsync(EditHistoryEntry entry, CancellationToken ct = default)
        {
            // Un-mark previous current
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].PhotoId == entry.PhotoId && _entries[i].IsCurrentPosition)
                    _entries[i] = _entries[i] with { IsCurrentPosition = false };
            }
            _entries.Add(entry);
            return Task.CompletedTask;
        }

        public Task TruncateAfterAsync(Guid photoId, int sequenceNumber, CancellationToken ct = default)
        {
            _entries.RemoveAll(e => e.PhotoId == photoId && e.SequenceNumber > sequenceNumber);
            return Task.CompletedTask;
        }

        public Task SetCurrentPositionAsync(Guid photoId, int? sequenceNumber, CancellationToken ct = default)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].PhotoId == photoId)
                    _entries[i] = _entries[i] with { IsCurrentPosition = _entries[i].SequenceNumber == sequenceNumber };
            }
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryPresetRepo : IPresetRepository
    {
        public Dictionary<Guid, Preset> Store { get; } = new();

        public Task<Preset?> GetByIdAsync(Guid presetId, CancellationToken ct = default) =>
            Task.FromResult(Store.GetValueOrDefault(presetId));

        public Task<IReadOnlyList<Preset>> GetBuiltInPresetsAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Preset>>(Store.Values.Where(p => p.IsBuiltIn).ToList());

        public Task<IReadOnlyList<Preset>> GetCustomPresetsByOwnerAsync(Guid ownerUserId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Preset>>(Store.Values.Where(p => p.OwnerUserId == ownerUserId).ToList());

        public Task<IReadOnlyList<Preset>> GetVisiblePresetsAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Preset>>(Store.Values.Where(p => p.IsBuiltIn || p.OwnerUserId == userId).ToList());

        public Task AddAsync(Preset preset, CancellationToken ct = default)
        {
            Store[preset.PresetId] = preset;
            return Task.CompletedTask;
        }

        public Task RenameAsync(Guid presetId, string newName, CancellationToken ct = default)
        {
            if (Store.TryGetValue(presetId, out var p))
                Store[presetId] = new Preset
                {
                    PresetId = p.PresetId,
                    Name = newName,
                    IsBuiltIn = p.IsBuiltIn,
                    OwnerUserId = p.OwnerUserId,
                    AdjustmentValues = p.AdjustmentValues,
                    CreatedAt = p.CreatedAt
                };
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Guid presetId, CancellationToken ct = default)
        {
            Store.Remove(presetId);
            return Task.CompletedTask;
        }
    }
}
