using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The face the sheet's cross-target goldens set their text in is committed as a file the dashboard embeds
/// (<c>samples/DefaultUIDashboard/Faces/ApproximateFace.ttf</c>), and it is the one <see cref="ApproximateFace"/> writes
/// from <see cref="ApproximateTextMeasurer"/>'s own answers: a metric that moves in the measurer, or a file edited, fails
/// this until the file is written again with <c>EQ_UPDATE_APPROXIMATE_FACE=1</c> and the diff is read.
/// </summary>
public class ApproximateFaceFileTests
{
    private static string FacePath([CallerFilePath] string source = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "..", "..", "samples", "DefaultUIDashboard", "Faces", "ApproximateFace.ttf"));

    [Fact]
    public void TheCommittedFace_IsTheOneTheWriterBuildsFromTheMeasurer()
    {
        var built = ApproximateFace.Build();
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_APPROXIMATE_FACE") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FacePath())!);
            File.WriteAllBytes(FacePath(), built);
            return;
        }

        File.ReadAllBytes(FacePath()).Should().Equal(built,
            "the committed face is ApproximateFace's, written from ApproximateTextMeasurer's advances; one changed on purpose is written again with EQ_UPDATE_APPROXIMATE_FACE=1");
    }

    /// <summary>
    /// Read back from the file, not from the writer: a writer that put an advance in the wrong glyph would agree with
    /// itself, so the file's own <c>cmap</c> and <c>hmtx</c> are asked what each character is wide, and the measurer's
    /// answer for a whole word is the sum of them.
    /// </summary>
    [Fact]
    public void EveryPrintableCharacter_IsAsWideInTheFileAsTheMeasurerSaysItIs()
    {
        var advances = ReadAdvances(File.ReadAllBytes(FacePath()));
        var style = new TypeStyle(1000, 1000, FontWeight.Regular, 0, TypeScaling.Linear(1, 1));

        for (var c = ' '; c <= '~'; c++)
        {
            advances[c].Should().Be(
                (int)MathF.Round(ApproximateTextMeasurer.Instance.Measure(c.ToString(), style, TypeScale.None, float.PositiveInfinity, 0).Width),
                $"'{c}' is as wide in the face as the measurer measures it");
        }
        // The three classes the measurer has are all in the file: narrow, default and wide, and the space's own.
        advances.Values.Distinct().Order().Should().Equal(280, 300, 520, 820);

        const string sentence = "=SUM(A1,B2:C3) CONCATENATE";
        advances.Should().ContainKey('=');
        sentence.Sum(c => advances[c]).Should().Be(
            (int)MathF.Round(ApproximateTextMeasurer.Instance.Measure(sentence, style, TypeScale.None, float.PositiveInfinity, 0).Width));
    }

    /// <summary>The advance of every character the file's Unicode <c>cmap</c> maps, read from its tables.</summary>
    private static Dictionary<char, int> ReadAdvances(byte[] font)
    {
        var tables = new Dictionary<string, (int Offset, int Length)>();
        var count = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(4));
        for (var i = 0; i < count; i++)
        {
            var at = 12 + 16 * i;
            tables[Encoding.ASCII.GetString(font, at, 4)] =
                ((int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(at + 8)), (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(at + 12)));
        }

        // hmtx: one (advance, left side bearing) pair per glyph, as hhea says there are metrics.
        var metrics = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(tables["hhea"].Offset + 34));
        int AdvanceOfGlyph(int glyph) =>
            BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(tables["hmtx"].Offset + 4 * Math.Min(glyph, metrics - 1)));

        // cmap, format 4: the segments' end codes, start codes, deltas and range offsets.
        var cmap = tables["cmap"].Offset;
        var subtables = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(cmap + 2));
        subtables.Should().BeGreaterThan(0);
        var format4 = cmap + (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(cmap + 4 + 4));
        BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(format4)).Should().Be(4);
        var segments = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(format4 + 6)) / 2;
        var ends = format4 + 14;
        var starts = ends + 2 * segments + 2;
        var deltas = starts + 2 * segments;
        var advances = new Dictionary<char, int>();
        for (var s = 0; s < segments; s++)
        {
            var end = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(ends + 2 * s));
            var start = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(starts + 2 * s));
            var delta = BinaryPrimitives.ReadInt16BigEndian(font.AsSpan(deltas + 2 * s));
            if (start == 0xFFFF) continue;
            for (var code = start; code <= end; code++)
                advances[(char)code] = AdvanceOfGlyph((ushort)(code + delta));
        }
        return advances;
    }
}
