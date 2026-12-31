using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.Golden;

/// <summary>
/// The shared scene catalog behind the cross-backend contract (plan M0: "the same N golden images
/// pass on Metal, Vulkan, Reference within tolerance"). ONE definition per scene, consumed twice:
/// <see cref="GoldenSceneTests"/> matches the Reference render against the repo goldens (normative),
/// and <see cref="MetalParityTests"/> renders the same display lists on the GPU and fuzzy-compares
/// against the Reference. Scenes are deliberately small (160×120) and quantized-color so the golden
/// images stay tiny and reviewable in the repo.
/// </summary>
public static class GoldenScenes
{
    public const int Width = 160;
    public const int Height = 120;

    private static readonly Color Background = Color.FromRgb(24, 26, 32);   // dark slate
    private static readonly Color Accent = Color.FromRgb(64, 156, 255);     // primary blue
    private static readonly Color Warm = Color.FromRgb(255, 122, 61);       // orange
    private static readonly Color Mint = Color.FromRgb(52, 199, 130);       // green

    private static readonly Dictionary<string, Action<DisplayListBuilder>> Scenes = new()
    {
        ["clear"] = _ => { },

        ["solid-rect"] = b =>
            b.FillRect(new Rect(30, 25, 100, 70), Paint.Solid(Accent)),

        // Blending correctness: two 50%-alpha rects; the overlap must composite src-over in linear space.
        ["translucent-overlap"] = b =>
        {
            b.FillRect(new Rect(20, 20, 80, 60), Paint.Solid(Warm.WithOpacity(0.5f)));
            b.FillRect(new Rect(60, 40, 80, 60), Paint.Solid(Accent.WithOpacity(0.5f)));
        },

        ["rrect-uniform"] = b =>
            b.FillRRect(new RRect(new Rect(30, 20, 100, 80), new CornerRadii(16)), Paint.Solid(Mint)),

        ["rrect-per-corner"] = b =>
            b.FillRRect(
                new RRect(new Rect(30, 20, 100, 80), new CornerRadii(TopLeft: 32, TopRight: 0, BottomRight: 16, BottomLeft: 8)),
                Paint.Solid(Accent)),

        // Radius 60 on a 120x50 box: vertical sides force the CSS proportional clamp → pill-ish shape.
        ["rrect-radius-overflow"] = b =>
            b.FillRRect(new RRect(new Rect(20, 35, 120, 50), new CornerRadii(60)), Paint.Solid(Warm)),

        ["circle"] = b =>
            b.FillRRect(new RRect(new Rect(55, 35, 50, 50), new CornerRadii(25)), Paint.Solid(Accent)),

        // W1: the annular sector, in the shapes a sunburst actually draws — a plain slice, a
        // ROUNDED slice with an angular gap, a slice shaded by the existing radial gradient, and a
        // full ring (sweep 2π, rounding 0). One scene, three judges.
        ["annular-sunburst"] = b =>
        {
            var c = new Point(80, 60);
            b.FillAnnularSector(c, 14, 26, -2.9f, -0.6f, Paint.Solid(Accent), rounding: 2);
            b.FillAnnularSector(c, 14, 26, -0.4f, 1.6f, Paint.Solid(Warm), rounding: 2);
            b.FillAnnularSector(c, 30, 48,
                -2.6f, -1.2f,
                Paint.Radial(c, 48, 48, Warm, Mint, GradientInterpolation.Straight), rounding: 3);
            b.FillAnnularSector(c, 30, 48, -1.0f, 0.9f, Paint.Solid(Mint));
            b.FillAnnularSector(c, 6, 10, 0, 2 * MathF.PI, Paint.Solid(Warm));
        },

        ["border"] = b =>
            b.StrokeRRect(new RRect(new Rect(30, 25, 100, 70), new CornerRadii(12)), 4, Paint.Solid(Mint)),

        ["border-over-fill"] = b =>
        {
            var shape = new RRect(new Rect(30, 25, 100, 70), new CornerRadii(12));
            b.FillRRect(shape, Paint.Solid(Accent.WithOpacity(0.35f)));
            b.StrokeRRect(shape, 3, Paint.Solid(Accent));
        },

        ["gradient-horizontal"] = b =>
            b.FillRect(new Rect(20, 30, 120, 60),
                Paint.Linear(new Point(20, 0), new Point(140, 0), Warm, Accent, GradientInterpolation.Straight)),

        ["gradient-diagonal-rrect"] = b =>
            b.FillRRect(new RRect(new Rect(25, 20, 110, 80), new CornerRadii(20)),
                Paint.Linear(new Point(25, 20), new Point(135, 100), Mint, Accent, GradientInterpolation.Straight)),

        // Rotate 30° around the rect center: exercises inverse-transform sampling + AA on slanted edges.
        ["transform-rotate"] = b =>
        {
            var center = new Point(80, 60);
            b.PushTransform(
                Matrix2D.Translation(-center.X, -center.Y)
                * Matrix2D.Rotation(30 * MathF.PI / 180)
                * Matrix2D.Translation(center.X, center.Y));
            b.FillRect(new Rect(40, 40, 80, 40), Paint.Solid(Warm));
            b.Pop();
        },

        // Uniform 2x scale about the origin: a 40x25/r6 shape lands as 80x50/r12 — AA width must stay ~1px.
        ["transform-scale"] = b =>
        {
            b.PushTransform(Matrix2D.Scale(2, 2));
            b.FillRRect(new RRect(new Rect(20, 17.5f, 40, 25), new CornerRadii(6)), Paint.Solid(Mint));
            b.Pop();
        },

        // Clip correctness: overflowing content (a rotated rect + gradient + circle) confined to a
        // rounded viewport — the ScrollView contract. Clip edges must anti-alias like shape edges.
        ["clip-rrect"] = b =>
        {
            var viewport = new RRect(new Rect(30, 20, 100, 80), new CornerRadii(16));
            b.PushClip(viewport);
            b.FillRect(new Rect(10, 30, 140, 25), Paint.Linear(new Point(10, 0), new Point(150, 0), Warm, Accent, GradientInterpolation.Straight));
            b.FillRRect(new RRect(new Rect(90, 50, 70, 70), new CornerRadii(35)), Paint.Solid(Mint));
            var center = new Point(50, 75);
            b.PushTransform(
                Matrix2D.Translation(-center.X, -center.Y)
                * Matrix2D.Rotation(20 * MathF.PI / 180)
                * Matrix2D.Translation(center.X, center.Y));
            b.FillRect(new Rect(20, 65, 60, 20), Paint.Solid(Accent.WithOpacity(0.7f)));
            b.Pop();
            b.PopClip();
            // Outside the clip, unaffected: proves the pop restored the unclipped state.
            b.FillRRect(new RRect(new Rect(140, 95, 14, 14), new CornerRadii(7)), Paint.Solid(Warm));
        },

        // The §05 analytic shadow: an elevated card (E2-ish blur) over the background, plus a
        // small-radius chip shadow — falloff must be smooth and hug the per-corner radii.
        // W4b: the Texture command — a deterministic A8 coverage raster (checker + ramp)
        // tinted by the paint, one copy clipped by an rrect. Nearest sampling on BOTH backends.
        ["texture-coverage"] = b =>
        {
            const int tw = 16, th = 12;
            var alpha = new byte[tw * th];
            for (var y = 0; y < th; y++)
                for (var x = 0; x < tw; x++)
                    alpha[y * tw + x] = (x / 2 + y / 2) % 2 == 0
                        ? (byte)255
                        : (byte)(x * 255 / (tw - 1));
            var raster = new TextureData(tw, th, alpha);
            b.Texture(new Rect(12, 12, 64, 48), Color.FromRgb(31, 111, 235), raster);
            b.PushClip(new RRect(new Rect(96, 24, 48, 48), new CornerRadii(16)));
            b.Texture(new Rect(88, 16, 64, 64), Mint, raster);
            b.PopClip();
        },

        // GROUP-OPACITY LAYERS (spec S1) — the scene that DISCRIMINATES a real offscreen layer from
        // the per-command-alpha approximation. Two opaque circles OVERLAP inside a 50% layer: with a
        // real layer the union composites once and the overlap looks identical to the rest; with the
        // approximation each circle blends separately and the overlap goes visibly darker. The
        // nested layer on the right multiplies alpha through two levels.
        ["layer-group-opacity"] = b =>
        {
            // NOTE: Build() already clears to Background. A second Clear here would diverge by
            // design — the Reference applies mid-stream Clears, the GPU backends honor only the
            // leading one (the documented spike fence) — and the parity gate catches it.
            b.PushLayer(0.5f);
            b.FillRRect(new RRect(new Rect(12, 20, 48, 48), new CornerRadii(24)),
                Paint.Solid(Color.FromRgb(0x5B, 0x88, 0xFF)));
            b.FillRRect(new RRect(new Rect(40, 20, 48, 48), new CornerRadii(24)),
                Paint.Solid(Color.FromRgb(0x5B, 0x88, 0xFF)));
            b.PopLayer();

            b.PushLayer(0.8f);
            b.FillRect(new Rect(96, 16, 52, 40), Paint.Solid(Color.FromRgb(0x80, 0xB8, 0x5C)));
            b.PushLayer(0.5f);
            b.FillRect(new Rect(104, 30, 52, 40), Paint.Solid(Color.FromRgb(0x9B, 0x8C, 0xFF)));
            b.PopLayer();
            b.PopLayer();

            // A layer with a CLIP still composites through the clip.
            b.PushClip(new RRect(new Rect(20, 80, 120, 30), new CornerRadii(15)));
            b.PushLayer(0.6f);
            b.FillRect(new Rect(16, 76, 60, 38), Paint.Solid(Color.FromRgb(0xF5, 0x9E, 0x0B)));
            b.FillRect(new Rect(60, 76, 60, 38), Paint.Solid(Color.FromRgb(0xF5, 0x9E, 0x0B)));
            b.PopLayer();
            b.PopClip();
        },

        // #2038 — layers ACROSS the surface's edge and PAST it. Those across it composite as before, only their
        // visible part showing: a group over the right edge, a masked box over the bottom, a group whose only fill is
        // past the edge but whose shadow's blur reaches in, and a group on screen holding one past the edge. Those
        // past it, a group below the surface, a masked box beyond the right edge and a group whose fill the clip cuts
        // away, draw nothing and take no target: the picture is the one they would have left, which is none of them.
        ["layers-across-and-past-the-edge"] = b =>
        {
            b.PushLayer(0.6f);
            b.FillRRect(new RRect(new Rect(124, 8, 60, 36), new CornerRadii(10)), Paint.Solid(Accent));
            b.FillRRect(new RRect(new Rect(140, 20, 60, 36), new CornerRadii(10)), Paint.Solid(Accent));
            b.PopLayer();

            OpacityMaskLayerTests.PushMask(b, new LinearOpacityGradient(180, [new(0, 1), new(1, 0.2f)]), new Rect(8, 96, 72, 48));
            b.FillRect(new Rect(8, 96, 72, 48), Paint.Solid(Warm));
            b.FillRRect(new RRect(new Rect(24, 104, 32, 32), new CornerRadii(16)), Paint.Solid(Accent));
            b.PopLayer();

            b.PushLayer(0.8f);
            var past = new RRect(new Rect(96, 124, 48, 24), new CornerRadii(8));
            b.ShadowRRect(past, offsetX: 0, offsetY: -2, blur: 16, spread: 0, Color.FromRgb(0, 0, 0).WithOpacity(0.6f));
            b.FillRRect(past, Paint.Solid(Mint));
            b.PopLayer();

            b.PushLayer(0.7f);
            b.FillRect(new Rect(8, 8, 56, 40), Paint.Solid(Mint));
            b.PushLayer(0.5f);
            b.FillRect(new Rect(8, 140, 56, 40), Paint.Solid(Warm));
            b.PopLayer();
            b.PopLayer();

            b.PushLayer(0.5f);
            b.FillRect(new Rect(0, 160, 160, 120), Paint.Solid(Warm));
            b.PopLayer();

            OpacityMaskLayerTests.PushMask(b, new LinearOpacityGradient(90, [new(0, 1), new(1, 0)]), new Rect(200, 40, 72, 48));
            b.FillRect(new Rect(200, 40, 72, 48), Paint.Solid(Accent));
            b.PopLayer();

            b.PushClip(new RRect(new Rect(120, 60, 30, 20), new CornerRadii(4)));
            b.PushLayer(0.9f);
            b.FillRect(new Rect(70, 60, 40, 30), Paint.Solid(Warm));
            b.PopLayer();
            b.PopClip();
        },

        // RADIAL gradients (the hero "spotlight"): a circular glow, an ELLIPTICAL one (the shape the
        // design actually uses — 800×500 at 20% 0%), and one fading to TRANSPARENT over a solid so
        // the alpha ramp is exercised, not just the hue ramp. Radii reuse the linear slots, so this
        // scene is also what proves the reinterpretation is wired identically on all three backends.
        ["gradient-radial"] = b =>
        {
            b.FillRect(new Rect(0, 0, 160, 120), Paint.Solid(new Color(0x0A, 0x0D, 0x1A, 255)));

            b.FillRect(new Rect(8, 8, 64, 64),
                Paint.Radial(new Point(40, 40), 32, 32,
                    Color.FromRgb(0x5B, 0x88, 0xFF), new Color(0x5B, 0x88, 0xFF, 0), GradientInterpolation.Straight));

            b.FillRect(new Rect(80, 8, 72, 48),
                Paint.Radial(new Point(96, 8), 64, 40,
                    Color.FromRgb(0x7A, 0x64, 0xFF), Color.FromRgb(0x80, 0xB8, 0x5C), GradientInterpolation.Straight));

            b.FillRRect(new RRect(new Rect(16, 78, 128, 34), new CornerRadii(12)),
                Paint.Radial(new Point(80, 95), 60, 18,
                    new Color(0xFF, 0xFF, 0xFF, 200), new Color(0xFF, 0xFF, 0xFF, 0), GradientInterpolation.Straight));
        },

        // GRADIENT TEXT: A8 coverage filled with a gradient TINT instead of a flat color. The axis
        // is LOCAL space and evaluates through the normative Paint.ColorAt on both rasterizers, so
        // this scene is what keeps the shader's lerp honest against the CPU reference. The second
        // copy runs the axis vertically under a clip, mixing the two free-slot features.
        ["texture-gradient-tint"] = b =>
        {
            const int tw = 24, th = 8;
            var alpha = new byte[tw * th];
            for (var y = 0; y < th; y++)
                for (var x = 0; x < tw; x++)
                    alpha[y * tw + x] = (byte)(y < 2 || y >= th - 2 ? 255 : (x * 255 / (tw - 1)));
            var raster = new TextureData(tw, th, alpha);

            b.Texture(new Rect(12, 16, 120, 32),
                Paint.Linear(new Point(12, 16), new Point(132, 16),
                    Color.FromRgb(0x8E, 0xB0, 0xFF), Color.FromRgb(0x7A, 0x64, 0xFF), GradientInterpolation.Straight),
                raster);

            b.PushClip(new RRect(new Rect(16, 60, 110, 40), new CornerRadii(12)));
            b.Texture(new Rect(12, 56, 120, 48),
                Paint.Linear(new Point(12, 56), new Point(12, 104),
                    Color.FromRgb(0x80, 0xB8, 0x5C), new Color(0x28, 0x49, 0xF0, 160), GradientInterpolation.Straight),
                raster);
            b.PopClip();
        },

        // W4 images: an Rgba8 texture (2×2 color quad) in the three fits' geometry — texel color
        // wins over the tint, alpha blends, the covered copy clips to an rrect.
        ["texture-rgba"] = b =>
        {
            var rgba = TextureData.Rgba(2, 2, new byte[]
            {
                255, 0, 0, 255,   0, 255, 0, 255,
                0, 0, 255, 255,   255, 255, 255, 128,
            });
            b.Texture(new Rect(10, 10, 60, 40), new Color(0, 0, 0, 255), rgba);
            b.PushClip(new RRect(new Rect(90, 14, 48, 48), new CornerRadii(14)));
            b.Texture(new Rect(84, 8, 60, 60), new Color(0, 0, 0, 255), rgba);
            b.PopClip();
        },

        // #1073 — glyphs with colours of their own, beside coverage in the ink: the same page in an opaque ink, in one of
        // another colour at half its opacity (the page fades and takes none of the colour), and cut by a rounded clip.
        ["color-glyphs"] = b =>
        {
            var letter = new TextureData(4, 4, [255, 255, 255, 255, 255, 0, 0, 255, 255, 0, 0, 255, 255, 255, 255, 255]);
            var face = TextureData.Rgba(4, 4, Face());
            b.Glyphs(new Rect(10, 14, 40, 40), Color.White, letter);
            b.Glyphs(new Rect(56, 14, 40, 40), Color.White, face);
            b.Glyphs(new Rect(10, 66, 40, 40), Accent.WithOpacity(0.5f), letter);
            b.Glyphs(new Rect(56, 66, 40, 40), Accent.WithOpacity(0.5f), face);
            b.PushClip(new RRect(new Rect(106, 14, 40, 40), new CornerRadii(20)));
            b.Glyphs(new Rect(106, 14, 40, 40), Color.White, face);
            b.PopClip();
        },

        // #1937 — a tile layer: one Rgba8 tile repeated over its area in ONE command, at a fractional
        // period and phase under a scale, filtered linearly in premultiplied light (the translucent
        // texel lends its neighbour no colour), wrapping across the seam, inside a rounded clip, at an
        // opacity; and a second layer spaced across and once down, whose gaps show the page.
        ["tiled-texture"] = b =>
        {
            var tile = TiledTile();
            b.PushTransform(Matrix2D.Scale(1.3f, 1.3f));
            b.PushClip(new RRect(new Rect(6, 6, 108, 62), new CornerRadii(12)));
            b.TiledTexture(new Rect(6, 6, 108, 62), tile,
                new Tiling(new Point(10.4f, 7.7f), new Size(13.7f, 11.3f), new Size(13.7f, 11.3f), true, true), 0.85f);
            b.PopClip();
            b.Pop();
            b.TiledTexture(new Rect(8, 96, 144, 18), tile,
                new Tiling(new Point(8, 99), new Size(23.5f, 12), new Size(15, 12), true, false), 1f);
        },

        // The same sampling under a rotation: the tiles turn with the transform, and stay seamless.
        ["tiled-texture-rotated"] = b =>
        {
            b.PushTransform(Matrix2D.Translation(-80, -60) * Matrix2D.Rotation(0.35f) * Matrix2D.Translation(80, 60));
            b.TiledTexture(new Rect(20, 15, 120, 90), TiledTile(),
                new Tiling(new Point(20, 15), new Size(17.25f, 13.5f), new Size(17.25f, 13.5f), true, true), 1f);
            b.Pop();
        },

        // #1938 — an opacity mask: eight masks on one surface, each fading a box of two overlapping colours (the
        // overlap shows the group composites once). A linear fade, a diagonal, a radial to the farthest corner, one
        // that stops at the closest side, a HARD stop (every pixel opaque or gone: no filter may soften it), stops
        // out of order, offsets past 0 and 1, and eight stops. The stops are read from a data texture on the GPU.
        ["opacity-mask-layer"] = b =>
        {
            OpacityGradient[] masks =
            [
                new LinearOpacityGradient(90, [new(0, 1), new(1, 0)]),
                new LinearOpacityGradient(135, [new(0, 1), new(1, 0)]),
                new RadialOpacityGradient(new(0.3f, 0.4f), RadialExtent.FarthestCorner, [new(0, 1), new(1, 0.1f)]),
                new RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.ClosestSide, [new(0, 1), new(1, 0)]),
                // The step sits 0.05 dp before a pixel centre: a filtered ramp of stops would soften that column.
                new LinearOpacityGradient(90, [new(0.50625f, 1), new(0.50625f, 0)]),
                new LinearOpacityGradient(90, [new(0.6f, 1), new(0.3f, 0)]),
                new LinearOpacityGradient(90, [new(-0.5f, 1), new(1.5f, 0)]),
                new LinearOpacityGradient(90, [new(0, 1), new(0.15f, 0), new(0.3f, 0.9f), new(0.45f, 0.1f),
                    new(0.6f, 0.8f), new(0.75f, 0.2f), new(0.9f, 0.7f), new(1, 0.3f)]),
            ];
            for (var i = 0; i < masks.Length; i++)
            {
                var cell = new Rect(6 + (i % 2) * 76, 6 + (i / 2) * 28, 72, 24);
                OpacityMaskLayerTests.PushMask(b, masks[i], cell);
                b.FillRect(cell, Paint.Solid(Accent));
                b.FillRRect(new RRect(new Rect(cell.X + 14, cell.Y + 4, 32, 16), new CornerRadii(8)), Paint.Solid(Warm));
                b.PopLayer();
            }
        },

