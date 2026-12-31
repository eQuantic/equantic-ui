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
/// after 200 hours: frames drew the same moment over and over, then jumped. What reads the clock to draw is drawn here on a
/// window at 0 and on one at 200 hours, at the pace of a 60 Hz display, and answers the same values, and no source of the
/// track may keep a time of it as a float.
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
        ["a presence that enters"] = start => ByHost(new Presence(Square()), start, LayerAlpha),
        ["a presence that leaves"] = AnExit,
        ["a dragged surface let go"] = ARelease,
        ["a spinner"] = start => ByHost(new Spinner(), start, FirstFillAlpha),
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
        const string prefix = "eQuantic.UI.Native.Shell.";
        var shells = Sources(prefix + "*")
            .Select(file => (Shell: file.Project[prefix.Length..], file.File, file.Source)).ToList();

        shells.Where(shell => shell.Source.Contains(".RenderFrame(", StringComparison.Ordinal)).Select(shell => shell.Shell)
            .Distinct().Should().BeEquivalentTo(["Android", "iOS", "MacOS", "Windows"], "each of them draws its frames");
        shells.SelectMany(shell => shell.Source.Split('\n')
                .Where(line => Regex.IsMatch(line, @"\(float\).*(TotalMilliseconds|Timestamp|Nanos|\b(nowMs|timeMs|now|started|Now\(\)))|float\s+(nowMs|timeMs|now|started|Now\(\))|Nanos.*[0-9]f\b"))
                .Select(line => $"{shell.File}: {line.Trim()}"))
            .Should().BeEmpty();
    }

    /// <summary>The time of a frame and a moment kept from one, by the names the track gives them. What is taken between two
    /// of them is a float, and has a name of its own (elapsed, delta, duration).</summary>
    [Fact]
    public void NoSourceOfTheTrack_KeepsAMomentOfTheFrameClockAsAFloat()
    {
        const string moment = "(?:[tT]imeMs|[nN]owMs|AtMs|[sS]tartMs|[lL]astMs|[dD]ueMs)";
        var sources = Sources("eQuantic.UI.Native.*").ToList();

        sources.Sum(file => Regex.Count(file.Source, $@"\bdouble\??\s+\w*{moment}\b")).Should().BeGreaterThan(20, "the names are the track's");
        sources.SelectMany(file => file.Source.Split('\n')
                .Where(line => Regex.IsMatch(line, $@"\bfloat\??\s+\w*{moment}\b|\(float\)\s*[\w.]*{moment}\b"))
                .Select(line => $"{file.File}: {line.Trim()}"))
            .Should().BeEmpty();
    }

    private static IEnumerable<(string Project, string File, string Source)> Sources(string projects) =>
        from project in Directory.EnumerateDirectories(Path.Combine(RepositoryRoot(), "src"), projects)
        from file in Directory.EnumerateFiles(project, "*.cs", SearchOption.AllDirectories)
        where !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
        select (Path.GetFileName(project), Path.GetFileName(file), File.ReadAllText(file));

    private static Box Square() => new(new BoxStyle { Width = 40, Height = 40, Background = Ink });

    private static IEnumerable<double> Frames(double start, int count) =>
        Enumerable.Range(0, count).Select(frame => start + frame * Pace);

    private static IEnumerable<float> ByHost(VisualNode root, double start, Func<DrawCommand[], float> read) =>
        ByHost(new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 200, 200), start, read);

    private static IEnumerable<float> ByHost(PhotonHost host, double start, Func<DrawCommand[], float> read)
    {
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

    private static float FirstFillAlpha(DrawCommand[] commands) =>
        commands.First(command => command.Kind == DrawCommandKind.FillRRect).Paint.Color.A / 255f;

    /// <summary>A page that shows its presence until it is told not to.</summary>
    private sealed class Leaving : StatefulComponent
    {
        private bool _gone;

        public void Leave() => SetState(() => _gone = true);

        public override VisualNode Build(ComponentContext context)
        {
            var page = new Column(gap: 0);
            if (!_gone) page.Add(new Presence(Square()));
            return page;
        }
    }

    private static IEnumerable<float> AnExit(double start)
    {
        var page = new Leaving();
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 200, 200);
        host.RenderFrame(new DisplayListBuilder(), start);
        host.RenderFrame(new DisplayListBuilder(), start + 1000);
        page.Leave();
        return ByHost(host, start + 1000 + Pace, LayerAlpha).ToArray();
    }

    private static IEnumerable<float> ARelease(double start)
    {
        var at = new ComponentBoundary().StructuralOwner()
            .Build(Square(), new ComponentContext(PhotonTheme.Instance), 200f, rebuildAll: true);
        var clock = new DragClock();
        clock.Drag(at, 90);
        clock.Release(at, start);
        return Frames(start, 12).Select(time => clock.Resolve(at, time)).ToArray();
    }

    private static IEnumerable<float> ATransition(double start)
    {
        var owner = new ComponentBoundary().StructuralOwner();
        var clock = new TransitionClock();
        float Width(int filled, double time)
        {
            var bar = new Row(gap: 0, width: SizeValue.Fill, height: 8);
            bar.Add(new Flexible(new Box(new BoxStyle { Height = 8, Background = Ink }), filled,
                animateChanges: true));
            bar.Add(new Spacer(1000 - filled, animateChanges: true));
            return PhotonRealizer.Realize(bar, 1000, 100, PhotonTheme.Instance, TestSettings.Light, new DisplayListBuilder(),
                timeMs: time, owner: owner, transitions: clock).Root.Children[0].Bounds.Width;
        }

        Width(300, start);
        return Frames(start + Pace, 12).Select(time => Width(800, time)).ToArray();
    }

    private static IEnumerable<float> AGlide(double start)
    {
        var list = new ScrollView(new Box(new BoxStyle { Width = 100, Height = 5000, Background = Ink }),
            height: 100);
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
