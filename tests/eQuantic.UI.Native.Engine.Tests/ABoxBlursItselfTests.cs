using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// <see cref="BoxStyle.Blur"/> on Photon (#2914): the browser's <c>filter: blur()</c>, to its radius, over everything the
/// box draws and past its bounds, before the box's opacity and before what cuts the box.
/// </summary>
public class ABoxBlursItselfTests(ITestOutputHelper output)
{
    public enum Target { Reference, Metal }

    private const int Side = 560;
    private static readonly ColorToken Black = new(Color.FromRgb(0, 0, 0));
    private static readonly ColorToken White = new(Color.FromRgb(255, 255, 255));

    private static VisualNode At(float x, float y, VisualNode child)
    {
        var stack = new Stack();
        stack.Add(new Positioned(child, top: y, start: x));
        return stack;
    }

    private static Box Square(float blur, float corner = 0) => new(new BoxStyle
    {
        Width = 100, Height = 100, Background = Black, CornerRadius = new CornerRadii(corner), Blur = blur,
    });

    /// <summary>One channel of the page, white with <paramref name="shown"/> on it, in device pixels.</summary>
    private static byte[,] Draw(Target target, VisualNode shown, int device = 1, float timeMs = 0)
    {
        if (target == Target.Metal) Skip.IfNot(OperatingSystem.IsMacOS() && MetalBackend.IsSupported, "No Metal device on this host.");
        var page = new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Background = White }, shown);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, Side, Side) { RenderScale = device };
        host.RenderFrame(new DisplayListBuilder(), timeMs);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, timeMs);
        return Pixels(target, builder.Build(), Side * device);
    }

    private static byte[,] Pixels(Target target, DisplayList list, int side)
    {
        using IRenderBackend backend = target == Target.Metal ? new MetalBackend() : new ReferenceBackend();
        using var surface = backend.CreateSurface(side, side);
        backend.Render(list, surface);
        var bytes = new byte[side * side * 4];
        surface.ReadPixelsSrgb(bytes);
        var channel = new byte[side, side];
        for (var y = 0; y < side; y++)
            for (var x = 0; x < side; x++)
                channel[x, y] = bytes[(y * side + x) * 4];
        return channel;
    }

    /// <summary>
    /// What Chrome 159 draws of a black box 100 px a side at (230, 230) of a white page under <c>filter: blur()</c>, a
    /// channel of the page every 10 CSS px from 100 to 280 along the row at 280: read from its screenshot at a device scale
    /// of 1 and of 2.
    /// </summary>
    public static TheoryData<Target, bool, float, int, int[]> Browser()
    {
        var data = new TheoryData<Target, bool, float, int, int[]>();
        foreach (var target in Enum.GetValues<Target>())
        {
            data.Add(target, true, 4, 1, [255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 253, 119, 1, 0, 0, 0, 0]);
            data.Add(target, true, 4, 2, [255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 253, 125, 1, 0, 0, 0, 0]);
            data.Add(target, true, 16, 1, [255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 248, 233, 196, 141, 81, 37, 13, 4, 1]);
            data.Add(target, true, 16, 2, [255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 249, 233, 197, 142, 83, 37, 13, 4, 1]);
            data.Add(target, true, 64, 1, [252, 251, 250, 248, 247, 244, 240, 235, 231, 226, 220, 215, 209, 204, 199, 194, 191, 189, 189]);
            data.Add(target, true, 64, 2, [252, 251, 250, 249, 247, 244, 240, 235, 231, 226, 220, 215, 209, 204, 199, 194, 191, 189, 189]);
            data.Add(target, false, 4, 1, [255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 253, 115, 1, 0, 0, 0, 0]);
            data.Add(target, false, 4, 2, [255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 253, 121, 1, 0, 0, 0, 0]);
            data.Add(target, false, 16, 1, [255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 246, 226, 184, 124, 66, 26, 8, 1, 0]);
            data.Add(target, false, 16, 2, [255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 247, 227, 185, 125, 67, 26, 8, 1, 0]);
            data.Add(target, false, 64, 1, [252, 251, 249, 246, 244, 240, 236, 230, 224, 218, 212, 205, 198, 191, 186, 181, 178, 175, 175]);
            data.Add(target, false, 64, 2, [252, 251, 249, 246, 244, 240, 236, 230, 224, 218, 212, 205, 198, 191, 186, 181, 178, 175, 175]);
        }
        return data;
    }

    // A channel of 255: under two hundredths of the page's range, and the browser's own two scales differ by up to 6.
    private const int Near = 4;

    [SkippableTheory]
    [MemberData(nameof(Browser))]
    public void ABlurredBox_IsWhatTheBrowserDraws(Target target, bool disc, float blur, int device, int[] browser)
    {
        var drawn = Draw(target, At(230, 230, Square(blur, disc ? 50 : 0)), device);

        var row = browser.Select((_, i) => (int)drawn[(100 + i * 10) * device, 280 * device]).ToArray();
        output.WriteLine($"{target} {(disc ? "disc" : "square")} {blur} at {device}x: "
            + $"{row.Zip(browser, (ours, theirs) => Math.Abs(ours - theirs)).Max()} of 255 at most, {string.Join(' ', row)}");
        for (var i = 0; i < row.Length; i++)
            row[i].Should().BeCloseTo(browser[i], Near, $"at {100 + i * 10} px the browser draws {browser[i]}");
    }

    /// <summary>A box that starts where the page ends casts its glow onto the page: Chrome's row, every 10 px from 460.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    public void ABoxPastTheEdge_CastsOntoThePage(Target target)
    {
        int[] browser = [246, 244, 240, 236, 230, 224, 218, 212, 205, 198];

        var drawn = Draw(target, At(Side, 230, Square(64)));

        for (var i = 0; i < browser.Length; i++)
            ((int)drawn[460 + i * 10, 280]).Should().BeCloseTo(browser[i], Near, $"at {460 + i * 10} px the browser draws {browser[i]}");
    }

    /// <summary>A box against the window's edges is blurred as anywhere else: past an edge there is nothing, and not the box
    /// again.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference, 12)]
    [InlineData(Target.Metal, 12)]
    [InlineData(Target.Reference, 40)]
    [InlineData(Target.Metal, 40)]
    public void ABoxAgainstTheEdges_IsBlurredAsAnywhereElse(Target target, float blur)
    {
        var free = Draw(target, At(230, 230, Square(blur)));

        var first = Draw(target, At(0, 0, Square(blur)));
        var last = Draw(target, At(Side - 100, Side - 100, Square(blur)));

        for (var i = 0; i < 230; i += 5)
        {
            ((int)first[i, 50]).Should().BeCloseTo(free[230 + i, 280], 1, $"{i} px from the left edge");
            ((int)first[50, i]).Should().BeCloseTo(free[280, 230 + i], 1, $"{i} px from the top edge");
            ((int)last[Side - 1 - i, Side - 50]).Should().BeCloseTo(free[329 - i, 280], 1, $"{i} px from the right edge");
            ((int)last[Side - 50, Side - 1 - i]).Should().BeCloseTo(free[280, 329 - i], 1, $"{i} px from the bottom edge");
        }
    }

    private static void Same(byte[,] drawn, byte[,] expected, int within, string because)
    {
        var worst = (Off: 0, X: 0, Y: 0);
        for (var y = 0; y < drawn.GetLength(1); y++)
        {
            for (var x = 0; x < drawn.GetLength(0); x++)
            {
                var off = Math.Abs(drawn[x, y] - expected[x, y]);
                if (off > worst.Off) worst = (off, x, y);
            }
        }
        worst.Off.Should().BeLessThanOrEqualTo(within, $"{because}, and it is off most at {worst.X}, {worst.Y}");
    }

    /// <summary>The blur is of what the box draws, whatever draws it: a child, and the border.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    public void WhatABoxHolds_IsBlurredWithIt(Target target)
    {
        var filled = Draw(target, At(230, 230, Square(12)));

        Same(Draw(target, At(230, 230, new Box(new BoxStyle { Width = 100, Height = 100, Blur = 12 },
            new Box(new BoxStyle { Width = 100, Height = 100, Background = Black })))), filled, 0, "a child is what its box draws");
        // A border as thick as half its box is the disc the fill is: on square corners it rounds what the fill does not.
        Same(Draw(target, At(230, 230, new Box(new BoxStyle
        {
            Width = 100, Height = 100, Blur = 12, BorderWidth = 50, BorderColor = Black, CornerRadius = new CornerRadii(50),
        }))), Draw(target, At(230, 230, Square(12, 50))), 2, "a border is what its box draws");
    }

    /// <summary>The box's opacity is of the blurred box, in the one layer both take.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    public void ABoxsOpacity_IsAppliedAfterItsBlur(Target target)
    {
        var whole = Draw(target, At(230, 230, Square(12)));

        var half = Draw(target, At(230, 230, new Box(new BoxStyle
        {
            Width = 100, Height = 100, Background = Black, Blur = 12, Opacity = 0.5f,
        })));

        for (var x = 180; x < 330; x++)
            ((int)half[x, 280]).Should().BeCloseTo(255 - (255 - whole[x, 280]) / 2, 1, $"at {x}");
    }

    /// <summary>What cuts a blurred box cuts its glow, and takes nothing from the glow inside the cut.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    public void WhatCutsABlurredBox_CutsItAfterTheBlur(Target target)
    {
        var free = Draw(target, At(230, 230, Square(12)));

        var cut = Draw(target, At(230, 230, new Box(new BoxStyle { Width = 50, Height = 100, Clip = true }, At(0, 0, Square(12)))));

        // The clip's window stands at the box's corner and is as wide as half of it.
        for (var x = 232; x < 278; x++) ((int)cut[x, 280]).Should().BeCloseTo(free[x, 280], 1, $"at {x}, inside the cut");
        for (var x = 180; x < 229; x++) cut[x, 280].Should().Be(255, $"at {x}, outside it");
        for (var x = 282; x < 330; x++) cut[x, 280].Should().Be(255, $"at {x}, outside it");
    }

    /// <summary>A blurred box inside a box that is a layer is blurred there: the page behind is not what a blur needs.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    public void InsideALayer_ABoxStillBlurs(Target target)
    {
        var whole = Draw(target, At(230, 230, Square(12)));

        var inside = Draw(target, new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Opacity = 0.5f },
            At(230, 230, Square(12))));

        for (var x = 180; x < 330; x++)
            ((int)inside[x, 280]).Should().BeCloseTo(255 - (255 - whole[x, 280]) / 2, 1, $"at {x}");
    }

    /// <summary>The box's transform scales its blur with it, as it scales everything the box draws.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    public void AScaledBox_IsBlurredAsFarAsItIsLarge(Target target)
    {
        var large = Draw(target, At(230, 230, Square(16)));

        var scaled = Draw(target, At(255, 255, new Box(new BoxStyle
        {
            Width = 50, Height = 50, Background = Black, Blur = 8, Transform = Transform2D.Scale(2),
        })));

        Same(scaled, large, 1, "half the box and half the blur, twice as large");
    }

    /// <summary>A transition of the filters glides the blur: half-way there it is between the two.</summary>
    [Fact]
    public void ATransitionOfTheFilters_GlidesTheBlur()
    {
        var blur = 0f;
        VisualNode Page() => At(230, 230, new Box(new BoxStyle
        {
            Width = 100, Height = 100, Background = Black, Blur = blur,
            Transition = new TransitionSpec(StyleChannels.Filters, 100),
        }));
        var page = new Rebuilt(Page);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, Side, Side);
        float Blurred(float at)
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, at);
            var layers = builder.Build().Commands.ToArray().Where(c => c.Kind == DrawCommandKind.BeginLayer).ToArray();
            return layers.Length == 0 ? 0 : layers.Single().LayerBlur;
        }

        Blurred(0).Should().Be(0);
        blur = 20;
        page.Again();
        Blurred(1000);
        Blurred(1050).Should().BeInRange(2, 18);
        Blurred(1200).Should().Be(20);
    }

    /// <summary>A page its test builds again.</summary>
    private sealed class Rebuilt(Func<VisualNode> page) : StatefulComponent
    {
        public void Again() => SetState(() => { });
        public override VisualNode Build(ComponentContext context) => page();
    }
}
