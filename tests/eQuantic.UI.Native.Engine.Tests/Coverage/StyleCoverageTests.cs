using System.Security.Cryptography;
using System.Text;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests.Coverage;

/// <summary>
/// Every style member reaches Photon (#2527), read where Photon's output is whole: the Reference backend's pixels, in
/// both modes, with the semantics tree and the frame's regions beside them. A cursor or a label changes no pixel, and
/// comparing display lists would pass a command field no backend reads. The Reference backend is the one that runs in
/// CI with no GPU, and the one <c>MetalParityTests</c> and <c>VulkanParityTests</c> hold the GPU backends to.
/// <para>
/// The text service is <see cref="StyleEncodingRasterizer"/>, which draws whatever it is handed, and the image service
/// <see cref="SourcePictures"/>, which answers every source: what this suite reads is what the realizer hands them.
/// </para>
/// </summary>
public class StyleCoverageTests : StyleCoverageSuite
{
    private const int Width = 280;
    private const int Height = 240;

    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>
    /// The members whose sample may move the box, which its layout reads: its own size, its padding and its border (the
    /// content sits inside both, on Photon as in a CSS border box, and the box's height hugs it), and the look it hands
    /// what it holds, whose height it hugs.
    /// </summary>
    private static readonly string[] LayoutMembers =
    [
        "BoxStyle.Width", "BoxStyle.Height", "BoxStyle.MinWidth", "BoxStyle.MinHeight", "BoxStyle.MaxWidth",
        "BoxStyle.MaxHeight", "BoxStyle.AspectRatio", "BoxStyle.Padding", "BoxStyle.BorderWidth", "BoxStyle.BorderSides",
        "BoxStyle.Content",
    ];

    protected override string Realizer => "Photon";

    internal override StageMedium Medium => StageMedium.Screen;

    protected override string BaselinePath => ShrinkingBaseline.PathOf("style-coverage.photon.baseline.txt");

    protected override string? Draw(VisualNode part)
    {
        var print = new StringBuilder();
        foreach (var mode in new[] { ThemeMode.Light, ThemeMode.Dark })
        {
            var host = Host(part, mode);
            print.Append(Picture(host, host.RenderFrame(Builder(out var builder)), builder));
        }
        return print.ToString();
    }

    /// <summary>The part changed into <paramref name="to"/> after a frame of <paramref name="from"/>, read 60 ms into the
    /// change: inside the stage's transition, and inside any sample's.</summary>
    protected override string? DrawMotion(VisualNode from, VisualNode to)
    {
        var print = new StringBuilder();
        foreach (var mode in new[] { ThemeMode.Light, ThemeMode.Dark })
        {
            var part = new SwappedPart(from);
            var host = Host(part, mode);
            host.RenderFrame(new DisplayListBuilder(), 0);
            part.SwapTo(to);
            host.RenderFrame(new DisplayListBuilder(), 1000);
            print.Append(Picture(host, host.RenderFrame(Builder(out var builder), 1060), builder));
        }
        return print.ToString();
    }

    /// <summary>
    /// A paint member's sample leaves the stage's layout as it was: the box's bounds on Photon's measure are the same for
    /// the stage and for the probe. A sample that moved the box would change every pixel and pass a paint member nobody
    /// draws; only the members its layout reads may move it.
    /// </summary>
    [Fact]
    public void APaintMembersSample_LeavesTheBoxWhereItWas()
    {
        var moved = new List<string>();
        var asked = 0;
        foreach (var (path, reference, sample) in Probes().Where(probe => probe.Path.Root == typeof(BoxStyle)))
        {
            asked++;
            if (BoxBounds(reference) != BoxBounds(reference.With(path, sample))) moved.Add(path.Name);
        }

        asked.Should().BeGreaterThan(100, "the box's members are asked about");
        moved.Should().NotBeEmpty("a size member's sample moves the box, or this check could not see a move");
        moved.Where(name => !LayoutMembers.Any(member => name == member || name.Length > member.Length
                                                           && name.StartsWith(member, StringComparison.Ordinal) && name[member.Length] is '.' or '='))
            .Should().BeEmpty("a paint member's sample changes the paint and leaves the box where the stage has it");
    }

    private static Rect BoxBounds(StyleStage stage)
    {
        var rest = stage.Parts(typeof(BoxStyle), StageMedium.Screen)[0].Node;
        var frame = Host(rest, ThemeMode.Light).RenderFrame(new DisplayListBuilder());
        return Find(frame.Root)?.Bounds ?? throw new InvalidOperationException("The stage's box is not in the frame.");

        static LayoutNode? Find(LayoutNode node) =>
            node.Source.Key == StyleStage.BoxKey ? node : node.Children.Select(Find).FirstOrDefault(found => found is not null);
    }

    /// <summary>A host at a text scale of 1.3, as an OS that enlarges text sets it (1.5 made Photon's own body roles, which now grow to 2,
    /// taller than the minimums and the repeats the probes sample), so a style's scaling
    /// (<see cref="TypeStyle.Scaling"/>) has something to scale.</summary>
    private static PhotonHost Host(VisualNode root, ThemeMode mode) =>
        new(root, Theme, TestSettings.In(mode) with { TypeScale = TypeScale.Proportional(1.3f) }, Width, Height)
    {
        TextRasterizer = new StyleEncodingRasterizer(),
        IconRasterizer = new PortableIconRasterizer(),
        ImageLoader = new SourcePictures(),
        SmoothScroll = false,
    };

    private static DisplayListBuilder Builder(out DisplayListBuilder builder) => builder = new DisplayListBuilder();

    /// <summary>The pixels' hash, then what no pixel shows: the semantics tree and the frame's regions.</summary>
    private static string Picture(PhotonHost host, RealizeResult frame, DisplayListBuilder builder)
    {
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(Width, Height);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[Width * Height * 4];
        surface.ReadPixelsSrgb(pixels);

        var print = new StringBuilder(Convert.ToHexString(SHA256.HashData(pixels))).Append('\n');
        foreach (var node in host.Semantics()) print.Append(node).Append('\n');
        foreach (var region in frame.CursorRegions) print.Append("cursor ").Append(region).Append('\n');
        foreach (var region in frame.HoverRegions) print.Append("hover ").Append(region.Bounds).Append('\n');
        foreach (var region in frame.HitRegions) print.Append("hit ").Append(region.Bounds).Append('\n');
        foreach (var region in frame.LinkRegions) print.Append("link ").Append(region).Append('\n');
        foreach (var region in frame.ScrollRegions) print.Append("scroll ").Append(region.Bounds).Append(' ').Append(region.MaxOffset).Append('\n');
        return print.ToString();
    }
}
