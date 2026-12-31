using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Pixels that come from somewhere else — a decoded bitmap, a camera session, a rasterized
/// glyph or vector — plus the two nodes that draw themselves (a canvas and a spinner).
/// </summary>
internal sealed partial class EmitVisitor
{
    // Spec A11 fence: a SurfaceSubtle box under the radius stands in for the bitmap until the
    // engine gains texture upload (M4) - the documented placeholder pattern.
    private void EmitImageNode(Image image, EmitState s)
    {
        EmitImage(s.Node, image, s.Section, s.Mode, s.Contrast, s.Builder, s.Motion);
        PlaceRing(s, image.CornerRadius);
    }

    private void EmitCamera(CameraPreview camera, EmitState s)
    {
        EmitCameraPreview(s.Node, camera, s.Section, s.Mode, s.Contrast, s.Builder, s.Motion);
    }

    // Spec A10, W4 fence: a tinted disc at 30% alpha stands in for the glyph until the atlas
    // lands — the same documented placeholder pattern as text bars.
    private void EmitIcon(Icon icon, EmitState s)
    {
        // W4: REAL glyph when the platform service is present — one A8 raster per
        // (glyph, pixels), drawn as a tinted Texture command. No service → the
        // documented 30% disc placeholder (tests, headless).
        // In the box layout gave it, which is as wide as the size it was measured at (#1577).
        if (s.Motion.IconRasterizer is { } icons
            && EmitCurve(icons, icon.Glyph, Paint.Solid(s.Ink(icon.Color).Resolve(s.Mode, s.Contrast)), CurveOf(s), s))
            return;
        var placeholder = s.Ink(icon.Color).Resolve(s.Mode, s.Contrast).WithOpacity(0.30f);
        s.Builder.FillRRect(
            new RRect(s.Node.Bounds, new CornerRadii(s.Node.Bounds.Width / 2)),
            Paint.Solid(placeholder));
    }

    private void EmitVector(Vector vector, EmitState s)
    {
        // The vector rides the SAME rasterizer as an icon — one tinted A8 raster per
        // (glyph, pixels), the box being whatever aspect the author asked for. No
        // service → the icon placeholder disc, same contract.
        if (s.Motion.IconRasterizer is { } vectorIcons
            && EmitCurve(vectorIcons, vector.Glyph, Paint.Solid(s.Ink(vector.Color).Resolve(s.Mode, s.Contrast)), CurveOf(s), s))
            return;
        var vectorPlaceholder = s.Ink(vector.Color).Resolve(s.Mode, s.Contrast).WithOpacity(0.30f);
        s.Builder.FillRRect(
            new RRect(s.Node.Bounds, new CornerRadii(s.Node.Bounds.Width / 2)),
            Paint.Solid(vectorPlaceholder));
    }

    /// <summary>The device pixels the node's box covers under the transform around it, where its curves are rasterized.</summary>
    private static CurveRaster CurveOf(EmitState s) =>
        CurveRaster.Of(s.Builder, s.Node.Bounds, s.Motion.RenderScale, DrawnScale(s.Builder, s.Motion));

    /// <summary>Draws <paramref name="glyph"/>'s coverage on the pixels of <paramref name="curve"/>, in
    /// <paramref name="paint"/>; false when the rasterizer made none.</summary>
    private static bool EmitCurve(IIconRasterizer rasterizer, IconGlyph glyph, in Paint paint, in CurveRaster curve, EmitState s)
    {
        if ((s.Motion.IconCache ?? IconRasterCache.Shared).Get(rasterizer, glyph, curve.Pixels) is not { } raster) return false;
        s.Builder.Texture(curve.Quad, paint, raster);
        return true;
    }

