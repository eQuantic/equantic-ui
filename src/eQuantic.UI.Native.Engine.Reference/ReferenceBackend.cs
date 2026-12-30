using eQuantic.UI.Primitives;
namespace eQuantic.UI.Native.Engine.Reference;

/// <summary>
/// The CPU reference backend (plan D7): a deliberately simple, scalar, per-pixel rasterizer that
/// evaluates the engine's normative <see cref="Sdf"/> math directly. It exists so golden-image tests
/// have a ground truth and GPU results can be bisected into "engine bug vs driver bug". It is test
/// infrastructure — clarity beats speed everywhere in this project.
/// </summary>
public sealed class ReferenceBackend : IRenderBackend
{
    public RenderBackendKind Kind => RenderBackendKind.Reference;

    /// <summary>
    /// How many rows of one shape are rasterized side by side. ONE by default, so the golden
    /// harness stays the plain sequential rasterizer it was written as. A shell that PRESENTS
    /// through this backend — the Windows fallback where no Vulkan driver exists — sets the
    /// machine's core count instead, because a frame is not a golden and a second per frame on one
    /// core is an eighth of that on eight. The pixels are identical either way: every pixel is a
    /// function of the command and its own coordinates, rows never share a pixel, and the commands
    /// still run strictly in order.
    /// </summary>
    public int MaxDegreeOfParallelism { get; init; } = 1;

    /// <summary>Runs <paramref name="row"/> for every scanline in [<paramref name="y0"/>,
    /// <paramref name="y1"/>) — sequentially, or across cores for a band tall enough to be worth
    /// the scheduling.</summary>
    private void Rows(int y0, int y1, Action<int> row)
    {
        if (MaxDegreeOfParallelism <= 1 || y1 - y0 < 16)
        {
            for (var py = y0; py < y1; py++) row(py);
            return;
        }
        Parallel.For(y0, y1, new ParallelOptions { MaxDegreeOfParallelism = MaxDegreeOfParallelism }, row);
    }

    public IRenderSurface CreateSurface(int width, int height) => new ReferenceSurface(width, height);

    public void Dispose()
    {
        // No device resources on the CPU; GPU backends release their device/queues here.
    }

    public void Render(DisplayList displayList, IRenderSurface surface)
    {
        var target = (ReferenceSurface)surface;
        // GROUP-opacity layers (spec S1): BeginLayer redirects drawing into a fresh transparent
        // surface; EndLayer composites it over the one below at the layer's alpha — one blend for
        // the whole group, so overlapping children never double-blend.
        Stack<(ReferenceSurface Below, DrawCommand Begin)>? layers = null;
        var commands = displayList.Commands;
        for (var i = 0; i < commands.Length; i++)
        {
            ref readonly var command = ref commands[i];
            switch (command.Kind)
            {
                case DrawCommandKind.Clear:
                    target.Fill(ColorSpace.ToPremultiplied(command.Paint.Color));
                    break;
                case DrawCommandKind.FillRRect:
                case DrawCommandKind.StrokeRRect:
                case DrawCommandKind.ShadowRRect:
                case DrawCommandKind.FillAnnularSector:
                case DrawCommandKind.Border:
                    RasterizeRRect(target, command);
                    break;
                case DrawCommandKind.Texture:
                    RasterizeTexture(target, command, displayList.Textures);
                    break;
                case DrawCommandKind.TiledTexture:
                    RasterizeTiled(target, command, displayList.Textures);
                    break;
                case DrawCommandKind.BeginLayer when command.LayerBlur > 0:
                    if (displayList.BlurredLayerAt(i, target.Width, target.Height) is { } blurred)
                        CompositeBlurred(target, blurred, in command);
                    i = EndOf(commands, i);
                    break;
                case DrawCommandKind.BeginLayer:
                    // A scope nothing of which reaches the surface takes no surface of its own and composites nothing
                    // (#2038), as the GPU's phase one skips it: every pixel stays as it was.
                    if (!displayList.LayerMeetsSurface(i, target.Width, target.Height))
                    {
                        i = EndOf(commands, i);
                        break;
                    }
                    (layers ??= new()).Push((target, command));
                    target = new ReferenceSurface(target.Width, target.Height);
                    break;
                case DrawCommandKind.EndLayer:
                    var (below, begin) = layers!.Pop();
                    if (begin.OpacityMask is { } mask)
                    {
                        // A masked layer has no unmasked composite to fall back to, as the GPU's has none: with no
                        // stops to read, nothing of it is drawn.
                        if (StopsOf(begin, displayList.Textures) is { } stops)
                            CompositeMasked(below, target, begin, mask, stops);
                    }
                    else
                    {
                        below.CompositeOver(target, begin.StrokeWidth);
                    }
                    target.Dispose();
                    target = below;
                    break;
                case DrawCommandKind.BackdropBlur:
                    // FENCE (mirrors the GPU): inside a group-opacity layer the backdrop is
                    // isolated — the command is skipped, the glass stays merely translucent.
                    if (layers is { Count: > 0 } || command.Clip is not { } region) break;
                    // Snapshot in the GPU storage format (premultiplied sRGB8): quantizing HERE is
                    // what keeps this pyramid and the GPU pyramid within the parity gate.
                    var snapshot = new BlurImage(target.Width, target.Height);
                    target.ReadPixelsPremultipliedSrgb(snapshot.PremultipliedSrgb);
                    target.CompositeBlurred(Blur.Apply(snapshot, BlurKernel.Backdrop(command.StrokeWidth)), 0, 0, 1, region);
                    break;
            }
        }
    }

