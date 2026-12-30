using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A clip is baked in device space when a command is recorded, so a picture drawn elsewhere moves it with what it cuts
/// (#1561): by the whole of the offset, where only its translation was read before, and inside the clip pushed around it.
/// </summary>
public class APictureKeepsItsClipWhereItIsDrawnTests
{
    private static readonly Paint Ink = Paint.Solid(Color.Black);

    /// <summary>A fill of 200 by 100 at (100, 100), cut to its left half with corners of 10.</summary>
    private static Picture Cut()
    {
        var builder = new DisplayListBuilder();
        builder.PushClip(new RRect(new Rect(100, 100, 100, 100), new CornerRadii(10)));
        builder.FillRRect(new RRect(new Rect(100, 100, 200, 100)), Ink);
        builder.BackdropBlur(new RRect(new Rect(100, 100, 100, 100)), 8);
        builder.PopClip();
        return builder.PictureFrom(0);
    }

    private static DrawCommand[] Drawn(Matrix2D offset, Rect? around = null)
    {
        var builder = new DisplayListBuilder();
        if (around is { } box) builder.PushClip(new RRect(box));
        builder.DrawPicture(Cut(), offset);
        if (around is not null) builder.PopClip();
        return builder.Build().Commands.ToArray();
    }

    [Fact]
    public void AScaledPicture_IsCutWhereItLands_WithItsCornersScaled()
    {
        var fill = Drawn(Matrix2D.Scale(0.5f, 0.5f))[0];

        fill.Clip!.Value.Rect.Should().Be(new Rect(50, 50, 50, 50));
        fill.Clip!.Value.Radii.Should().Be(new CornerRadii(5));
    }

    [Fact]
    public void AMovedPicture_KeepsTheSizeOfItsClip()
    {
        var fill = Drawn(Matrix2D.Translation(0.25f, 7))[0];

        fill.Clip!.Value.Rect.Should().Be(new Rect(100.25f, 107, 100, 100));
        fill.Clip!.Value.Radii.Should().Be(new CornerRadii(10));
    }

    [Fact]
    public void ALeaningPicture_IsCutByTheBoxAroundItsClip_WhereItLeansTo()
    {
        // About the clip's own centre, as the host leans the copy of an item it carries: the clip stays about there.
        var centre = Matrix2D.Translation(-150, -150) * Matrix2D.Rotation(MathF.PI / 2) * Matrix2D.Translation(150, 150);
        var box = Drawn(centre)[0].Clip!.Value.Rect;

        box.X.Should().BeApproximately(100, 0.01f);
        box.Y.Should().BeApproximately(100, 0.01f);
        box.Width.Should().BeApproximately(100, 0.01f);
        box.Height.Should().BeApproximately(100, 0.01f);
    }

    [Fact]
    public void APicture_IsDrawnInsideTheClipAroundIt()
    {
        Drawn(Matrix2D.Identity, new Rect(120, 0, 40, 400))[0].Clip!.Value.Rect.Should().Be(new Rect(120, 100, 40, 100));

        var uncut = new DisplayListBuilder();
        uncut.FillRRect(new RRect(new Rect(0, 0, 10, 10)), Ink);
        var builder = new DisplayListBuilder();
        builder.PushClip(new RRect(new Rect(2, 2, 4, 4)));
        builder.DrawPicture(uncut.PictureFrom(0), Matrix2D.Translation(1, 0));
        builder.PopClip();
        builder.Build().Commands[0].Clip!.Value.Rect.Should().Be(new Rect(2, 2, 4, 4));
    }

    /// <summary>A box that blurs itself (#2914) and a fill beside it, as they are drawn where they stand.</summary>
    private static void DrawBlurred(DisplayListBuilder builder)
    {
        builder.PushLayer(1, blur: 4);
        builder.FillRRect(new RRect(new Rect(0, 0, 20, 20)), Ink);
        builder.PopLayer();
        builder.FillRRect(new RRect(new Rect(30, 0, 20, 20)), Ink);
    }

    [Fact]
    public void ABlurredBoxOfAPicture_IsCutOnceItIsBlurred_AsOneDrawnThere()
    {
        var once = new DisplayListBuilder();
        DrawBlurred(once);
        var again = new DisplayListBuilder();
        var there = new DisplayListBuilder();
        foreach (var builder in new[] { again, there }) builder.PushClip(new RRect(new Rect(10, 0, 30, 10)));
        again.DrawPicture(once.PictureFrom(0), Matrix2D.Identity);
        DrawBlurred(there);
        foreach (var builder in new[] { again, there }) builder.PopClip();

        var drawn = again.Build().Commands.ToArray();

        // The layer takes the clip and what it holds takes none, or the blur would spread an edge the box has not.
        drawn.Select(command => (command.Kind, command.Clip)).Take(2).Should().Equal(
            (DrawCommandKind.BeginLayer, new RRect(new Rect(10, 0, 30, 10))), (DrawCommandKind.FillRRect, null));
        drawn.Where(command => command.Kind != DrawCommandKind.EndLayer).Should().Equal(
            there.Build().Commands.ToArray().Where(command => command.Kind != DrawCommandKind.EndLayer));
    }

    [Fact]
    public void ABackdropsBlur_ScalesWithThePicture()
    {
        var blurs = new[] { 1f, 0.5f }.Select(scale =>
            Drawn(Matrix2D.Scale(scale, scale)).Single(command => command.Kind == DrawCommandKind.BackdropBlur).StrokeWidth).ToArray();

        blurs[0].Should().BeGreaterThan(0);
        blurs[1].Should().Be(blurs[0] / 2);
    }

    [Fact]
    public void APartDrawnAgain_StandsInItsOwnPlace_UnderItsOwnTransformAndClip()
    {
        var builder = new DisplayListBuilder();
        void Fill(float width) => builder.FillRRect(new RRect(new Rect(0, 0, width, 10)), Ink);
        Fill(1);
        builder.PushTransform(Matrix2D.Translation(50, 0));
        builder.PushClip(new RRect(new Rect(0, 0, 30, 30)));
        var place = builder.Place;
        Fill(2);
        Fill(3);
        var end = builder.CommandCount;
        builder.PopClip();
        builder.Pop();
        Fill(4);

        builder.DrawAgain(place, end, again => again.FillRRect(new RRect(new Rect(0, 0, 9, 10)), Ink));
        Fill(5);

        var commands = builder.Build().Commands.ToArray();
        commands.Select(command => command.Shape.Rect.Width).Should().Equal(1, 9, 4, 5);
        commands.Select(command => command.Transform.M31).Should().Equal(0, 50, 0, 0);
        commands[1].Clip!.Value.Rect.Should().Be(new Rect(50, 0, 30, 30));
        commands[3].Clip.Should().BeNull("what is drawn next is where it was before");
    }

    [Fact]
    public void APartDrawnAgainWithNothing_LeavesTheRest()
    {
        var builder = new DisplayListBuilder();
        void Fill(float width) => builder.FillRRect(new RRect(new Rect(0, 0, width, 10)), Ink);
        Fill(1);
        var place = builder.Place;
        Fill(2);
        var end = builder.CommandCount;
        Fill(3);

        builder.DrawAgain(place, end, null);

        builder.Build().Commands.ToArray().Select(command => command.Shape.Rect.Width).Should().Equal(1, 3);
    }
}
