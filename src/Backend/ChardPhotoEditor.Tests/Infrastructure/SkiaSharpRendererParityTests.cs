using System.Text.Json;
using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Domain;
using ChardPhotoEditor.Infrastructure.Imaging;
using FsCheck;
using FsCheck.Xunit;
using SkiaSharp;

namespace ChardPhotoEditor.Tests.Infrastructure;

public sealed class SkiaSharpRendererParityTests
{
    private static readonly RenderOptions PngOptions = new(ExportFormat.Png, 100);

    [Fact]
    public async Task SharedColorVectors_MatchExpectedChannelsWithinTolerance()
    {
        var contract = LoadContract();
        var renderer = new SkiaSharpRenderer();

        foreach (var vector in contract.ColorCases)
        {
            var input = CreatePng(1, 1, (_, _) => new SKColor(
                (byte)vector.InputRgb[0], (byte)vector.InputRgb[1], (byte)vector.InputRgb[2]));
            var state = StateWith(vector.Adjustments);
            var rendered = await renderer.RenderFinalAsync(input, state, PngOptions);
            using var output = SKBitmap.Decode(rendered);
            var actual = output.GetPixel(0, 0);
            var channels = new[] { actual.Red, actual.Green, actual.Blue };

            for (var channel = 0; channel < 3; channel++)
            {
                Assert.True(
                    Math.Abs(channels[channel] - vector.ExpectedRgb[channel]) <= contract.ChannelTolerance,
                    $"{vector.Name} channel {channel}: expected {vector.ExpectedRgb[channel]} +/- {contract.ChannelTolerance}, got {channels[channel]}");
            }
        }
    }

    [Fact]
    public async Task PositiveVignette_DarkensCornersMoreThanCenter()
    {
        var renderer = new SkiaSharpRenderer();
        var input = CreatePng(5, 5, (_, _) => new SKColor(180, 180, 180));
        var rendered = await renderer.RenderFinalAsync(input, StateWith(new() { ["Vignette"] = 50 }), PngOptions);
        using var output = SKBitmap.Decode(rendered);

        Assert.True(Luminance(output.GetPixel(0, 0)) < Luminance(output.GetPixel(2, 2)));
    }

    [Fact]
    public async Task PositiveSharpening_DoesNotReduceStepEdgeContrast()
    {
        var renderer = new SkiaSharpRenderer();
        var input = CreatePng(5, 3, (x, _) => x < 3 ? new SKColor(40, 40, 40) : new SKColor(200, 200, 200));
        var rendered = await renderer.RenderFinalAsync(input, StateWith(new() { ["Sharpening"] = 50 }), PngOptions);
        using var output = SKBitmap.Decode(rendered);

        var before = 200 - 40;
        var after = (int)output.GetPixel(3, 1).Red - output.GetPixel(2, 1).Red;
        Assert.True(after >= before, $"Expected edge contrast >= {before}, got {after}.");
    }

    [Fact]
    public async Task CombinedPresetEffects_RenderDeterministically()
    {
        var renderer = new SkiaSharpRenderer();
        var input = CreatePng(8, 8, (x, y) => new SKColor((byte)(x * 30), (byte)(y * 30), (byte)((x + y) * 15)));
        var state = StateWith(new()
        {
            ["Contrast"] = 24,
            ["Highlights"] = -22,
            ["Shadows"] = -24,
            ["Temperature"] = -14,
            ["Tint"] = -4,
            ["Clarity"] = 10,
            ["Vignette"] = 20,
            ["FilmGrain"] = 8,
        });

        var first = await renderer.RenderFinalAsync(input, state, PngOptions);
        var second = await renderer.RenderFinalAsync(input, state, PngOptions);
        Assert.Equal(first, second);
    }

    [Fact]
    public async Task ZeroAdjustments_PreserveGeneratedPixels()
    {
        var renderer = new SkiaSharpRenderer();
        var input = CreatePng(4, 4, (x, y) => new SKColor((byte)(x * 40), (byte)(y * 40), (byte)(x * 20 + y * 10)));
        var rendered = await renderer.RenderFinalAsync(input, EditState.Default, PngOptions);
        using var before = SKBitmap.Decode(input);
        using var after = SKBitmap.Decode(rendered);

        for (var y = 0; y < before.Height; y++)
        for (var x = 0; x < before.Width; x++)
            Assert.Equal(before.GetPixel(x, y), after.GetPixel(x, y));
    }