    // Artwork: the same rasterizer an icon rides, ONCE PER SHAPE, each drawn in its own
    // colour. The alternative was teaching the engine about colour rasters, and this needs
    // nothing new: a texture command already carries a tint, and a drawing is a handful of
    // shapes, not a scene.
    private void EmitDrawing(Drawing drawing, EmitState s)
    {
        // The input shapes first, whatever draws them: a press, a Tab stop and an activation do not
        // depend on whether this host can rasterize the artwork.
        var inputs = RegisterShapeInputs(drawing, s);

        if (s.Motion.IconRasterizer is not { } drawingIcons)
        {
            // No platform service (tests, headless): the documented placeholder, one box
            // rather than one per shape — it stands for the artwork, not for its parts.
            var box = s.Ink(drawing.Tint).Resolve(s.Mode, s.Contrast).WithOpacity(0.30f);
            s.Builder.FillRRect(new RRect(s.Node.Bounds, new CornerRadii(0)), Paint.Solid(box));
            return;
        }

        var curve = CurveOf(s);
        var inherited = s.Ink(drawing.Tint).Resolve(s.Mode, s.Contrast);
        // The laid-out box, not the node's own numbers: a filling drawing learns its size there.
        var paints = new ArtworkPaint(drawing.Artwork, s.Node.Bounds);
        var shapes = drawing.Artwork.Shapes;
        // Past a frame's budget the shapes are drawn from the rasters they have with no scale around them, magnified.
        if (curve.Scaled && BytesOf(drawing.Artwork, curve, s.Node.Bounds) > PatternTileCache.BudgetBytes)
            curve = CurveRaster.AtScale(s.Node.Bounds, s.Motion.RenderScale, s.Motion.RenderScale);
        for (var i = 0; i < shapes.Count; i++)
        {
            var shape = shapes[i];
            var id = inputs?[i] ?? 0;
            // The pointer over an input shape lays its Hover over its own paint, member by member, as
            // the web's :hover rule does (#674).
            if (id != 0 && s.Press.HoveredPart == id && shape.Hover is { } hover)
                shape = Hovered(shape, hover, s);
            // Fill and stroke are two rasters, because they are two shapes: the same path
            // as an alpha mask, and the same path as an outline of a given width.
            if (shape.Fill.Paints)
                EmitShape(shape, IconGlyphStyle.Fill, shape.Fill);
            if (shape.Stroke.Paints)
                EmitShape(shape, IconGlyphStyle.Stroke, shape.Stroke);
            // The keyboard's ring follows the shape's own outline, 2dp of the theme's focus colour
            // whatever the drawing is scaled to: the web strokes the path the same way, since a ring
            // around a concelho's box would cross its neighbours.
            if (id != 0 && s.Press.FocusedId == id)
                EmitShape(shape with { StrokeWidth = FocusRingOnTheGrid(drawing.Artwork, s.Node.Bounds), Opacity = 1 },
                    IconGlyphStyle.Stroke, VectorPaint.Solid(s.Section.FocusRing.Resolve(s.Mode, s.Contrast)));
        }

        void EmitShape(VectorShape shape, IconGlyphStyle style, VectorPaint paint)
        {
            // The shape's own fill rule travels with its path, as the web's fill-rule does (#1210).
            var glyph = new IconGlyph("", shape.Path, style, drawing.Artwork.ViewBox,
                shape.StrokeWidth, shape.EvenOdd);
            // At another size than its own, a shape's raster is the part of the artwork the shape reaches.
            var part = curve.Scaled ? curve.Cut(ReachOf(drawing.Artwork, shape, style, s.Node.Bounds)) : curve;
            if (part is { } drawn) EmitCurve(drawingIcons, glyph, paints.For(shape, paint, inherited), drawn, s);
        }
    }

    /// <summary>What a shape can paint in <paramref name="box"/>: its path's hull, and half the stroke around it, whose
    /// joins and caps are round.</summary>
    private static Rect ReachOf(VectorDrawing artwork, VectorShape shape, IconGlyphStyle style, Rect box)
    {
        var hull = ShapeHit.BoundsOf(artwork, shape, box);
        if (style != IconGlyphStyle.Stroke) return hull;
        var x = artwork.Width > 0 ? shape.StrokeWidth / 2 * box.Width / artwork.Width : 0;
        var y = artwork.Height > 0 ? shape.StrokeWidth / 2 * box.Height / artwork.Height : 0;
        return Rect.FromLTRB(hull.Left - x, hull.Top - y, hull.Right + x, hull.Bottom + y);
    }

