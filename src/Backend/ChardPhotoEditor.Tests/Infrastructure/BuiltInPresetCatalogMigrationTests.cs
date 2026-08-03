using System.Text.Json;
using System.Text.RegularExpressions;
using ChardPhotoEditor.Core.BusinessLogic;
using ChardPhotoEditor.Core.Domain;
using FsCheck;
using FsCheck.Xunit;

namespace ChardPhotoEditor.Tests.Infrastructure;

public sealed class BuiltInPresetCatalogMigrationTests
{
    private static readonly Regex CatalogRowPattern = new(
        @"\(\s*'(?<id>[0-9a-fA-F-]{36})'\s*,\s*N'(?<name>[^']+)'\s*,\s*N'(?<json>\{[^']+\})'\s*\)",
        RegexOptions.Compiled | RegexOptions.Singleline);

    [Fact]
    public void ForwardMigration_DefinesExactlyFifteenUniqueValidBuiltIns()
    {
        var rows = LoadRows();

        Assert.Equal(15, rows.Count);
        Assert.Equal(15, rows.Select(row => row.Id).Distinct().Count());
        Assert.Equal(15, rows.Select(row => row.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(rows, row => Assert.False(string.IsNullOrWhiteSpace(row.Name)));
    }

    [Fact]
    public void EveryCatalogAdjustment_IsKnownInRangeAndExcludesPortraitBlur()
    {
        foreach (var row in LoadRows())
        {
            Assert.NotEmpty(row.Values);
            foreach (var (name, value) in row.Values)
            {
                Assert.True(Enum.TryParse<AdjustmentType>(name, out var type), $"Unknown adjustment '{name}' in {row.Name}.");
                Assert.NotEqual(AdjustmentType.PortraitBlur, type);
                var range = AdjustmentMath.RangeFor(type);
                Assert.InRange(value, range.Min, range.Max);
            }
        }
    }

    [Property]
    public Property AnyGeneratedCatalogSelection_HasValidAdjustmentDefinitions()
    {
        var rows = LoadRows();
        return Prop.ForAll(
            Arb.From(Gen.Elements(rows.ToArray())),
            row => row.Values.All(pair =>
                Enum.TryParse<AdjustmentType>(pair.Key, out var type)
                && type != AdjustmentType.PortraitBlur
                && pair.Value >= AdjustmentMath.RangeFor(type).Min
                && pair.Value <= AdjustmentMath.RangeFor(type).Max));
    }

    [Fact]
    public void MigrationAndRollback_AreScopedAndReversible()
    {
        var forward = File.ReadAllText(FindRepositoryFile(
            "src", "Backend", "ChardPhotoEditor.Infrastructure", "Migrations", "004_ReplaceBuiltInPresetCatalog.sql"));
        var rollback = File.ReadAllText(FindRepositoryFile(
            "src", "Backend", "ChardPhotoEditor.Infrastructure", "Migrations", "004_ReplaceBuiltInPresetCatalog.rollback.sql"));

        Assert.Contains("BEGIN TRANSACTION", forward, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PresetCatalogBackup004", forward, StringComparison.Ordinal);
        Assert.Contains("WHERE p.IsBuiltIn = 1", forward, StringComparison.Ordinal);
        Assert.Contains("PresetCatalogBackup004", rollback, StringComparison.Ordinal);
        Assert.Contains("WHERE IsBuiltIn = 1", rollback, StringComparison.Ordinal);
        Assert.DoesNotContain("WHERE IsBuiltIn = 0", forward, StringComparison.OrdinalIgnoreCase);
    }

    private static List<CatalogRow> LoadRows()
    {
        var sql = File.ReadAllText(FindRepositoryFile(
            "src", "Backend", "ChardPhotoEditor.Infrastructure", "Migrations", "004_ReplaceBuiltInPresetCatalog.sql"));

        return CatalogRowPattern.Matches(sql)
            .Select(match => new CatalogRow(
                Guid.Parse(match.Groups["id"].Value),
                match.Groups["name"].Value,
                JsonSerializer.Deserialize<Dictionary<string, double>>(match.Groups["json"].Value)
                ?? throw new InvalidOperationException("Invalid catalog JSON.")))
            .ToList();
    }

    private static string FindRepositoryFile(params string[] relativeSegments)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(new[] { directory.FullName }.Concat(relativeSegments).ToArray());
            if (File.Exists(candidate)) return candidate;
        }
        throw new FileNotFoundException(string.Join(Path.DirectorySeparatorChar, relativeSegments));
    }

    private sealed record CatalogRow(Guid Id, string Name, Dictionary<string, double> Values);
}