    [Property]
    public Property GeneratedFlatColorAndTone_RenderDeterministically()
    {
        var byteGen = Gen.Choose(0, 255);
        var rgbGen = from red in byteGen
                     from green in byteGen
                     from blue in byteGen
                     select (Red: red, Green: green, Blue: blue);
        var adjustmentGen = Gen.Choose(-100, 100);
        return Prop.ForAll(
            Arb.From(rgbGen), Arb.From(adjustmentGen), Arb.From(adjustmentGen),
            (rgb, temperature, tint) =>
            {
                var renderer = new SkiaSharpRenderer();
                var input = CreatePng(1, 1, (_, _) => new SKColor((byte)rgb.Red, (byte)rgb.Green, (byte)rgb.Blue));
                var state = StateWith(new() { ["Temperature"] = temperature, ["Tint"] = tint });
                var snapshot = state.Adjustments.ToDictionary(pair => pair.Key, pair => pair.Value);
                var first = renderer.RenderFinalAsync(input, state, PngOptions).GetAwaiter().GetResult();
                var second = renderer.RenderFinalAsync(input, state, PngOptions).GetAwaiter().GetResult();
                using var decoded = SKBitmap.Decode(first);
                var pixel = decoded.GetPixel(0, 0);

                // Temperature shifts red and blue in opposite directions — but only while
                // neither channel saturates. Once a channel clamps at 0 or 255 the delta
                // ordering is destroyed by the clamp, so the direction check is conditional.
                // Tint moves red and blue together by up to 5x the temperature term, which
                // is what drives them into saturation.
                var redSaturated = pixel.Red == byte.MinValue || pixel.Red == byte.MaxValue;
                var blueSaturated = pixel.Blue == byte.MinValue || pixel.Blue == byte.MaxValue;
                var redDelta = pixel.Red - rgb.Red;
                var blueDelta = pixel.Blue - rgb.Blue;

                var temperatureDirectionHolds =
                    redSaturated || blueSaturated || temperature switch
                    {
                        > 0 => redDelta >= blueDelta,
                        < 0 => redDelta <= blueDelta,
                        _ => true
                    };

                return first.SequenceEqual(second)
                       && state.Adjustments.SequenceEqual(snapshot)
                       && temperatureDirectionHolds;
            });
    }

    [Property]
    public Property ZeroEffects_PreserveAnyGeneratedFlatColor()
    {
        var byteGen = Gen.Choose(0, 255);
        return Prop.ForAll(
            Arb.From(byteGen), Arb.From(byteGen), Arb.From(byteGen),
            (red, green, blue) =>
            {
                var renderer = new SkiaSharpRenderer();
                var input = CreatePng(1, 1, (_, _) => new SKColor((byte)red, (byte)green, (byte)blue));
                var rendered = renderer.RenderFinalAsync(input, EditState.Default, PngOptions).GetAwaiter().GetResult();
                using var decoded = SKBitmap.Decode(rendered);
                var actual = decoded.GetPixel(0, 0);
                return actual.Red == red && actual.Green == green && actual.Blue == blue;
            });
    }

    private static EditState StateWith(Dictionary<string, double> values)
    {
        var adjustments = new Dictionary<AdjustmentType, double>(EditState.DefaultAdjustments());
        foreach (var (name, value) in values)
            adjustments[Enum.Parse<AdjustmentType>(name)] = value;
        return EditState.Default with { Adjustments = adjustments };
    }

    private static byte[] CreatePng(int width, int height, Func<int, int, SKColor> colorAt)
    {
        using var bitmap = new SKBitmap(width, height);
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            bitmap.SetPixel(x, y, colorAt(x, y));
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static double Luminance(SKColor color) =>
        0.3086 * color.Red + 0.6094 * color.Green + 0.0820 * color.Blue;

    private static RenderContract LoadContract()
    {
        var path = FindRepositoryFile("src", "Shared", "preset-render-contract.json");
        return JsonSerializer.Deserialize<RenderContract>(
                   File.ReadAllText(path),
                   new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? throw new InvalidOperationException("Unable to load preset render contract.");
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

    private sealed class RenderContract
    {
        public int ChannelTolerance { get; init; }
        public List<ColorVector> ColorCases { get; init; } = [];
    }

    private sealed class ColorVector
    {
        public string Name { get; init; } = "";
        public int[] InputRgb { get; init; } = [];
        public Dictionary<string, double> Adjustments { get; init; } = [];
        public int[] ExpectedRgb { get; init; } = [];
    }
}