    /// <summary>The bytes of coverage a frame asks for to draw every shape of <paramref name="artwork"/> on
    /// <paramref name="curve"/>.</summary>
    private static long BytesOf(VectorDrawing artwork, in CurveRaster curve, Rect box)
    {
        var bytes = 0L;
        foreach (var shape in artwork.Shapes)
        {
            if (shape.Fill.Paints) bytes += Bytes(curve.Cut(ReachOf(artwork, shape, IconGlyphStyle.Fill, box)));
            if (shape.Stroke.Paints) bytes += Bytes(curve.Cut(ReachOf(artwork, shape, IconGlyphStyle.Stroke, box)));
        }
        return bytes;

        static long Bytes(CurveRaster? part) => part is { } raster ? (long)raster.Pixels.Width * raster.Pixels.Height : 0;
    }

    /// <summary>
    /// Every input shape of <paramref name="drawing"/> (a <see cref="VectorShape"/> with
    /// <see cref="VectorShape.OnPressed"/>) as a control of its own: a hit region tested against the
    /// shape's path, which also makes it a Tab stop and what Enter, Space and an assistive tech's
    /// activation run, under the id the drawing's position keeps for that shape. Answers the ids by
    /// shape index, or null when the drawing has no input.
    /// </summary>
    private static int[]? RegisterShapeInputs(Drawing drawing, EmitState s)
    {
        var shapes = drawing.Artwork.Shapes;
        int[]? ids = null;
        for (var i = 0; i < shapes.Count; i++)
        {
            var shape = shapes[i];
            if (!shape.IsInput) continue;
            if (s.Node.Element is not NodeElement at)
                throw new InvalidOperationException("A drawing with input shapes was drawn with no position to name them by.");
            ids ??= new int[shapes.Count];
            ids[i] = at.PartId(i);
            var bounds = ShapeHit.BoundsOf(drawing.Artwork, shape, s.Node.Bounds);
            // A shape keeps no slop beyond its path: grown to a finger's minimum, a small concelho's
            // target would take its neighbours' presses. Its box is the region, and its path decides.
            var control = new Pressable(drawing, shape.OnPressed, label: shape.Label, selected: shape.Selected);
            s.Input.Add(new HitRegion(bounds, bounds, control, at)
            {
                Id = ids[i],
                Shape = ShapeHit.For(drawing, i, s.Node.Bounds),
            });
        }
        return ids;
    }

    /// <summary>The shape with its hover laid over its paint: the fill from the diff's background, the
    /// stroke from its border, and its opacity, which is all <see cref="VectorShape.Hover"/> takes.</summary>
    private static VectorShape Hovered(VectorShape shape, StyleDiff hover, EmitState s) => shape with
    {
        // A shape's fill is one colour: a hover with another kind of fill is refused where the vector is built.
        Fill = hover.Background is SolidBrush fill ? VectorPaint.Solid(fill.Color.Resolve(s.Mode, s.Contrast)) : shape.Fill,
        // A path has one stroke: its hover's border has four sides alike, refused otherwise where the shape is built.
        Stroke = hover.Border is { } border ? VectorPaint.Solid(border.Start.Color.Resolve(s.Mode, s.Contrast)) : shape.Stroke,
        StrokeWidth = hover.Border?.Start.Width ?? shape.StrokeWidth,
        Opacity = hover.Opacity ?? shape.Opacity,
    };

    /// <summary>The focus ring's 2dp, on the artwork's grid: the rasterizer strokes in the drawing's own
    /// units, and a drawing scaled down would thin the ring with it.</summary>
    private static float FocusRingOnTheGrid(VectorDrawing artwork, Rect box)
    {
        var x = box.Width > 0 ? artwork.Width / box.Width : 1;
        var y = box.Height > 0 ? artwork.Height / box.Height : 1;
        return x + y;
    }

    private void EmitCanvas(Canvas canvas, EmitState s)
    {
        // The app draws its own pixels here, in ITS coordinates, once per frame. The
        // painter is handed out for THIS frame only — it is the frame being built.
        canvas.Draw(new PhotonCanvasPainter(s.Builder, s.Node.Bounds, s.Mode, s.Contrast));
        if (canvas.OnPointerDown is not null || canvas.OnPointerMove is not null
            || canvas.OnPointerUp is not null || canvas.OnPointerLeave is not null || canvas.OnPointerCancel is not null)
        {
            s.Input.Add(new CanvasRegion(s.Node.Bounds, canvas, PositionOf(s.Node)));
        }
    }