        // A hundred thousand stops a mask (#1938): the stop texture is 2D, 25 rows of 4096 offsets and as many of
        // opacities, and the stop at a pixel is found by a binary search, on every backend. Ten teeth along a linear
        // mask and a radial one, so every pixel sits between two of the hundred thousand and a wrong row, a wrong
        // column or a wrong pair of stops shows.
        ["opacity-mask-many-stops"] = b =>
        {
            const int count = 100_000;
            var teeth = Enumerable.Range(0, count)
                .Select(i => new OpacityStop(i / (float)(count - 1), (i * 10L % count) / (float)count))
                .ToArray();
            OpacityGradient[] masks =
            [
                new LinearOpacityGradient(90, teeth),
                new RadialOpacityGradient(new(0.4f, 0.5f), RadialExtent.FarthestCorner, teeth),
            ];
            for (var i = 0; i < masks.Length; i++)
            {
                var cell = new Rect(6, 6 + i * 56, 148, 52);
                OpacityMaskLayerTests.PushMask(b, masks[i], cell);
                b.FillRect(cell, Paint.Solid(Accent));
                b.FillRRect(new RRect(new Rect(cell.X + 30, cell.Y + 10, 60, 32), new CornerRadii(12)), Paint.Solid(Warm));
                b.PopLayer();
            }
        },