    /// <summary>A blurred layer (#2914), as the GPU's phase one draws it: its content on a surface of its own size, that
    /// surface through the pyramid in the GPU's storage format, and one composite where it stands.</summary>
    private void CompositeBlurred(ReferenceSurface below, BlurredLayer blurred, in DrawCommand begin)
    {
        using var layer = new ReferenceSurface(blurred.Width, blurred.Height);
        Render(blurred.Content, layer);
        var drawn = new BlurImage(blurred.Width, blurred.Height);
        layer.ReadPixelsPremultipliedSrgb(drawn.PremultipliedSrgb);
        below.CompositeBlurred(Blur.Apply(drawn, blurred.Kernel), blurred.X, blurred.Y, begin.StrokeWidth, begin.Clip);
    }

    /// <summary>The index of the EndLayer that closes the scope beginning at <paramref name="begin"/>, or the last
    /// command's for a scope that never closes, which then ends the loop as an unclosed one always did.</summary>
    private static int EndOf(ReadOnlySpan<DrawCommand> commands, int begin)
    {
        var depth = 0;
        for (var j = begin; j < commands.Length; j++)
        {
            if (commands[j].Kind == DrawCommandKind.BeginLayer) depth++;
            else if (commands[j].Kind == DrawCommandKind.EndLayer && --depth == 0) return j;
        }
        return commands.Length - 1;
    }

    /// <summary>The stop texture a masked layer's begin names, or null where the list has none to give: no texture,
    /// or one that holds no stops, which the GPU's <see cref="DrawUniforms.TryBuildOpacityMask"/> refuses alike.</summary>
    private static TextureData? StopsOf(in DrawCommand begin, IReadOnlyList<TextureData> textures) =>
        begin.TextureId >= 0 && begin.TextureId < textures.Count
        && textures[begin.TextureId] is { Format: TextureFormat.R32Float, Height: >= 2 } stops
            ? stops
            : null;

    /// <summary>
    /// A masked layer's composite (NORMATIVE, #1938): every pixel the node's rect and the clip reach takes the
    /// layer's premultiplied texel, scaled by the layer's alpha, the mask's opacity at the pixel centre's LOCAL
    /// point (<see cref="LayerOpacityMask.OpacityAt(TextureData, Point, float)"/>, nothing outside the rect) and the
    /// clip's coverage, and one source-over: the group is composited once, so overlapping children never blend
    /// twice, and the mask follows the node's transform at any scale.
    /// </summary>
    private void CompositeMasked(ReferenceSurface below, ReferenceSurface layer, in DrawCommand begin,
        LayerOpacityMask mask, TextureData stops)
    {
        var transform = begin.Transform;
        // What the GPU's TryBuildOpacityMask refuses composites nothing here either: no area, or a number that is not one.
        if (!mask.Draws(transform) || transform.Invert() is not { } inverse) return;

        var bounds = transform.TransformBounds(mask.Local);
        var clipShape = begin.Clip;
        if (clipShape is { } clipBounds) bounds = bounds.Intersect(clipBounds.Rect.Inflate(1));
        if (bounds.IsEmpty) return;
        var x0 = Math.Max(0, (int)MathF.Floor(bounds.Left));
        var y0 = Math.Max(0, (int)MathF.Floor(bounds.Top));
        var x1 = Math.Min(below.Width, (int)MathF.Ceiling(bounds.Right));
        var y1 = Math.Min(below.Height, (int)MathF.Ceiling(bounds.Bottom));
        if (x1 <= x0 || y1 <= y0) return;

        var inv = inverse;
        var scale = transform.AverageScale();
        Rows(y0, y1, py =>
        {
            for (var px = x0; px < x1; px++)
            {
                var texel = layer.PixelAt(px, py);
                if (texel.A <= 0) continue;
                var device = new Point(px + 0.5f, py + 0.5f);
                var factor = mask.Alpha * mask.OpacityAt(stops, inv.Transform(device), scale);
                if (clipShape is { } clip)
                {
                    var clipDistance = Sdf.RoundedRect(
                        device - clip.Rect.Center,
                        new Size(clip.Rect.Width / 2, clip.Rect.Height / 2),
                        clip.Radii);
                    factor *= Sdf.Coverage(clipDistance);
                }
                // Not a number is nothing, and no factor is more than the texel: the GPU discards the same.
                if (!(factor > 0)) continue;
                factor = MathF.Min(factor, 1f);
                below.BlendOver(px, py, new PremultipliedColor(texel.R * factor, texel.G * factor, texel.B * factor, texel.A * factor));
            }
        });
    }