    private void EmitSpinnerNode(Spinner spinner, EmitState s)
    {
        EmitSpinner(s.Node, spinner, s.Ink(spinner.Color), s.Mode, s.Contrast, s.Builder, s.Motion);
    }

    /// <summary>
    /// The live camera surface. The session writes its frames into an array it reuses and bumps a
    /// version; this keeps ONE TextureData per ARRAY and mirrors the version, so the renderer's
    /// identity cache re-uploads the same GPU slot instead of minting a texture per frame. Per
    /// array, not per session: a session that alternates between two arrays, so that the frame
    /// being drawn is not the one being written, would otherwise change texture on every frame it
    /// delivers. While a session is on screen the frame clock keeps turning — video IS motion.
    /// </summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<byte[], TextureData>
        LiveFrames = new();

    /// <summary>
    /// W4 images: decode through the platform loader (cached per source), draw as an Rgba8 Texture
    /// command with the FIT math — Stretch fills, Contain letter-boxes centered, Cover fills and
    /// CLIPS to the node's rrect. No loader / failed decode → the SurfaceSubtle placeholder box.
    /// One that no part of the window shows is neither decoded nor drawn (<see cref="MotionScope.Shows"/>).
    /// Nearest sampling v1 (bilinear is the scaling-quality fence).
    /// </summary>
    private static void EmitImage(LayoutNode node, Image image, IAppTheme theme, ThemeMode mode, ContrastLevel contrast, DisplayListBuilder builder, MotionScope motion)
    {
        if (!motion.Shows(builder, node.Bounds)) return;
        // The artwork of the window's mode, as a token's colour resolves (#1945): DarkSource in dark mode, where
        // one image cannot serve both, and Source otherwise, as the web shows one of the pair by the palette's
        // mode and BrushPainter picks an ImagePattern's. Read every frame, so a mode switched with the window
        // open draws the other; the decode cache keys each artwork by its own source.
        var source = mode == ThemeMode.Dark && image.DarkSource?.Location is { Length: > 0 } dark ? dark : image.Source.Location;
        var data = motion.Decoded(source);
        if (data is null)
        {
            builder.FillRRect(new RRect(node.Bounds, image.CornerRadius),
                Paint.Solid(theme.SurfaceSubtle.Resolve(mode, contrast)));
            return;
        }

        var b = node.Bounds;
        Rect dest;
        var clip = !image.CornerRadius.IsZero;
        // The focal point (#1785): the picture's point at that fraction stands at the same fraction of the
        // box, which centres it when it is the centre, as the browser's `object-position` places it.
        var (fx, fy) = (image.FocalPoint.X, image.FocalPoint.Y);
        switch (image.Fit)
        {
            case ImageFit.Stretch:
                dest = b;
                break;
            case ImageFit.Contain:
            {
                var scale = MathF.Min(b.Width / data.Width, b.Height / data.Height);
                var w = data.Width * scale;
                var h = data.Height * scale;
                dest = new Rect(b.X + (b.Width - w) * fx, b.Y + (b.Height - h) * fy, w, h);
                break;
            }
            default: // Cover — fills and overflows; always clipped to the bounds.
            {
                var scale = MathF.Max(b.Width / data.Width, b.Height / data.Height);
                var w = data.Width * scale;
                var h = data.Height * scale;
                dest = new Rect(b.X + (b.Width - w) * fx, b.Y + (b.Height - h) * fy, w, h);
                clip = true;
                break;
            }
        }

        // The zoom, around the focal point's place in the box, as the browser's scale around its
        // `transform-origin`: that point stays where it is, so the picture still covers what it covered.
        if (image.Zoom != 1)
        {
            var (ox, oy) = (b.X + b.Width * fx, b.Y + b.Height * fy);
            dest = new Rect(ox + (dest.X - ox) * image.Zoom, oy + (dest.Y - oy) * image.Zoom,
                dest.Width * image.Zoom, dest.Height * image.Zoom);
            clip = true;
        }

        if (clip) builder.PushClip(new RRect(b, image.CornerRadius));
        builder.Texture(dest, new Color(255, 255, 255, 255), data);
        if (clip) builder.PopClip();
    }