        // The hero's ellipse under a turn and a scale: the mask is the node's local space, so it turns with the node,
        // and the node's turned edge is cut antialiased, as a fill's edge is, never as a staircase. The rounded clip
        // around it bakes to its bounding box under a turn (PushClip's fence), whose corners the node does not reach.
        ["opacity-mask-layer-rotated"] = b =>
        {
            var box = new Rect(0, 0, 100, 60);
            b.PushTransform(Matrix2D.Translation(40, 6));
            b.PushTransform(Matrix2D.Scale(1.3f, 1.3f));
            b.PushTransform(Matrix2D.Rotation(25 * MathF.PI / 180));
            b.PushClip(new RRect(box, new CornerRadii(14)));
            OpacityMaskLayerTests.PushMask(b,
                new RadialOpacityGradient(new(0.7f, 0.35f), RadialExtent.Fraction(0.7f, 0.7f), [new(0.35f, 1), new(0.76f, 0)]), box);
            b.FillRect(box, Paint.Solid(Mint));
            b.FillRRect(new RRect(new Rect(30, 10, 50, 36), new CornerRadii(18)), Paint.Solid(Accent));
            b.PopLayer();
            b.PopClip();
            b.Pop();
            b.Pop();
            b.Pop();
        },

        // A box and its outer shadow share its rounded edge (#2482): the command carries what the box covers there, and
        // each GPU backend divides the cut by it as the Reference does, or the page shows through along the arc.
        ["shadow-under-its-box"] = b =>
        {
            var black = Color.FromRgb(0, 0, 0);
            b.FillRect(new Rect(0, 0, Width, Height), Paint.Solid(Color.FromRgb(255, 255, 255)));
            var opaque = new RRect(new Rect(12, 24, 60, 56), new CornerRadii(24));
            b.ShadowRRect(opaque, 0, 0, 0, 6, black, covered: 1);
            b.FillRRect(opaque, Paint.Solid(black));
            var half = new RRect(new Rect(88, 24, 60, 56), new CornerRadii(24));
            b.ShadowRRect(half, 0, 0, 0, 6, black, covered: 128 / 255f);
            b.FillRRect(half, Paint.Solid(black.WithOpacity(128 / 255f)));
        },

