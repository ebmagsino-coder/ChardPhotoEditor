using System.Text.Json;
using ChardPhotoEditor.Core.Domain;
using FsCheck;
using FsCheck.Xunit;

namespace ChardPhotoEditor.Tests.BusinessLogic;

/// <summary>
/// PBT-02: Round-trip property — Import(Export(preset)) == preset's AdjustmentValues.
/// Tests preset serialization/deserialization (BR6.3 export/import round-trip).
/// </summary>
public sealed class PresetSerializationTests
{
    // --- Example-based tests ---

    [Fact]
    public void ExportImport_RoundTrip_PreservesAllAdjustmentValues()
    {
        var original = new PresetExportFile(
            "TestPreset",
            new Dictionary<AdjustmentType, double>
            {
                [AdjustmentType.Exposure] = 25.0,
                [AdjustmentType.Contrast] = -50.0,
                [AdjustmentType.Saturation] = 100.0
            });

        var json = JsonSerializer.SerializeToUtf8Bytes(original);
        var deserialized = JsonSerializer.Deserialize<PresetExportFile>(json);

        Assert.NotNull(deserialized);
        Assert.Equal(original.Name, deserialized.Name);
        Assert.Equal(original.AdjustmentValues.Count, deserialized.AdjustmentValues.Count);
        foreach (var (key, value) in original.AdjustmentValues)
        {
            Assert.True(deserialized.AdjustmentValues.ContainsKey(key));
            Assert.Equal(value, deserialized.AdjustmentValues[key]);
        }
    }

    [Fact]
    public void ExportImport_EmptyAdjustments_RoundTrips()
    {
        var original = new PresetExportFile("EmptyPreset", new Dictionary<AdjustmentType, double>());
        var json = JsonSerializer.SerializeToUtf8Bytes(original);
        var deserialized = JsonSerializer.Deserialize<PresetExportFile>(json);

        Assert.NotNull(deserialized);
        Assert.Empty(deserialized.AdjustmentValues);
    }

    [Fact]
    public void ExportImport_AllAdjustmentTypes_RoundTrips()
    {
        var all = Enum.GetValues<AdjustmentType>()
            .ToDictionary(t => t, t => (double)(int)t * 10.0);
        var original = new PresetExportFile("FullPreset", all);

        var json = JsonSerializer.SerializeToUtf8Bytes(original);
        var deserialized = JsonSerializer.Deserialize<PresetExportFile>(json);

        Assert.NotNull(deserialized);
        Assert.Equal(all.Count, deserialized.AdjustmentValues.Count);
        foreach (var (key, value) in all)
            Assert.Equal(value, deserialized.AdjustmentValues[key]);
    }

    // --- Property-based tests (PBT-02: round-trip) ---

    [Property]
    public Property ExportImport_RoundTrip_ForAnyPreset()
    {
        return Prop.ForAll(
            PresetExportFileArb(),
            original =>
            {
                var json = JsonSerializer.SerializeToUtf8Bytes(original);
                var deserialized = JsonSerializer.Deserialize<PresetExportFile>(json);
                if (deserialized is null) return false;
                if (original.Name != deserialized.Name) return false;
                if (original.AdjustmentValues.Count != deserialized.AdjustmentValues.Count) return false;
                return original.AdjustmentValues.All(kv =>
                    deserialized.AdjustmentValues.ContainsKey(kv.Key) &&
                    deserialized.AdjustmentValues[kv.Key] == kv.Value);
            });
    }

    // --- Custom generator (PBT-07) ---

    private static Arbitrary<PresetExportFile> PresetExportFileArb()
    {
        var nameGen = Gen.Elements("Vivid", "B&W", "Vintage", "Warm", "Cool", "Custom_1", "Test Preset");
        var adjustmentGen =
            from types in Gen.SubListOf(Enum.GetValues<AdjustmentType>())
            from values in Gen.ArrayOf(types.Count, Gen.Choose(-100, 100).Select(v => (double)v))
            select types.Zip(values).ToDictionary(x => x.First, x => x.Second) as IReadOnlyDictionary<AdjustmentType, double>;

        var gen =
            from name in nameGen
            from adjustments in adjustmentGen
            select new PresetExportFile(name, adjustments);

        return Arb.From(gen);
    }
}
