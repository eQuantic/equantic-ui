using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A transform of the paint moves what already landed on whole device pixels (#713), as a browser applies a CSS
/// transform to a box it has snapped. Chrome 159 paints a 20 px circle at 50.5 px with its centre at 61.00 and its width
/// whole, and the same circle under <c>scale(1.125)</c> 22.5 px wide about that same centre.
/// </summary>
public class APaintTransformMovesWhatLandedOnItsPixelsTests
{
    private static readonly Paint Ink = Paint.Solid(Color.Black);

    private static readonly CornerRadii Round = new(10);

    /// <summary>A scale about <paramref name="x"/> on both axes.</summary>
    private static Matrix2D ScaleAbout(float x, float scale) =>
        Matrix2D.Translation(-x, -x) * Matrix2D.Scale(scale, scale) * Matrix2D.Translation(x, x);

    private static Rect Drawn(DrawCommand command) => command.Transform.TransformBounds(command.Shape.Rect);

    private static void ShouldBe(Rect actual, float left, float right, string because)
    {
        actual.Left.Should().BeApproximately(left, 1e-3f, because);
        actual.Right.Should().BeApproximately(right, 1e-3f, because);
        actual.Top.Should().BeApproximately(left, 1e-3f, because);
        actual.Bottom.Should().BeApproximately(right, 1e-3f, because);
    }

    [Fact]
    public void AStillCircle_LandsOnWholePixels_AsABrowsersDoes()
    {
        var builder = new DisplayListBuilder();
        builder.FillRRect(new RRect(new Rect(50.5f, 50.5f, 20, 20), Round), Ink);

        ShouldBe(Drawn(builder.Build().Commands[0]), 51, 71, "a circle is snapped as any other box is");
    }

    [Fact]
    public void WhatIsDrawnUnderAPaintTransform_LandsOnItsPixelsFirst_AndIsMovedFromThere()
    {
        var builder = new DisplayListBuilder();
        builder.PushPaintTransform(ScaleAbout(61, 1.125f));
        builder.FillRRect(new RRect(new Rect(50.5f, 50.5f, 20, 20), Round), Ink);
        builder.PushClip(new RRect(new Rect(50.5f, 50.5f, 20, 20), Round));
        builder.FillRect(new Rect(50.5f, 50.5f, 20, 20), Ink);
        builder.PopClip();
        builder.Pop();
        builder.FillRRect(new RRect(new Rect(50.5f, 50.5f, 20, 20), Round), Ink);

        var commands = builder.Build().Commands;
        ShouldBe(Drawn(commands[0]), 49.75f, 72.25f, "22.5 wide about 61");
        ShouldBe(Drawn(commands[1]), 49.75f, 72.25f, "a square is moved as a circle is");
        ShouldBe(commands[1].Clip!.Value.Rect, 49.75f, 72.25f, "a clip lands where the fill it bounds does");
        ShouldBe(Drawn(commands[2]), 51, 71, "and the pop ends it");
    }

    [Fact]
    public void ATransformInsideAPaintTransform_StillPlacesWhatItMoves()
    {
        var builder = new DisplayListBuilder();
        builder.PushTransform(Matrix2D.Scale(2, 2));
        builder.PushPaintTransform(ScaleAbout(10, 1.5f));
        builder.PushTransform(Matrix2D.Translation(0.2f, 0.2f));
        builder.FillRRect(new RRect(new Rect(5, 5, 10, 10), new CornerRadii(5)), Ink);
        builder.Pop();
        builder.Pop();
        builder.Pop();

        // Placed at 5.2 dp, 10.4 device pixels, so at 10 to 30, and then scaled by a half about 20.
        ShouldBe(Drawn(builder.Build().Commands[0]), 5, 35, "its pixels are the ones its place gives it");
    }
}