        ["shadow-rrect"] = b =>
        {
            var card = new RRect(new Rect(30, 20, 100, 70), new CornerRadii(14));
            b.ShadowRRect(card, offsetX: 0, offsetY: 4, blur: 12, spread: 0, Color.FromRgb(0, 0, 0).WithOpacity(0.45f));
            b.FillRRect(card, Paint.Solid(Color.FromRgb(38, 41, 51)));
            var chip = new RRect(new Rect(100, 85, 44, 22), new CornerRadii(11));
            b.ShadowRRect(chip, offsetX: 0, offsetY: 2, blur: 6, spread: 1, Color.FromRgb(0, 0, 0).WithOpacity(0.5f));
            b.FillRRect(chip, Paint.Solid(Mint));
        },

        // A box's shadows as their author states them (#2482): outer and inner, at a square corner and a rounded one, a
        // negative spread and a half pixel, over a light ground so a shadow reads.
        ["box-shadows"] = b =>
        {
            var ink = Color.FromRgb(20, 24, 40);
            b.FillRect(new Rect(0, 0, Width, Height), Paint.Solid(Color.FromRgb(236, 238, 242)));

            // A square card: a drawer's three layers cast sideways, one with a negative spread.
            var square = new RRect(new Rect(14, 14, 56, 36));
            b.ShadowRRect(square, -9, 0, 14, 4, ink.WithOpacity(0.2f));
            b.ShadowRRect(square, -3, 0, 6, -4, ink.WithOpacity(0.5f));
            b.FillRRect(square, Paint.Solid(Color.FromRgb(255, 255, 255)));

            // A rounded one: a ring 1.5 wide, a lift, and a glow offset on both axes.
            var round = new RRect(new Rect(92, 14, 56, 36), new CornerRadii(12));
            b.ShadowRRect(round, 6, 8, 8, -2, Accent.WithOpacity(0.8f));
            b.ShadowRRect(round, 0, 0, 0, 1.5f, ink.WithOpacity(0.6f));
            b.FillRRect(round, Paint.Solid(Color.FromRgb(255, 255, 255)));

            // Inner, square: a rim of half a pixel and a stamp's two rings.
            var stamp = new RRect(new Rect(14, 70, 56, 36));
            b.FillRRect(stamp, Paint.Solid(Mint));
            b.ShadowRRect(stamp, 0, 0, 0, 6.5f, ink.WithOpacity(0.7f), inner: true);
            b.ShadowRRect(stamp, 0, 0, 0, 5, Color.FromRgb(255, 255, 255), inner: true);
            b.ShadowRRect(stamp, 0, -0.5f, 0, 1.5f, Warm, inner: true);

            // Inner, rounded: a soft well, offset down and to the right, and a 1px highlight.
            var well = new RRect(new Rect(92, 70, 56, 36), new CornerRadii(12));
            b.FillRRect(well, Paint.Solid(Accent));
            b.ShadowRRect(well, 4, 5, 10, -1, ink.WithOpacity(0.7f), inner: true);
            b.ShadowRRect(well, 0, 1, 0, 0, Color.FromRgb(255, 255, 255), inner: true);
        },