    /// <summary>
    /// W4 texture fill (NORMATIVE): the A8 raster samples as COVERAGE with nearest filtering —
    /// rasters are generated at device scale, so texels map 1:1 and stay crisp; the paint color is
    /// the tint. Clip multiplies exactly like the rrect path.
    /// </summary>
    private void RasterizeTexture(ReferenceSurface target, DrawCommand command, IReadOnlyList<TextureData> textures)
    {
        if (command.TextureId < 0 || command.TextureId >= textures.Count) return;
        var texture = textures[command.TextureId];
        var rect = command.Shape.Rect;
        var transform = command.Transform;
        var inverse = transform.Invert();
        if (inverse is null || rect.Width <= 0 || rect.Height <= 0) return;

        var bounds = transform.TransformBounds(rect);
        if (command.Clip is { } clipBounds) bounds = bounds.Intersect(clipBounds.Rect.Inflate(1));
        if (bounds.IsEmpty) return;
        var x0 = Math.Max(0, (int)MathF.Floor(bounds.Left));
        var y0 = Math.Max(0, (int)MathF.Floor(bounds.Top));
        var x1 = Math.Min(target.Width, (int)MathF.Ceiling(bounds.Right));
        var y1 = Math.Min(target.Height, (int)MathF.Ceiling(bounds.Bottom));
        if (x1 <= x0 || y1 <= y0) return;

        var inv = inverse.Value;
        // A GRADIENT tint (spec: gradient text) evaluates per pixel through the normative
        // Paint.ColorAt — the same function the SDF path uses, so a gradient over glyph coverage
        // and a gradient over a rrect fill can never disagree. A solid tint hoists out of the loop.
        // ANY run, not just the linear one: artwork brought the radial through the same door
        // gradient text came through, and asking only about linear left a radial-filled shape
        // painted flat in its first stop — a fill that looks deliberate and is not.
        var gradientTint = command.Paint.Kind != PaintKind.Solid;
        var tint = command.Paint.Color;

        Rows(y0, y1, py =>
        {
            for (var px = x0; px < x1; px++)
            {
                var device = new Point(px + 0.5f, py + 0.5f);
                var local = inv.Transform(device);

                var u = (local.X - rect.X) / rect.Width;
                var v = (local.Y - rect.Y) / rect.Height;
                if (u < 0 || u >= 1 || v < 0 || v >= 1) continue;

                var tx = Math.Min(texture.Width - 1, (int)(u * texture.Width));
                var ty = Math.Min(texture.Height - 1, (int)(v * texture.Height));

                float coverage;
                var texel = gradientTint ? command.Paint.ColorAt(local) : tint;
                if (texture.Format == TextureFormat.Rgba8)
                {
                    // W4 images: the texel IS the color (straight sRGB); coverage rides its alpha. A flat tint
                    // gives it its opacity alone, as a half-transparent ink gives a color emoji (#1073).
                    var i4 = (ty * texture.Width + tx) * 4;
                    texel = new Color(texture.Alpha[i4], texture.Alpha[i4 + 1], texture.Alpha[i4 + 2], texture.Alpha[i4 + 3]);
                    coverage = gradientTint ? 1f : tint.A / 255f;
                    if (texel.A == 0 || coverage <= 0) continue;
                }
                else
                {
                    coverage = texture.Alpha[ty * texture.Width + tx] / 255f;
                    if (coverage <= 0) continue;
                    // Text keeps its weight: its glyph's edge takes the correction, before the clip (#1953).
                    if (command.Glyphs) coverage = GlyphCoverage.Correct(coverage, texel);
                }

                if (command.Clip is { } clip)
                {
                    var clipDistance = Sdf.RoundedRect(
                        device - clip.Rect.Center,
                        new Size(clip.Rect.Width / 2, clip.Rect.Height / 2),
                        clip.Radii);
                    coverage *= Sdf.Coverage(clipDistance);
                    if (coverage <= 0) continue;
                }

                // Same unquantized-alpha rule as the fill path when the tint is a gradient; an RGBA
                // texel carries its own alpha and is untouched.
                if (gradientTint && texture.Format != TextureFormat.Rgba8)
                {
                    target.BlendOver(px, py, ColorSpace.ToPremultiplied(
                        texel with { A = 255 }, coverage * command.Paint.AlphaFactorAt(local)));
                    continue;
                }
                target.BlendOver(px, py, ColorSpace.ToPremultiplied(texel, coverage));
            }
        });
    }

