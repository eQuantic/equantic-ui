using System.Text.RegularExpressions;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Box = eQuantic.UI.Primitives.Box;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What moves on a window that has been open for days moves as it does on one that has just opened (#2674). The frame's
/// time counts from when the window opened, and as a float of milliseconds it was handed to the host in steps of 64 ms
/// after 200 hours: frames drew the same moment over and over, then jumped. Every reader of the clock is drawn here on a
/// window at 0 and on one at 200 hours, at the pace of a 60 Hz display, and answers the same values.
/// </summary>
public class AFrameTimeKeepsItsPrecisionTests
{
    /// <summary>200 hours, a whole number of the loops' periods, so a loop stands at the same place in both.</summary>
    private const double DaysOpen = 200 * 3_600_000d;

    private const double Pace = 1000d / 60;

    private static readonly ColorToken Ink = new(Color.FromRgb(0x00, 0x50, 0xA0));

    public static TheoryData<string> Readers => new(Drawn.Keys);

    private static readonly Dictionary<string, Func<double, IEnumerable<float>>> Drawn = new()
    {
        ["a transition"] = ATransition,
        ["a presence"] = start => ByHost(new Presence(Square()), start, LayerAlpha),
        ["a loop"] = start => ByHost(new LoopMotion(Square(), LoopEffect.SlideX, 0, 1, 1200), start, FillAcross),
        ["a scroll that glides"] = AGlide,
        ["a frame ticker"] = Ticks,
    };

    [Theory]
    [MemberData(nameof(Readers))]
    public void AReaderOfTheFrameClock_DrawsTheSame_OnAWindowOpenFor200Hours(string reader)
    {
        var fresh = Drawn[reader](0).ToArray();
        var old = Drawn[reader](DaysOpen).ToArray();

        fresh.Distinct().Should().HaveCountGreaterThan(5, "the frames are read while it moves");
        old.Should().HaveSameCount(fresh);
        old.Zip(fresh, (a, b) => MathF.Abs(a - b)).Max().Should().BeLessThan(0.001f);
    }

    /// <summary>A shell hands the host the time its platform gives it: narrowed to a float on the way, it has lost what
    /// every clock under it needs, and nothing after it can give that back.</summary>
    [Fact]
    public void NoShell_NarrowsTheFramesTime()
    {
        var shells = Directory.EnumerateDirectories(Path.Combine(RepositoryRoot(), "src"), "eQuantic.UI.Native.Shell.*")
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(file => (File: Path.GetFileName(file), Source: File.ReadAllText(file)))
            .ToList();

        shells.Where(shell => shell.Source.Contains(".RenderFrame(", StringComparison.Ordinal)).Select(shell => shell.File)
            .Should().HaveCountGreaterThan(3, "every shell draws its frames");
        shells.SelectMany(shell => shell.Source.Split('\n')
                .Where(line => Regex.IsMatch(line, @"\(float\).*(TotalMilliseconds|Timestamp|Nanos|\b(nowMs|timeMs|now|started|Now\(\)))|float\s+(nowMs|timeMs|now|started|Now\(\))|Nanos.*[0-9]f\b"))
                .Select(line => $"{shell.File}: {line.Trim()}"))
            .Should().BeEmpty();
    }

    private static Box Square() => new(new BoxStyle { Width = 40, Height = 40, Background = Ink });

    private static IEnumerable<double> Frames(double start, int count) =>
        Enumerable.Range(0, count).Select(frame => start + frame * Pace);

    private static IEnumerable<float> ByHost(VisualNode root, double start, Func<DrawCommand[], float> read)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 200, 200);
        foreach (var time in Frames(start, 12))
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, time);
            yield return read(builder.Build().Commands.ToArray());
        }
    }

    private static float LayerAlpha(DrawCommand[] commands) =>
        commands.Where(command => command.Kind == DrawCommandKind.BeginLayer).Select(command => command.StrokeWidth)
            .DefaultIfEmpty(1).Single();

    private static float FillAcross(DrawCommand[] commands) =>
        commands.Where(command => command.Kind == DrawCommandKind.FillRRect)
            .Select(command => command.Transform.M31 + command.Shape.Rect.X).Last();

    private static IEnumerable<float> ATransition(double start)
    {
        var owner = new ComponentBoundary().StructuralOwner();
        var clock = new TransitionClock();
        float Width(int filled, double time)
        {
            var bar = new Row(gap: 0) { Width = SizeValue.Fill, Height = 8 };
            bar.Add(new Flexible(new Box(new BoxStyle { Height = 8, Background = Ink }), filled) { AnimateChanges = true });
            bar.Add(new Spacer(1000 - filled) { AnimateChanges = true });
            return PhotonRealizer.Realize(bar, 1000, 100, PhotonTheme.Instance, TestSettings.Light, new DisplayListBuilder(),
                timeMs: time, owner: owner, transitions: clock).Root.Children[0].Bounds.Width;
        }

        Width(300, start);
        return Frames(start + Pace, 12).Select(time => Width(800, time)).ToArray();
    }

    private static IEnumerable<float> AGlide(double start)
    {
        var list = new ScrollView(new Box(new BoxStyle { Width = 100, Height = 5000, Background = Ink })) { Height = 100 };
        var host = new PhotonHost(list, PhotonTheme.Instance, TestSettings.Light, 200, 100);
        host.RenderFrame(new DisplayListBuilder(), start);
        host.ScrollBy(50, 50, 0, 300);
        foreach (var time in Frames(start + Pace, 12))
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, time);
            yield return builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.FillRRect)
                .Select(command => command.Transform.M32 + command.Shape.Rect.Y).Last();
        }
    }

    /// <summary>The time each tick says since the first, which is what an app's own motion is drawn from.</summary>
    private static IEnumerable<float> Ticks(double start)
    {
        var host = new PhotonHost(Square(), PhotonTheme.Instance, TestSettings.Light, 200, 200);
        var ticks = new List<FrameTick>();
        using (PhotonFrameTicker.Shared.OnFrame(ticks.Add))
            foreach (var time in Frames(start, 12)) host.RenderFrame(new DisplayListBuilder(), time);
        return ticks.SelectMany(tick => new[] { (float)(tick.TimeMs - ticks[0].TimeMs), tick.DeltaMs }).ToArray();
    }

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Directory.Build.props"))) folder = folder.Parent;
        folder.Should().NotBeNull("the guard reads the shells' source");
        return folder!.FullName;
    }
}
