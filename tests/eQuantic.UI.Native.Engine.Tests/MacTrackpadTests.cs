using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Native.Shell.Apple.ObjC;
using static eQuantic.UI.Native.Shell.MacOS.MacTrackpad;
using static eQuantic.UI.Primitives.PointerPhase;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the macOS shell makes of a trackpad's events (#1662). What it decides runs on every machine, and what it asks an
/// <c>NSEvent</c> is checked against AppKit on a Mac. <see cref="MacWheelTests"/> reads a swipe from an event Quartz builds.
/// </summary>
[SupportedOSPlatform("macos")]
public partial class MacTrackpadTests
{
    private const KeyModifiers None = KeyModifiers.None;

    private readonly PanZoomStage _stage = new();
    private readonly MacTrackpad _trackpad = new();

    private void Swipe(float down, ulong phase, ulong momentum = 0, bool stepped = false) =>
        _trackpad.Scrolled(_stage.Host, 50, 20, (0, down, stepped), phase, momentum, None, 0);

    private void Pinch(double magnification, ulong phase) => _trackpad.Pinched(_stage.Host, 50, 20, magnification, phase, None, 0);

    private void Turn(float degrees, ulong phase) => _trackpad.Turned(_stage.Host, 50, 20, degrees, phase, None, 0);

    [Fact]
    public void ASwipe_IsAGesture_AndWhatItsFlickLeavesIsNot()
    {
        Swipe(0, MayBegin);
        Swipe(3, Began);
        Swipe(20, Changed);
        Swipe(0, Ended);
        Swipe(15, 0, momentum: Began);
        Swipe(5, 0, momentum: Changed);
        Swipe(0, 0, momentum: Ended);

        _stage.Phases.Should().Equal(PanZoomStart, PanZoomUpdate, PanZoomUpdate, PanZoomEnd);
        _stage.Last.Pan.Should().Be(new Point(0, -23));
        _stage.Scrolled.Should().Be(43, "the list goes on by the momentum");
    }

    [Fact]
    public void FingersThatRestedAndLifted_AreAGestureThatDidNothing()
    {
        Swipe(0, MayBegin);
        Swipe(0, Cancelled);

        _stage.Phases.Should().Equal(PanZoomStart, PanZoomEnd);
        _stage.Last.Should().Be(PanZoomReading.None);
    }

    [Fact]
    public void ASwipeAPinchAndATurnAtOnce_AreOneGesture_UntilTheLastOfThemEnds()
    {
        Swipe(10, Began);
        Pinch(0, Began);
        Pinch(0.5, Changed);
        Turn(-45, Began);
        Pinch(0.5, Changed);
        Swipe(0, Ended);
        Turn(-45, Changed);
        Pinch(0, Ended);
        Turn(0, Ended);

        _stage.Phases.Where(phase => phase != PanZoomUpdate).Should().Equal(PanZoomStart, PanZoomEnd);
        _stage.Last.Pan.Should().Be(new Point(0, -10));
        _stage.Last.Scale.Should().BeApproximately(2, 0.0001f, "a magnification of one is twice the size");
        _stage.Last.Rotation.Should().BeApproximately(MathF.PI / 2, 0.0001f, "AppKit counts degrees the other way about");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMousesWheel_HasNoPhase_AndIsAMouses(bool stepped)
    {
        Swipe(48, 0, stepped: stepped);

        var heard = _stage.Heard.Should().ContainSingle().Subject;
        (heard.Phase, heard.Kind).Should().Be((PointerPhase.Scroll, PointerKind.Mouse));
    }

    [Fact]
    public void TheEndOfAGestureTheWindowDidNotSeeBegin_IsHeardByNoOne()
    {
        Pinch(0, Ended);
        Swipe(0, Cancelled);

        _stage.Heard.Should().BeEmpty();
    }

    [LibraryImport("/usr/lib/libobjc.A.dylib")]
    private static partial IntPtr class_getInstanceMethod(IntPtr type, IntPtr selector);

    [LibraryImport("/usr/lib/libobjc.A.dylib")]
    private static partial IntPtr method_getTypeEncoding(IntPtr method);

    /// <summary>
    /// A selector AppKit does not have ends the app, and one read as another type answers what the register held before:
    /// <c>rotation</c> is a float, and the rest of a gesture's numbers are doubles.
    /// </summary>
    [MacFact]
    public void AppKitAnswersWhatIsAskedOfAGesture_InTheTypeItIsReadAs()
    {
        var read = new Dictionary<string, char>
        {
            ["phase"] = 'Q', ["momentumPhase"] = 'Q', ["magnification"] = 'd', ["rotation"] = 'f', ["modifierFlags"] = 'Q',
        };

        var answered = read.ToDictionary(asked => asked.Key, asked =>
        {
            var method = class_getInstanceMethod(AppKit.Class("NSEvent"), Sel(asked.Key));
            return method == IntPtr.Zero ? '?' : Marshal.PtrToStringUTF8(method_getTypeEncoding(method))![0];
        });

        answered.Should().Equal(read);
    }
}
