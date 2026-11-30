using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A masked <see cref="DrawCommandKind.BeginLayer"/> carries its mask in slots a plain layer leaves free (#1938):
/// the gradient's kind and geometry in the paint, the node's rect in the shape, the layer's alpha in the stroke
/// width's slot, and the stop texture's index in <see cref="DrawCommand.TextureId"/>. What the builder writes is
/// what <see cref="DrawCommand.OpacityMask"/> reads back and <see cref="DrawUniforms.TryBuildOpacityMask"/> packs
/// for the shader, so a change to one side that the other does not follow fails here, not as a mask in the wrong
/// place.
/// </summary>
public class OpacityMaskSlotsTests
{
    private static readonly TextureData Stops = TextureData.Floats(2, 2, [0f, 1f, 1f, 0f]);

    private static DrawCommand Recorded(Paint geometry, Rect local, Matrix2D? under = null, RRect? clip = null)
    {
        var builder = new DisplayListBuilder();
        if (clip is { } rounded) builder.PushClip(rounded);
        if (under is { } transform) builder.PushTransform(transform);
        builder.PushOpacityMaskLayer(local, geometry, Stops);
        builder.PopLayer();
        if (under is not null) builder.Pop();
        if (clip is not null) builder.PopClip();
        return builder.Build().Commands[0];
    }

    private static readonly Paint Linear = Paint.Linear(new Point(-5.5f, 3), new Point(120.25f, 40.5f), Color.Black, Color.Black, GradientInterpolation.Straight);
    private static readonly Paint Radial = Paint.Radial(new Point(84, 24.5f), 70.5f, 31.25f, Color.Black, Color.Black, GradientInterpolation.Straight);

    [Fact]
    public void TheLinearMask_TheBuilderWrites_IsTheMaskTheCommandReadsBack()
    {
        var command = Recorded(Linear, new Rect(10, 20, 300, 200));

        command.Kind.Should().Be(DrawCommandKind.BeginLayer);
        var mask = command.OpacityMask!.Value;
        mask.Kind.Should().Be(PaintKind.LinearGradient);
        mask.Start.Should().Be(new Point(-5.5f, 3));
        mask.End.Should().Be(new Point(120.25f, 40.5f));
        mask.Alpha.Should().Be(1, "a mask alone is the layer at full alpha");
        mask.Local.Should().Be(new Rect(10, 20, 300, 200));
    }

    [Fact]
    public void TheRadialMask_CarriesItsCentreAndItsTwoRadii_InTheSameFourFloats()
    {
        var mask = Recorded(Radial, new Rect(0, 0, 200, 100)).OpacityMask!.Value;

        mask.Kind.Should().Be(PaintKind.RadialGradient);
        mask.Start.Should().Be(new Point(84, 24.5f), "the centre");
        mask.End.Should().Be(new Point(70.5f, 31.25f), "the radii");
    }

    [Fact]
    public void TheStopTexture_IsInTheFramesTable_AtTheIndexTheCommandNames()
    {
        var builder = new DisplayListBuilder();
        builder.PushOpacityMaskLayer(new Rect(0, 0, 10, 10), Linear, Stops);
        builder.PopLayer();
        var list = builder.Build();

        list.Textures[list.Commands[0].TextureId].Should().BeSameAs(Stops);
    }

    [Fact]
    public void TheTransformAndTheClip_AreBakedLikeAnyCommands()
    {
        var turn = Matrix2D.Rotation(0.5f) * Matrix2D.Scale(2, 2);
        var clip = new RRect(new Rect(5, 6, 70, 80), new CornerRadii(9));
        var command = Recorded(Linear, new Rect(0, 0, 40, 40), turn, clip);

        command.Transform.Should().Be(turn);
        command.Clip.Should().NotBeNull("the enclosing clip, baked in device space, clips the composite");
    }

    [Fact]
    public void ThePlainLayer_ReadsNoMask_AndASolidPaintIsRefused()
    {
        var builder = new DisplayListBuilder();
        builder.PushLayer(0.4f);
        builder.PopLayer();
        builder.Build().Commands[0].OpacityMask.Should().BeNull();

        var act = () => new DisplayListBuilder().PushOpacityMaskLayer(new Rect(0, 0, 1, 1), Paint.Solid(Color.Black), Stops);
        act.Should().Throw<ArgumentException>().WithMessage("*gradient*");
    }

    [Fact]
    public void AStopTextureMaskStopsDoesNotLayOut_IsRefused_WhateverTheCountOfStops()
    {
        var rgba = TextureData.Rgba(2, 2, new byte[16]);
        var oneRow = TextureData.Floats(2, 1, [0f, 1f]);
        var oddRows = TextureData.Floats(2, 3, new float[6]);
        var tooWide = TextureData.Floats(MaskStops.TextureWidth + 1, 2, new float[(MaskStops.TextureWidth + 1) * 2]);

        foreach (var wrong in new[] { rgba, oneRow, oddRows, tooWide })
        {
            var act = () => new DisplayListBuilder().PushOpacityMaskLayer(new Rect(0, 0, 1, 1), Linear, wrong);
            act.Should().Throw<ArgumentException>().WithMessage("*stops*");
        }
    }

    [Fact]
    public void TheShaderBlock_PacksTheGeometry_TheKind_TheStopCount_AndTheLayersAlpha()
    {
        var command = Recorded(Radial, new Rect(10, 20, 300, 200), Matrix2D.Scale(2, 2));

        DrawUniforms.TryBuildOpacityMask(command, Stops, out var uniforms).Should().BeTrue();

        uniforms.Gradient.Should().Be(new Float4(84, 24.5f, 70.5f, 31.25f), "the centre, then the radii");
        uniforms.Flags.Y.Should().Be(2, "radial");
        uniforms.Flags.W.Should().Be(2, "the stop count: the texture's width times its rows of offsets");
        uniforms.ColorB.Should().Be(new Float4(2, 1, 0, 0), "the stops a row, and the rows of offsets");
        uniforms.Flags.Z.Should().Be(0, "nothing clips");
        uniforms.ColorA.W.Should().Be(1, "the layer's alpha");
        uniforms.Rect.Should().Be(new Float4(160, 120, 150, 100), "the node's local rect: centre, then half the size");
        uniforms.Inv0.X.Should().BeApproximately(0.5f, 1e-6f, "the inverse transform: device back to local");
    }

    [Fact]
    public void TheLinearBlock_SaysLinear_AndAClipSaysClipped()
    {
        var clip = new RRect(new Rect(5, 6, 70, 80), new CornerRadii(9));
        var command = Recorded(Linear, new Rect(0, 0, 40, 40), null, clip);

        DrawUniforms.TryBuildOpacityMask(command, Stops, out var uniforms).Should().BeTrue();

        uniforms.Flags.Y.Should().Be(1);
        uniforms.Flags.Z.Should().Be(1);
        uniforms.ClipRect.Should().Be(new Float4(40, 46, 35, 40));
    }

    [Fact]
    public void EveryOtherKind_ReadsNoMask()
    {
        var builder = new DisplayListBuilder();
        builder.FillRect(new Rect(0, 0, 10, 10), Linear);
        builder.Build().Commands[0].OpacityMask.Should().BeNull("a gradient fill is a gradient fill, not a mask");
    }

    [Fact]
    public void TheShaderBlock_OfAStopTextureOfManyRows_CarriesItsLayout_AndItsCount()
    {
        var stops = new MaskStops(Enumerable.Range(0, 10_000).Select(i => new OpacityStop(i, 1)).ToArray()).Texture();
        var command = Recorded(Linear, new Rect(0, 0, 40, 40));

        DrawUniforms.TryBuildOpacityMask(command, stops, out var uniforms).Should().BeTrue();

        uniforms.ColorB.Should().Be(new Float4(4096, 3, 0, 0), "4096 stops a row, three rows of offsets");
        uniforms.Flags.W.Should().Be(4096 * 3, "every cell of the rows, the last stop repeated past the ten thousandth");
    }
}