    /// <summary>
    /// A tile layer (NORMATIVE, #1937): every pixel inside the area asks <see cref="Tiling.TryTexel"/>
    /// where it falls in the one tile the texture holds, and takes <see cref="Tiling.Sample"/> there,
    /// premultiplied and linear, at the command's opacity times the clip's coverage. The period and the
    /// phase are the exact ones, so no pixel is between two tiles and none is in both.
    /// </summary>
    private void RasterizeTiled(ReferenceSurface target, DrawCommand command, IReadOnlyList<TextureData> textures)
    {
        if (command.TextureId < 0 || command.TextureId >= textures.Count) return;
        var texture = textures[command.TextureId];
        if (texture.Format != TextureFormat.Rgba8 || texture.Width <= 0 || texture.Height <= 0) return;
        var rect = command.Shape.Rect;
        var transform = command.Transform;
        var inverse = transform.Invert();
        if (inverse is null || rect.Width <= 0 || rect.Height <= 0) return;

        var bounds = transform.TransformBounds(rect);
        if (command.Clip is { } clipBounds) bounds = bounds.Intersect(clipBounds.Rect.Inflate(1));
        if (bounds.IsEmpty) return;
        var x0 = Math.Max(0, (int)MathF.Floor(bounds.Left));
        var y0 = Math.Max(0, (int)MathF.Floor(bounds.Top));
        var x1 = Math.Min(target.Width, (int)MathF.Ceiling(bounds.Right));
        var y1 = Math.Min(target.Height, (int)MathF.Ceiling(bounds.Bottom));
        if (x1 <= x0 || y1 <= y0) return;

        var inv = inverse.Value;
        var tiling = command.Tiling;
        var opacity = command.StrokeWidth;
        if (opacity <= 0) return;

        Rows(y0, y1, py =>
        {
            for (var px = x0; px < x1; px++)
            {
                var device = new Point(px + 0.5f, py + 0.5f);
                var local = inv.Transform(device);
                var u = (local.X - rect.X) / rect.Width;
                var v = (local.Y - rect.Y) / rect.Height;
                if (u < 0 || u >= 1 || v < 0 || v >= 1) continue;
                if (!tiling.TryTexel(local, texture.Width, texture.Height, out var tx, out var ty)) continue;

                var coverage = opacity;
                if (command.Clip is { } clip)
                {
                    var clipDistance = Sdf.RoundedRect(
                        device - clip.Rect.Center,
                        new Size(clip.Rect.Width / 2, clip.Rect.Height / 2),
                        clip.Radii);
                    coverage *= Sdf.Coverage(clipDistance);
                    if (coverage <= 0) continue;
                }

                var sample = tiling.Sample(texture, tx, ty);
                if (sample.A <= 0) continue;
                target.BlendOver(px, py, new PremultipliedColor(
                    sample.R * coverage, sample.G * coverage, sample.B * coverage, sample.A * coverage));
            }
        });
    }

    /// <summary>A shadow at a pixel (#2482): the blurred shape outside its box for an outer one, the rest of the box for an
    /// inner one. <paramref name="boxDistance"/> is the pixel's device distance to the box.</summary>
    private static float ShadowedCoverage(Point local, float boxDistance, in ShadowCast cast, float scale)
    {
        var inside = Sdf.Coverage(boxDistance);
        var cut = cast.Inner ? inside : Sdf.OuterCut(inside, cast.Covered);
        if (cut <= 0) return 0; // most of a card's area: nothing left to blur
        var rect = cast.Shape.Rect;
        var shadow = Sdf.ShadowCoverage(local - rect.Center, new Size(rect.Width / 2, rect.Height / 2), cast.Shape.Radii,
            cast.Blur, scale);
        return (cast.Inner ? 1 - shadow : shadow) * cut;
    }

