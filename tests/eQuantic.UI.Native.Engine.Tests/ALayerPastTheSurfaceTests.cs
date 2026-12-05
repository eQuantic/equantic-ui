using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// #2038 on the Reference, and the rule every renderer reads (<see cref="DisplayList.LayerMeetsSurface"/>): a layer
/// nothing of which reaches the surface takes no surface of its own and changes no pixel. The GPU renderer's side,
/// counted in targets, is in <see cref="RendererTargetPoolTests"/>; the pixels of layers across and past the edge on
/// every backend are the golden scene <c>layers-across-and-past-the-edge</c>.
/// </summary>
public class ALayerPastTheSurfaceTests
{
    private const int Size = 256;

    /// <summary>What one layer surface of the Reference costs: a <see cref="LinearColor"/>, four floats, a pixel.</summary>
    private const long SurfaceBytes = (long)Size * Size * 16;

    private static readonly Paint Ink = Paint.Solid(Color.FromRgb(0x40, 0x9C, 0xFF));

    private static DisplayList Scene(float? groupTop, float? maskedLeft)
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        builder.FillRect(new Rect(16, 16, 64, 64), Paint.Solid(Color.Black));
        if (groupTop is { } top)
        {
            builder.PushLayer(0.5f);
            builder.FillRect(new Rect(0, top, Size, 40), Ink);
            builder.PopLayer();
        }
        if (maskedLeft is { } left)
        {
            var box = new Rect(left, 120, 80, 40);
            OpacityMaskLayerTests.PushMask(builder, new LinearOpacityGradient(90, [new(0, 1), new(1, 0)]), box);
            builder.FillRect(box, Ink);
            builder.PopLayer();
        }
        return builder.Build();
    }

    private static (byte[] Pixels, long Allocated) Render(DisplayList list)
    {
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(Size, Size);
        // MaxDegreeOfParallelism is 1, so every surface the frame takes is allocated on this thread.
        var before = GC.GetAllocatedBytesForCurrentThread();
        backend.Render(list, surface);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var pixels = new byte[Size * Size * 4];
        surface.ReadPixelsSrgb(pixels);
        return (pixels, allocated);
    }

    [Fact]
    public void OnTheReference_LayersPastTheSurface_TakeNoSurface_AndChangeNoPixel()
    {
        var shown = Render(Scene(groupTop: 100, maskedLeft: 100));
        var past = Render(Scene(groupTop: Size + 10, maskedLeft: Size + 10));
        var without = Render(Scene(groupTop: null, maskedLeft: null));

        shown.Allocated.Should().BeGreaterThanOrEqualTo(2 * SurfaceBytes,
            "two layers that show draw into a surface each, which the measure sees");
        past.Allocated.Should().BeLessThan(SurfaceBytes / 2, "two layers past the surface take none");
        past.Pixels.Should().Equal(without.Pixels, "and the picture is the one the frame draws without them");
    }

    [Fact]
    public void TheIndexOfACommandThatBeginsNoLayer_IsRefused()
    {
        var list = Scene(groupTop: 100, maskedLeft: null);

        list.Invoking(l => l.LayerMeetsSurface(1, Size, Size)).Should().Throw<ArgumentOutOfRangeException>(
            "command 1 is the black fill, not a layer");
        list.Invoking(l => l.LayerMeetsSurface(list.Count, Size, Size)).Should().Throw<ArgumentOutOfRangeException>();
        list.LayerMeetsSurface(2, Size, Size).Should().BeTrue("command 2 begins the group, which shows");
    }

    [Fact]
    public void ACommandWhoseReachIsNotANumber_ReachesEverything()
    {
        var builder = new DisplayListBuilder();
        builder.PushTransform(new Matrix2D(float.NaN, 0, 0, 1, 0, 10_000));
        builder.PushLayer(0.5f);
        builder.FillRect(new Rect(0, 0, 10, 10), Ink);
        builder.PopLayer();
        builder.Pop();

        builder.Build().LayerMeetsSurface(0, Size, Size).Should().BeTrue(
            "a box that is not a number cannot be said to miss the surface, so the layer is drawn as it always was");
    }
}