        // FROSTED GLASS (W3): colorful content, then a pill whose BackdropBlur splits the frame —
        // the accumulated backdrop blurs and composites back inside the rrect, and the pill's own
        // translucent fill + stroke sit on the glass. The second, smaller glass chip exercises a
        // SECOND split against content that now contains blurred pixels.
        ["backdrop-blur"] = b =>
        {
            b.FillRRect(new RRect(new Rect(0, 0, 160, 120)),
                Paint.Linear(new Point(0, 0), new Point(160, 120), Color.FromRgb(30, 26, 60), Color.FromRgb(16, 42, 54), GradientInterpolation.Straight));
            b.FillRRect(new RRect(new Rect(14, 10, 52, 52), new CornerRadii(26)), Paint.Solid(Accent));
            b.FillRRect(new RRect(new Rect(70, 30, 60, 34), new CornerRadii(8)), Paint.Solid(Mint));
            b.FillRRect(new RRect(new Rect(110, 8, 36, 36), new CornerRadii(18)),
                Paint.Solid(Color.FromRgb(0xE8, 0x63, 0x9A)));

            var pill = new RRect(new Rect(24, 38, 104, 30), new CornerRadii(15));
            b.BackdropBlur(pill, radius: 8);
            b.FillRRect(pill, Paint.Solid(new Color(0xFF, 0xFF, 0xFF, 46)));
            b.StrokeRRect(pill, 1.5f, Paint.Solid(new Color(0xFF, 0xFF, 0xFF, 84)));

            var chip = new RRect(new Rect(96, 78, 48, 26), new CornerRadii(13));
            b.BackdropBlur(chip, radius: 4);
            b.FillRRect(chip, Paint.Solid(new Color(0x10, 0x12, 0x1A, 120)));
        },

