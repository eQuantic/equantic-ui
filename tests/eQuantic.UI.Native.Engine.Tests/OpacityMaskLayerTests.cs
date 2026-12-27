using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A masked group layer on the Reference backend (#1938), the normative drawer: a white box under each mask of
/// the vocabulary, on a transparent ground, read back pixel by pixel against
/// <see cref="OpacityGradient.OpacityAt"/> at the pixel centre's LOCAL point. Every number is the vocabulary's,
/// computed here from the formulas the design records and never from the code under test, so the geometry the
/// layer carries and the stops it reads are both held.
/// </summary>
public class OpacityMaskLayerTests
{
    private const int Width = 220;
    private const int Height = 140;

    /// <summary>The box the masks fade: 200 × 120, on whole pixels, so its edges are crisp.</summary>
    private static readonly Rect Box = new(10, 10, 200, 120);

    private static readonly Dictionary<string, OpacityGradient> Masks = new()
    {
        // Cura's hero: an ellipse of 70% of each side, centred at (70%, 35%), opaque to 35% and gone by 76%.
        ["hero-ellipse"] = new RadialOpacityGradient(new(0.7f, 0.35f), RadialExtent.Fraction(0.7f, 0.7f),
            [new(0.35f, 1), new(0.76f, 0)]),
        ["closest-side-wide"] = new RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.ClosestSide,
            [new(0, 1), new(1, 0)]),
        ["off-centre-farthest-corner"] = new RadialOpacityGradient(new(0.2f, 0.8f), RadialExtent.FarthestCorner,
            [new(0, 1), new(1, 0.2f)]),
        ["dp-extent"] = new RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.Dp(70, 40),
            [new(0, 1), new(0.5f, 0.4f), new(1, 0)]),
        ["linear-135"] = new LinearOpacityGradient(135, [new(0, 1), new(1, 0)]),
        ["linear-200-three-stops"] = new LinearOpacityGradient(200, [new(0, 1), new(0.5f, 0.25f), new(1, 0.8f)]),
        // The stop rules CSS has, each one a row of the design's table.
        ["hard-stop"] = new LinearOpacityGradient(90, [new(0.5f, 1), new(0.5f, 0)]),
        ["out-of-order"] = new LinearOpacityGradient(90, [new(0.6f, 1), new(0.3f, 0)]),
        ["beyond-the-range"] = new LinearOpacityGradient(90, [new(-0.5f, 1), new(1.5f, 0)]),
        ["single-stop"] = new LinearOpacityGradient(90, [new(0.3f, 0.5f)]),
        ["eight-stops"] = new LinearOpacityGradient(90,
            [new(0, 1), new(0.15f, 0), new(0.3f, 0.9f), new(0.45f, 0.1f), new(0.6f, 0.8f), new(0.75f, 0.2f),
             new(0.9f, 0.7f), new(1, 0.3f)]),
        // A centre on the side the closest-side ellipse reaches: a radius of nothing on x.
        ["degenerate-radius"] = new RadialOpacityGradient(new(0, 0.5f), RadialExtent.ClosestSide,
            [new(0, 1), new(1, 0)]),
    };

    public static TheoryData<string> Names
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var name in Masks.Keys) data.Add(name);
            return data;
        }
    }

    // ---- the scene -----------------------------------------------------------------------------

    /// <summary>A masked layer of <paramref name="mask"/> over <see cref="Box"/> in the builder's current space.</summary>
    internal static void PushMask(DisplayListBuilder builder, OpacityGradient mask, Rect box) =>
        builder.PushOpacityMaskLayer(box, mask.Accept(OpacityMaskGeometry.Shared, box),
            new MaskStops(mask.Resolved).Texture());

    private static byte[] Render(Action<DisplayListBuilder> compose, int width = Width, int height = Height)
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.Transparent);
        compose(builder);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(width, height);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[width * height * 4];
        surface.ReadPixelsSrgb(pixels);
        return pixels;
    }

    private static byte[] WhiteBoxUnder(OpacityGradient mask) => Render(b =>
    {
        PushMask(b, mask, Box);
        b.FillRect(Box, Paint.Solid(Color.White));
        b.PopLayer();
    });

    private static int Alpha(byte[] pixels, int x, int y, int width = Width) => pixels[(y * width + x) * 4 + 3];

    // ---- the vocabulary's own answer, from its formulas ----------------------------------------

    /// <summary>
    /// The opacity at a point of the box (relative to the box's own origin), from CSS Images' formulas as the
    /// design writes them: t along the gradient line for a linear mask, the elliptical distance for a radial.
    /// </summary>
    private static float Expected(OpacityGradient mask, Size box, Point at)
    {
        switch (mask)
        {
            case LinearOpacityGradient linear:
            {
                var radians = linear.Angle * MathF.PI / 180;
                var (sin, cos) = (MathF.Sin(radians), -MathF.Cos(radians));
                var length = MathF.Abs(box.Width * sin) + MathF.Abs(box.Height * cos);
                var t = ((at.X - box.Width / 2) * sin + (at.Y - box.Height / 2) * cos) / length + 0.5f;
                return mask.OpacityAt(t);
            }
            case RadialOpacityGradient radial:
            {
                var radii = radial.Extent.RadiiOn(radial.Center, box);
                var dx = at.X - radial.Center.X * box.Width;
                var dy = at.Y - radial.Center.Y * box.Height;
                // CSS's degenerate ellipse: a radius of nothing is infinitely far off its centre line.
                if ((radii.Width <= 0 && dx != 0) || (radii.Height <= 0 && dy != 0)) return mask.OpacityAt(float.PositiveInfinity);
                var x = radii.Width > 0 ? dx / radii.Width : 0;
                var y = radii.Height > 0 ? dy / radii.Height : 0;
                return mask.OpacityAt(MathF.Sqrt(x * x + y * y));
            }
            default:
                throw new NotSupportedException(mask.GetType().Name);
        }
    }

    // ---- every mask, pixel by pixel ------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Names))]
    public void TheAlpha_AtEveryPixelCentre_IsTheMasksOpacityThere_Within1Of255(string name)
    {
        var mask = Masks[name];
        var pixels = WhiteBoxUnder(mask);

        var worst = 0f;
        var at = (X: -1, Y: -1);
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var inside = Box.Contains(new Point(x + 0.5f, y + 0.5f));
                var expected = inside
                    ? Expected(mask, Box.Size, new Point(x + 0.5f - Box.X, y + 0.5f - Box.Y)) * 255f
                    : 0f;
                var difference = MathF.Abs(Alpha(pixels, x, y) - expected);
                if (difference > worst) (worst, at) = (difference, (x, y));
            }
        }
        worst.Should().BeLessThanOrEqualTo(1f, $"the worst pixel of the {name} mask is ({at.X}, {at.Y})");
    }

    [Fact]
    public void AHardStop_IsAsHardAsTheBrowsersDrawIt_EveryPixelOpaqueOrGone()
    {
        var pixels = WhiteBoxUnder(Masks["hard-stop"]);

        var strays = new List<(int X, int Y, int Alpha)>();
        for (var y = (int)Box.Top; y < (int)Box.Bottom; y++)
            for (var x = (int)Box.Left; x < (int)Box.Right; x++)
                if (Alpha(pixels, x, y) is not (0 or 255)) strays.Add((x, y, Alpha(pixels, x, y)));

        strays.Should().BeEmpty("a step of one texel is nothing a filter may soften");
        Alpha(pixels, 109, 70).Should().Be(255, "just before the step at the middle (x = 110)");
        Alpha(pixels, 110, 70).Should().Be(0, "from the step on, the later stop's opacity holds");
    }

    /// <summary>
    /// Why the stops are a data texture read by <c>Load</c>, never a ramp read through a filter: a ramp of 256 texels
    /// sampled linearly puts a hard stop's two opacities one texel apart, 0.78 dp on a 200 dp ray, and the pixel
    /// beside the step reads the blend. This is the model of that sampler (texel centres at (i + 0.5) / 256, linear
    /// between them, held at the ends), and the pixel it gets wrong is one the layer draws exactly.
    /// </summary>
    [Fact]
    public void AFilteredRampOfTheSameStops_WouldSoftenAHardStop_WhereTheDataTextureDoesNot()
    {
        var mask = new LinearOpacityGradient(90, [new(0.502f, 1), new(0.502f, 0)]);
        const float t = (100.5f - 0f) / 200f; // the pixel centre at x = 100.5 of a 200 dp box
        float Filtered(float position)
        {
            var at = Math.Clamp(position * 256 - 0.5f, 0, 255);
            var below = (int)MathF.Floor(at);
            var above = Math.Min(255, below + 1);
            var weight = at - below;
            float Texel(int i) => mask.OpacityAt((i + 0.5f) / 256);
            return Texel(below) + (Texel(above) - Texel(below)) * weight;
        }

        var pixels = WhiteBoxUnder(mask);

        mask.OpacityAt(t).Should().Be(0, "the exact answer: the pixel is past the step");
        Filtered(t).Should().BeGreaterThan(0.5f, "the filtered ramp's answer: most of the opacity before the step");
        Alpha(pixels, (int)(Box.X + 100), 70).Should().Be(0, "and the layer draws the exact one");
        Alpha(pixels, (int)(Box.X + 99), 70).Should().Be(255, "the pixel before the step is whole");
    }

    [Fact]
    public void TheRadialsRadii_AreTheVocabulary_NotAGuess_OnTheHerosEllipse()
    {
        var pixels = WhiteBoxUnder(Masks["hero-ellipse"]);

        // The ellipse is centred at (70%, 35%) of 200 × 120 = (140, 42) in the box, radii (140, 84): opaque out to
        // 35% of them (49, 29.4), gone by 76% (106.4, 63.84).
        var centre = (X: (int)(Box.X + 140), Y: (int)(Box.Y + 42));
        Alpha(pixels, centre.X, centre.Y).Should().Be(255, "inside the opaque core");
        Alpha(pixels, centre.X - 40, centre.Y).Should().Be(255, "40 of 49 dp along the major axis is still the core");
        Alpha(pixels, centre.X - 110, centre.Y).Should().Be(0, "110 dp out is past the 76% edge, 106.4");
        Alpha(pixels, centre.X, centre.Y + 70).Should().Be(0, "70 dp down is past the 76% edge, 63.84");
    }

    [Fact]
    public void ChildrenThatOverlap_InsideTheMask_AreOneGroup_NeverBlendedTwice()
    {
        var mask = new LinearOpacityGradient(90, [new(0, 0.5f)]);
        var pixels = Render(b =>
        {
            PushMask(b, mask, Box);
            b.FillRect(new Rect(20, 20, 60, 60), Paint.Solid(Color.White));
            b.FillRect(new Rect(50, 50, 60, 60), Paint.Solid(Color.White));
            b.PopLayer();
        });

        Alpha(pixels, 30, 30).Should().BeInRange(127, 128, "one square at half");
        Alpha(pixels, 60, 60).Should().BeInRange(127, 128,
            "where the two overlap the group is still half, as opacity composites a group; blended draw by draw it would be 191");
    }

    // ---- under a transform ---------------------------------------------------------------------

    [Fact]
    public void AtTwoAndAHalfDevicePixelsADp_UnderAThirtyDegreeTurn_TheMask_IsEvaluatedInTheNodesLocalSpace()
    {
        var mask = new RadialOpacityGradient(new(0.7f, 0.35f), RadialExtent.Fraction(0.7f, 0.7f),
            [new(0.35f, 1), new(0.76f, 0)]);
        var local = new Rect(0, 0, 120, 70);
        const int side = 520;
        var transform = default(Matrix2D);
        var pixels = Render(b =>
        {
            b.PushTransform(Matrix2D.Translation(120, 30));
            b.PushTransform(Matrix2D.Scale(2.625f, 2.625f));
            b.PushTransform(Matrix2D.Rotation(30 * MathF.PI / 180));
            transform = b.CurrentTransform;
            PushMask(b, mask, local);
            b.FillRect(local, Paint.Solid(Color.White));
            b.PopLayer();
            b.Pop();
            b.Pop();
            b.Pop();
        }, side, side);

        var inverse = transform.Invert()!.Value;
        var checkedPixels = 0;
        var covered = 0;
        var worst = 0f;
        var worstAt = (X: -1, Y: -1);
        for (var y = 0; y < side; y++)
        {
            for (var x = 0; x < side; x++)
            {
                var at = inverse.Transform(new Point(x + 0.5f, y + 0.5f));
                // Interior only: the white box's own edge antialiases under a turn, and that is not the mask's.
                if (at.X < 1 || at.Y < 1 || at.X > local.Width - 1 || at.Y > local.Height - 1) continue;
                var expected = Expected(mask, local.Size, at) * 255f;
                var difference = MathF.Abs(Alpha(pixels, x, y, side) - expected);
                if (difference > worst) (worst, worstAt) = (difference, (x, y));
                checkedPixels++;
                if (Alpha(pixels, x, y, side) > 0) covered++;
            }
        }
        worst.Should().BeLessThanOrEqualTo(1f, $"the worst pixel is ({worstAt.X}, {worstAt.Y})");
        checkedPixels.Should().BeGreaterThan(40_000, "a 120 × 70 dp box at 2.625 is about 58 000 device pixels");
        covered.Should().BeGreaterThan(10_000, "the hero's ellipse leaves a large part of the box showing");
    }

    /// <summary>
    /// Under a turn the node's edge crosses pixels, and the mask cuts there as a fill's edge is drawn: each pixel keeps
    /// the share of it the rect covers, its distance to the edge in device pixels, from 0 a half pixel out to whole a
    /// half pixel in. A test of the pixel centre alone, in or out, drew the turned edge as a staircase: nothing below
    /// half, then the child's whole coverage. The child overflows the node, so the edge here is the mask's alone.
    /// </summary>
    [Fact]
    public void UnderATurn_TheNodesEdge_IsAntialiased_AsAFillsEdgeIs_NotAStaircase()
    {
        var mask = new LinearOpacityGradient(90, [new(0, 1)]);
        var local = new Rect(0, 0, 120, 70);
        var transform = default(Matrix2D);
        var pixels = Render(b =>
        {
            b.PushTransform(Matrix2D.Translation(50, 10));
            b.PushTransform(Matrix2D.Rotation(30 * MathF.PI / 180));
            transform = b.CurrentTransform;
            PushMask(b, mask, local);
            b.FillRect(local.Inflate(20), Paint.Solid(Color.White));
            b.PopLayer();
            b.Pop();
            b.Pop();
        });

        var inverse = transform.Invert()!.Value;
        var worst = 0f;
        var worstAt = (X: -1, Y: -1);
        var partial = 0;
        var outsideButShowing = 0;
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var at = inverse.Transform(new Point(x + 0.5f, y + 0.5f));
                // The signed distance to the rect's edge (negative inside), at a scale of 1 a dp is a device pixel.
                var qx = MathF.Abs(at.X - local.Width / 2) - local.Width / 2;
                var qy = MathF.Abs(at.Y - local.Height / 2) - local.Height / 2;
                var distance = MathF.Sqrt(MathF.Pow(MathF.Max(qx, 0), 2) + MathF.Pow(MathF.Max(qy, 0), 2))
                    + MathF.Min(MathF.Max(qx, qy), 0);
                var expected = Math.Clamp(0.5f - distance, 0f, 1f) * 255f;
                var alpha = Alpha(pixels, x, y);
                var difference = MathF.Abs(alpha - expected);
                if (difference > worst) (worst, worstAt) = (difference, (x, y));
                if (expected is > 0 and < 255) partial++;
                if (distance > 0 && alpha > 0) outsideButShowing++;
            }
        }

        worst.Should().BeLessThanOrEqualTo(1f, $"the worst pixel is ({worstAt.X}, {worstAt.Y})");
        partial.Should().BeGreaterThan(300, "the turned edge crosses some 380 pixels");
        outsideButShowing.Should().BeGreaterThan(100, "a pixel whose centre is just outside keeps the share the rect covers");
    }

    // ---- inside what draws around it -----------------------------------------------------------

    [Fact]
    public void InsideARoundedClip_TheMaskTimesTheClipsCoverage_Applies()
    {
        var mask = new LinearOpacityGradient(90, [new(0, 0.5f)]);
        var pixels = Render(b =>
        {
            b.PushClip(new RRect(Box, new CornerRadii(40)));
            PushMask(b, mask, Box);
            b.FillRect(Box, Paint.Solid(Color.White));
            b.PopLayer();
            b.PopClip();
        });

        Alpha(pixels, 110, 70).Should().BeInRange(127, 128, "the middle is the mask's half");
        Alpha(pixels, 11, 11).Should().Be(0, "the corner the rounded clip cuts");
        Alpha(pixels, 30, 30).Should().BeInRange(127, 128, "inside the arc the mask keeps what the clip's coverage leaves");
    }

    [Fact]
    public void NestedInAGroupOfHalfOpacity_EachPixelIsTheProductOfBothAlphas()
    {
        var mask = new LinearOpacityGradient(90, [new(0, 0.5f)]);
        var pixels = Render(b =>
        {
            b.PushLayer(0.5f);
            PushMask(b, mask, Box);
            b.FillRect(Box, Paint.Solid(Color.White));
            b.PopLayer();
            b.PopLayer();
        });

        Alpha(pixels, 110, 70).Should().BeInRange(63, 64, "half of a half");
    }

    [Fact]
    public void AroundAGroupOfHalfOpacity_OverlappingChildrenOfTheGroupDoNotDoubleBlend()
    {
        var mask = new LinearOpacityGradient(90, [new(0, 0.5f)]);
        var pixels = Render(b =>
        {
            PushMask(b, mask, Box);
            b.PushLayer(0.5f);
            b.FillRect(new Rect(20, 20, 60, 60), Paint.Solid(Color.White));
            b.FillRect(new Rect(50, 50, 60, 60), Paint.Solid(Color.White));
            b.PopLayer();
            b.PopLayer();
        });

        Alpha(pixels, 30, 30).Should().BeInRange(63, 64, "the group's half, then the mask's half");
        Alpha(pixels, 60, 60).Should().BeInRange(63, 64, "the overlap is the same: the group composited once inside the mask");
    }

    [Fact]
    public void AChildThatOverflowsTheNode_IsCutAtItsBounds()
    {
        var mask = new LinearOpacityGradient(90, [new(0, 1)]);
        var pixels = Render(b =>
        {
            PushMask(b, mask, Box);
            b.FillRect(Box.Inflate(40), Paint.Solid(Color.White));
            b.PopLayer();
        });

        Alpha(pixels, 5, 70).Should().Be(0, "5 dp left of the node: the child's overflow is cut");
        Alpha(pixels, 215, 70).Should().Be(0);
        Alpha(pixels, 110, 3).Should().Be(0);
        Alpha(pixels, 110, 70).Should().Be(255, "inside, the child is whole");
        Alpha(pixels, 10, 10).Should().Be(255, "the node's first pixel");
        Alpha(pixels, 209, 129).Should().Be(255, "the node's last pixel");
        Alpha(pixels, 210, 129).Should().Be(0, "one past it");
    }

    [Fact]
    public void ALayerAlone_WithNoMask_IsNotTheMaskedLayer()
    {
        // The plain group layer keeps its Solid paint, its alpha and no texture: nothing here changed it.
        var builder = new DisplayListBuilder();
        builder.PushLayer(0.5f);
        builder.PopLayer();
        var begin = builder.Build().Commands[0];

        begin.OpacityMask.Should().BeNull();
        begin.Paint.Kind.Should().Be(PaintKind.Solid);
    }
}