    private void RasterizeRRect(ReferenceSurface target, DrawCommand command)
    {
        var shape = command.Shape;
        var transform = command.Transform;
        var inverse = transform.Invert();
        if (inverse is null) return; // degenerate transform: zero-area shape, nothing to draw

        // Device-space AABB of the (transformed) shape, padded for the AA ramp and stroke band; an outer shadow's is its
        // blurred shape out to three standard deviations (#2482), and an inner one's its box.
        var cast = command.Shadow;
        var painted = shape.Rect;
        var pad = 1f + (command.Kind == DrawCommandKind.StrokeRRect ? command.StrokeWidth / 2 : 0f);
        if (cast is { Inner: false } outer)
        {
            painted = outer.Shape.Rect;
            pad = 1f + outer.Blur * 1.5f;
        }
        var bounds = transform.TransformBounds(painted.Inflate(pad));
        if (command.Clip is { } clipBounds) bounds = bounds.Intersect(clipBounds.Rect.Inflate(1));
        if (bounds.IsEmpty) return;
        var x0 = Math.Max(0, (int)MathF.Floor(bounds.Left));
        var y0 = Math.Max(0, (int)MathF.Floor(bounds.Top));
        var x1 = Math.Min(target.Width, (int)MathF.Ceiling(bounds.Right));
        var y1 = Math.Min(target.Height, (int)MathF.Ceiling(bounds.Bottom));
        if (x1 <= x0 || y1 <= y0) return;

        var center = shape.Rect.Center;
        var halfSize = new Size(shape.Rect.Width / 2, shape.Rect.Height / 2);
        // Local SDF distances scale to device pixels by the transform's average scale (see
        // Matrix2D.AverageScale for the non-uniform-scale caveat vs the shader's fwidth).
        var scale = transform.AverageScale();
        if (scale <= 0) return;
        var inv = inverse.Value;
        var border = command.Border;

        Rows(y0, y1, py =>
        {
            for (var px = x0; px < x1; px++)
            {
                var device = new Point(px + 0.5f, py + 0.5f);
                var local = inv.Transform(device);

                // FillAnnularSector reuses the Radii slots: [inner, startAngle, endAngle, rounding]
                // (see the kind's doc) — the rect stays the bounding square, so the AABB above holds.
                var d = command.Kind == DrawCommandKind.FillAnnularSector
                    ? Sdf.AnnularSector(local - center, shape.Radii.TopLeft, halfSize.Width,
                        shape.Radii.TopRight, shape.Radii.BottomRight, shape.Radii.BottomLeft)
                    : Sdf.RoundedRect(local - center, halfSize, shape.Radii);
                if (command.Kind == DrawCommandKind.StrokeRRect)
                    d = Sdf.Stroke(d, command.StrokeWidth);

                var coverage = cast is { } shadow
                    ? ShadowedCoverage(local, d * scale, shadow, scale)
                    : border is { } stroke
                        ? Sdf.Border(local - center, halfSize, shape.Radii, in stroke, scale)
                        : Sdf.Coverage(d * scale);
                if (coverage <= 0) continue;

                // Clip: multiply by the clip rrect's own coverage (device space, scale 1) — the clip
                // edge anti-aliases exactly like a shape edge.
                if (command.Clip is { } clip)
                {
                    var clipDistance = Sdf.RoundedRect(
                        device - clip.Rect.Center,
                        new Size(clip.Rect.Width / 2, clip.Rect.Height / 2),
                        clip.Radii);
                    coverage *= Sdf.Coverage(clipDistance);
                    if (coverage <= 0) continue;
                }

                // The COLOR comes from the byte ramp (the paint answers a byte color), but the
                // ALPHA rides the coverage scale UNQUANTIZED — at a ramp tail the byte rounding is
                // the entire signal, and dropping it is what made this rasterizer disagree with the
                // shader (which works in float) by 5/255 over high contrast.
                var srgb = command.Paint.ColorAt(local);
                var alpha = command.Paint.AlphaFactorAt(local);
                target.BlendOver(px, py,
                    ColorSpace.ToPremultiplied(srgb with { A = 255 }, coverage * alpha));
            }
        });
    }
}