        // A miniature "UI card": the primitives composing the way the component layer drives them.
        ["card-composition"] = b =>
        {
            var card = new RRect(new Rect(20, 15, 120, 90), new CornerRadii(10));
            b.FillRRect(card, Paint.Solid(Color.FromRgb(38, 41, 51)));
            b.StrokeRRect(card, 2, Paint.Solid(Color.FromRgb(58, 63, 77)));
            // header strip
            b.FillRRect(new RRect(new Rect(30, 25, 70, 10), new CornerRadii(5)), Paint.Solid(Color.FromRgb(90, 96, 115)));
            // avatar circle
            b.FillRRect(new RRect(new Rect(30, 45, 24, 24), new CornerRadii(12)), Paint.Solid(Accent));
            // two content lines
            b.FillRRect(new RRect(new Rect(62, 49, 66, 7), new CornerRadii(3.5f)), Paint.Solid(Color.FromRgb(70, 75, 92)));
            b.FillRRect(new RRect(new Rect(62, 60, 48, 7), new CornerRadii(3.5f)), Paint.Solid(Color.FromRgb(70, 75, 92)));
            // action pill with gradient
            b.FillRRect(new RRect(new Rect(30, 80, 56, 16), new CornerRadii(8)),
                Paint.Linear(new Point(30, 0), new Point(86, 0), Accent, Mint, GradientInterpolation.Straight));
        },