    private static void EmitCameraPreview(LayoutNode node, CameraPreview camera, IAppTheme theme,
        ThemeMode mode, ContrastLevel contrast, DisplayListBuilder builder, MotionScope motion)
    {
        var rrect = new RRect(node.Bounds, camera.CornerRadius);

        // A session is running: frames are arriving or about to, and the host must keep asking for
        // them. From the FIRST render that has a session, not from the first that has pixels: a
        // camera answers its start before its first frame, and a host told nothing would sit on
        // the placeholder until something else redrew the screen.
        if (camera.Session is not null) motion.Active = true;

        if (camera.Session is not { FrameBytes: { } bytes, FrameWidth: > 0 } session)
        {
            // Not started (or no pixels yet): the same SurfaceSubtle placeholder Image degrades to.
            builder.FillRRect(rrect, Paint.Solid(theme.SurfaceSubtle.Resolve(mode, contrast)));
            return;
        }

        if (!LiveFrames.TryGetValue(bytes, out var texture)
            || texture.Width != session.FrameWidth || texture.Height != session.FrameHeight)
        {
            texture = TextureData.Rgba(session.FrameWidth, session.FrameHeight, bytes);
            LiveFrames.AddOrUpdate(bytes, texture);
        }
        texture.Version = session.FrameVersion;

        builder.PushClip(rrect);
        builder.Texture(CoverRect(node.Bounds, session.FrameWidth, session.FrameHeight),
            Color.White, texture);
        builder.PopClip();
    }

    /// <summary>Center-crop: the rect that fills the slot at the source's aspect (ImageFit.Cover).</summary>
    private static Rect CoverRect(in Rect slot, float sourceW, float sourceH)
    {
        var scale = MathF.Max(slot.Width / sourceW, slot.Height / sourceH);
        var w = sourceW * scale;
        var h = sourceH * scale;
        return new Rect(slot.X + (slot.Width - w) / 2, slot.Y + (slot.Height - h) / 2, w, h);
    }

    /// <summary>
    /// Spec B15, drawn INSIDE the fence: 8 rrect bars (2×5 in the 16dp em-box, scaled), rotated
    /// i·45° about the center, opacity phase-staggered on the 800ms/rev linear clock — a pure
    /// function of the frame time (golden-testable at fixed t). Reduce Motion keeps the fade but
    /// drops the rotation phase: every bar pulses IN PLACE with the same alpha (spec B15) — the
    /// spinner therefore always reports active motion (it is a functional indicator, not
    /// decoration).
    /// </summary>
    private static void EmitSpinner(LayoutNode node, Spinner spinner, ColorToken ink, ThemeMode mode, ContrastLevel contrast,
        DisplayListBuilder builder, MotionScope motion)
    {
        motion.Active = true;
        var phase = (float)(motion.TimeMs % Spinner.RevolutionMs) / Spinner.RevolutionMs;
        var tint = ink.Resolve(mode, contrast);

        var scale = node.Bounds.Width / 16f;
        var centerX = node.Bounds.X + node.Bounds.Width / 2;
        var centerY = node.Bounds.Y + node.Bounds.Height / 2;
        var bar = new RRect(
            new Rect(centerX - scale, node.Bounds.Y, 2 * scale, 5 * scale),
            new CornerRadii(scale));

        for (var i = 0; i < 8; i++)
        {
            // Web parity: bar i runs the same 1→0.3 sawtooth with a -i·(rev/8) delay; Reduce
            // Motion zeroes the stagger (all bars share the pulse).
            var k = motion.Reduced ? phase : (((i - phase * 8) % 8) + 8) % 8 / 8;
            var alpha = 1f - 0.7f * k;

            builder.PushTransform(
                Matrix2D.Translation(-centerX, -centerY)
                * Matrix2D.Rotation(i * 45 * MathF.PI / 180)
                * Matrix2D.Translation(centerX, centerY));
            builder.FillRRect(bar, Paint.Solid(tint.WithOpacity(alpha)));
            builder.Pop();
        }
    }
}
