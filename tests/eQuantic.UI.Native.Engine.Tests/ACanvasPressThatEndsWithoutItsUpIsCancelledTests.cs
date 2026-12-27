using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A press a canvas took that ends without its up tells the canvas so (#2491), once and in place of the up, as
/// Flutter's <c>Listener.onPointerCancel</c> does and as the web's canvas hears the browser's <c>pointercancel</c>
/// (canvas-cancel.spec.ts). It ends without its up when a shell cancels it, which is how both desktop shells report a
/// capture another window took (the Windows shell's <c>WM_CAPTURECHANGED</c>, the Mac's lost mouse), or when another
/// press goes down while it is still followed (#2447). A drag the app draws can then be dropped rather than left open.
/// </summary>
public class ACanvasPressThatEndsWithoutItsUpIsCancelledTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>A 200 by 100 canvas that tells <paramref name="heard"/> what it hears.</summary>
    private static Canvas Drawn(List<string> heard) =>
        new(_ => { }, width: SizeValue.Fixed(200), height: SizeValue.Fixed(100))
        {
            OnPointerDown = _ => heard.Add("down"),
            OnPointerUp = _ => heard.Add("up"),
            OnPointerCancel = () => heard.Add("cancel"),
        };

    /// <summary>The canvas over a box, each 100 tall, in a 200 by 400 window.</summary>
    private static PhotonHost Open(Canvas canvas)
    {
        var column = new Column(gap: 0);
        column.Add(canvas);
        column.Add(new Box(new BoxStyle { Width = 200, Height = 100, Background = Theme.Surface }));
        var host = new PhotonHost(column, Theme, TestSettings.Light, 200, 400);
        host.RenderFrame(new DisplayListBuilder(), 0);
        return host;
    }

    [Fact]
    public void AShellsCancel_TellsTheCanvasOnce_InPlaceOfTheUp()
    {
        var heard = new List<string>();
        var host = Open(Drawn(heard));

        host.PressDown(100, 50, kind: PointerKind.Touch);
        host.PointerCancel(PointerKind.Touch);
        host.PressUp(100, 50);

        heard.Should().Equal(["down", "cancel"], "the press ended without its up, and the canvas hears no up for it");
    }

    [Fact]
    public void APressThatGoesDownWhileTheCanvasPressIsFollowed_TellsTheCanvasItWasCancelled()
    {
        var heard = new List<string>();
        var host = Open(Drawn(heard));

        host.PressDown(100, 50, kind: PointerKind.Touch);
        host.PressDown(100, 150, kind: PointerKind.Touch);
        host.PressUp(100, 150);

        heard.Should().Equal(["down", "cancel"], "the second press ended the first, and its up is not the canvas's");
    }

    /// <summary>A finger the system cancels is gone, so the canvas hears its leave too: after the cancel, as the browser
    /// fires <c>pointercancel</c> before <c>pointerleave</c>.</summary>
    [Fact]
    public void AFingerTheSystemCancels_IsCancelledBeforeItLeaves_AsInTheBrowser()
    {
        var heard = new List<string>();
        var host = Open(new Canvas(_ => { }, width: SizeValue.Fixed(200), height: SizeValue.Fixed(100))
        {
            OnPointerDown = _ => heard.Add("down"),
            OnPointerMove = _ => { },
            OnPointerLeave = () => heard.Add("leave"),
            OnPointerCancel = () => heard.Add("cancel"),
        });

        host.PointerMove(100, 50, PointerKind.Touch);
        host.PressDown(100, 50, kind: PointerKind.Touch);
        host.PointerCancel(PointerKind.Touch);

        heard.Should().Equal(["down", "cancel", "leave"], "the press ends, then the finger leaves, as the browser says it");
    }

    [Fact]
    public void APressThatEndsWithItsUp_IsNeverCancelled()
    {
        var heard = new List<string>();
        var host = Open(Drawn(heard));

        host.PressDown(100, 50, kind: PointerKind.Touch);
        host.PressUp(100, 50);
        host.PointerCancel(PointerKind.Touch);

        heard.Should().Equal(["down", "up"], "a press that had its up is over, and a cancel after it is no one's");
    }

    [Fact]
    public void ACanvasThatHearsOnlyTheCancel_TakesThePressForIt()
    {
        var heard = new List<string>();
        var host = Open(new Canvas(_ => { }, width: SizeValue.Fixed(200), height: SizeValue.Fixed(100))
        {
            OnPointerCancel = () => heard.Add("cancel"),
        });

        host.PressDown(100, 50, kind: PointerKind.Touch);
        host.PointerCancel(PointerKind.Touch);

        heard.Should().Equal(["cancel"], "a canvas that listens for the cancel alone still takes the press it may cancel");
    }
}