        // #2914: a box's own blur, at a radius of each kind the kernel has (in place, one level and several), one of them
        // cast from past the surface's edge, one faded and cut, and one with a layer inside it.
        ["blurred-boxes"] = b =>
        {
            b.PushLayer(1, 0.8f);
            b.FillRRect(new RRect(new Rect(12, 12, 28, 28), new CornerRadii(6)), Paint.Solid(Warm));
            b.PopLayer();
            b.PushLayer(1, 2);
            b.FillRRect(new RRect(new Rect(56, 12, 28, 28), new CornerRadii(14)), Paint.Solid(Mint));
            b.PopLayer();
            b.PushLayer(1, 14);
            b.FillRect(new Rect(160, 20, 60, 60), Paint.Solid(Accent));
            b.PopLayer();
            b.PushClip(new RRect(new Rect(12, 60, 60, 48), new CornerRadii(10)));
            b.PushLayer(0.7f, 5);
            b.FillRect(new Rect(0, 72, 60, 60), Paint.Solid(Mint));
            b.PopLayer();
            b.PopClip();
            b.PushLayer(1, 3);
            b.PushLayer(0.5f);
            b.FillRect(new Rect(90, 70, 30, 30), Paint.Solid(Warm));
            b.FillRect(new Rect(104, 80, 30, 30), Paint.Solid(Warm));
            b.PopLayer();
            b.PopLayer();
        },
        // #712: the border's own command. Four colours on a square and on a rounded box, where two colours meet on the
        // line from the outer corner to the inner one.
        ["border-four-colours"] = b =>
        {
            foreach (var (x, radius) in new[] { (10f, 0f), (90f, 16f) })
                b.Border(new RRect(new Rect(x, 30, 60, 60), new CornerRadii(radius)),
                    new BorderEdge(8, Accent), new BorderEdge(8, Warm), new BorderEdge(8, Mint), new BorderEdge(8, Color.White));
        },

