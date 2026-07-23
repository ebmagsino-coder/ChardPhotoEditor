using System.Text.Json;
using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Domain;
using Dapper;

namespace ChardPhotoEditor.Infrastructure.Persistence;

public sealed class PresetRepository : IPresetRepository
{
    private readonly SqlConnectionFactory _db;

    public PresetRepository(SqlConnectionFactory db) => _db = db;

    public async Task<Preset?> GetByIdAsync(Guid presetId, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        var row = await conn.QuerySingleOrDefaultAsync<PresetRow>(
            "SELECT PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt FROM Presets WHERE PresetId = @PresetId",
            new { PresetId = presetId });
        return row?.ToDomain();
    }

    public async Task<IReadOnlyList<Preset>> GetBuiltInPresetsAsync(CancellationToken ct = default)
    {
        using var conn = _db.Create();
        var rows = await conn.QueryAsync<PresetRow>(
            "SELECT PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt FROM Presets WHERE IsBuiltIn = 1");
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<Preset>> GetCustomPresetsByOwnerAsync(Guid ownerUserId, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        var rows = await conn.QueryAsync<PresetRow>(
            "SELECT PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt FROM Presets WHERE OwnerUserId = @OwnerUserId AND IsBuiltIn = 0",
            new { OwnerUserId = ownerUserId });
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<Preset>> GetVisiblePresetsAsync(Guid userId, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        var rows = await conn.QueryAsync<PresetRow>(
            "SELECT PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt FROM Presets WHERE IsBuiltIn = 1 OR OwnerUserId = @UserId",
            new { UserId = userId });
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task AddAsync(Preset preset, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync(
            @"INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
              VALUES (@PresetId, @Name, @IsBuiltIn, @OwnerUserId, @AdjustmentValuesJson, @CreatedAt)",
            PresetRow.FromDomain(preset));
    }

    public async Task RenameAsync(Guid presetId, string newName, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync("UPDATE Presets SET Name = @Name WHERE PresetId = @PresetId", new { PresetId = presetId, Name = newName });
    }

    public async Task DeleteAsync(Guid presetId, CancellationToken ct = default)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync("DELETE FROM Presets WHERE PresetId = @PresetId", new { PresetId = presetId });
    }

    private sealed class PresetRow
    {
        public Guid PresetId { get; init; }
        public string Name { get; init; } = "";
        public bool IsBuiltIn { get; init; }
        public Guid? OwnerUserId { get; init; }
        public string AdjustmentValuesJson { get; init; } = "{}";
        public DateTimeOffset CreatedAt { get; init; }

        public Preset ToDomain() => new()
        {
            PresetId = PresetId,
            Name = Name,
            IsBuiltIn = IsBuiltIn,
            OwnerUserId = OwnerUserId,
            AdjustmentValues = JsonSerializer.Deserialize<Dictionary<AdjustmentType, double>>(AdjustmentValuesJson) ?? new(),
            CreatedAt = CreatedAt
        };

        public static PresetRow FromDomain(Preset p) => new()
        {
            PresetId = p.PresetId,
            Name = p.Name,
            IsBuiltIn = p.IsBuiltIn,
            OwnerUserId = p.OwnerUserId,
            AdjustmentValuesJson = JsonSerializer.Serialize(p.AdjustmentValues),
            CreatedAt = p.CreatedAt
        };
    }
}