        // Two widths and two colours meeting on a radius: the inner corner is an ellipse's arc and the join still runs
        // from corner to corner.
        ["border-two-widths"] = b =>
            b.Border(new RRect(new Rect(15, 15, 130, 90), new CornerRadii(30)),
                new BorderEdge(24, Accent), new BorderEdge(4, Warm), new BorderEdge(8, Accent), new BorderEdge(16, Warm)),

        // One side alone on a rounded box tapers around the corners it meets.
        ["border-side-alone"] = b =>
        {
            b.Border(new RRect(new Rect(10, 30, 66, 60), new CornerRadii(20)), default, default, default, new BorderEdge(8, Accent));
            b.Border(new RRect(new Rect(86, 30, 64, 60), new CornerRadii(20)), new BorderEdge(12, Warm), default, default, default);
        },

        // Dashes above and dots below, at widths 1, 2 and 3, around a radius of 12.
        ["border-dashed-dotted"] = b =>
        {
            foreach (var (line, y) in new[] { (BorderLine.Dashed, 10f), (BorderLine.Dotted, 66f) })
                for (var width = 1; width <= 3; width++)
                {
                    var edge = new BorderEdge(width, Color.White, line);
                    b.Border(new RRect(new Rect(6 + (width - 1) * 52, y, 44, 44), new CornerRadii(12)), edge, edge, edge, edge);
                }
        },

        // Dotted sides up to 3 wide on square corners, whose dots stay a width apart and whose ends take what each length
        // leaves: a pixel more at the start, two shared between the ends, both end dots longer, or none.
        ["border-thin-dots"] = b =>
        {
            foreach (var (x, y, width, size) in new[]
                     {
                         (6f, 8f, 1, 44f), (58f, 8f, 2, 44f), (110f, 8f, 3, 42f),
                         (6f, 66f, 1, 41f), (58f, 66f, 2, 43f), (110f, 66f, 3, 43f),
                     })
            {
                var edge = new BorderEdge(width, Color.White, BorderLine.Dotted);
                b.Border(new RRect(new Rect(x, y, size, size)), edge, edge, edge, edge);
            }
        },

        // A dotted line wider than 3 is round dots, and a dashed side that meets a solid one carries its own dashes.
        ["border-round-dots"] = b =>
        {
            var dots = new BorderEdge(6, Accent, BorderLine.Dotted);
            b.Border(new RRect(new Rect(10, 20, 64, 80), new CornerRadii(16)), dots, dots, dots, dots);
            var dashes = new BorderEdge(4, Warm, BorderLine.Dashed);
            b.Border(new RRect(new Rect(86, 20, 64, 80), new CornerRadii(16)), dashes, new BorderEdge(4, Mint), dashes,
                new BorderEdge(4, Mint));
        },

        // #3422 — pictures that fill round boxes, as a page lays them out: they reach the box's corners, so they have
        // them. Inside the border, where the corner is its inner edge's; four in one round box, each round at the one
        // corner it stands in; one with corners of its own in a box of rounder ones; and a list in a round box.
        ["pictures-in-round-boxes"] = RoundPictures.Draw,
    };

    /// <summary>A face of 4 by 4 texels: yellow, with black eyes, a red mouth and translucent corners.</summary>
    private static byte[] Face()
    {
        byte[] skin = [255, 200, 40, 255], corner = [255, 200, 40, 96], eye = [0, 0, 0, 255], mouth = [220, 40, 40, 255];
        return
        [
            .. corner, .. skin, .. skin, .. corner,
            .. eye, .. skin, .. skin, .. eye,
            .. skin, .. mouth, .. mouth, .. skin,
            .. corner, .. skin, .. skin, .. corner,
        ];
    }

    /// <summary>A 4 × 3 tile: four opaque colours, a translucent one, and a transparent texel.</summary>
    private static TextureData TiledTile() => TextureData.Rgba(4, 3,
    [
        232, 99, 154, 255,   99, 102, 241, 255,   255, 255, 255, 255,   16, 185, 129, 255,
        250, 204, 21, 255,   0, 0, 0, 0,          99, 102, 241, 128,    232, 99, 154, 255,
        16, 185, 129, 255,   255, 255, 255, 255,  250, 204, 21, 255,    30, 41, 59, 255,
    ]);

    public static TheoryData<string> Names
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var name in Scenes.Keys) data.Add(name);
            return data;
        }
    }

    public static DisplayList Build(string name)
    {
        if (!Scenes.TryGetValue(name, out var compose))
            throw new ArgumentException($"Unknown golden scene '{name}'.", nameof(name));
        var builder = new DisplayListBuilder();
        builder.Clear(Background);
        compose(builder);
        return builder.Build();
    }
}
