using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The macOS shell's wheel, read from events QUARTZ builds, the kind the system hands a window: a
/// trackpad's swipe in pixels, which AppKit reports as precise deltas, and a wheel's notch in lines.
/// The host's tests start from the travel; this is where the travel starts, the selectors, the signs
/// and the precise flag, and a swipe sideways is where it went wrong before both axes were read: the
/// window read <c>scrollingDeltaY</c> alone, and a horizontal swipe moved nothing.
/// <para>
/// Each event carries the deltas its case means, written into it after Quartz makes it (#2167). AppKit reads a wheel's
/// travel from the event's line delta and a trackpad's from its point delta (measured: zeroing the field zeroes
/// <c>scrollingDeltaY</c>, and nothing else does), and Quartz computes those fields from the window server's state as it
/// makes the event, its scroll acceleration included. A full suite on a loaded Mac once had Quartz make a three-line
/// notch with no lines in it, and the case read a notch that moved nothing: a fact about the window server at that
/// moment, not about this reader. So the case states the event, and reads back what it stated before AppKit does.
/// </para>
/// </summary>
[SupportedOSPlatform("macos")]
public partial class MacWheelTests
{
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const uint UnitPixel = 0;
    private const uint UnitLine = 1;

    // The fields of CGEventTypes.h a scroll event's travel lives in (CGEventField, a uint32_t).
    private const uint DeltaAxis1 = 11;
    private const uint DeltaAxis2 = 12;
    private const uint IsContinuous = 88;
    private const uint PointDeltaAxis1 = 96;
    private const uint PointDeltaAxis2 = 97;

    // …and where two fingers are in their swipe, or in what its flick left: CGScrollPhase and CGMomentumScrollPhase.
    private const uint ScrollPhase = 99;
    private const uint MomentumPhase = 123;

    [LibraryImport(CoreGraphics)]
    private static partial IntPtr CGEventCreateScrollWheelEvent2(IntPtr source, uint units, uint wheelCount,
        int wheel1, int wheel2, int wheel3);

    [LibraryImport(CoreGraphics)]
    private static partial void CGEventSetIntegerValueField(IntPtr scrollEvent, uint field, long value);

    [LibraryImport(CoreGraphics)]
    private static partial long CGEventGetIntegerValueField(IntPtr scrollEvent, uint field);

    [LibraryImport(CoreFoundation)]
    private static partial void CFRelease(IntPtr value);

    /// <summary>The scroll event AppKit makes of Quartz's: <paramref name="down"/> on the first wheel,
    /// the vertical one, and <paramref name="across"/> on the second, in <paramref name="units"/>. Quartz is asked
    /// for <paramref name="made"/> on the first wheel (the same <paramref name="down"/> unless a case says otherwise),
    /// and the event is then told the deltas the case means, whatever Quartz made of them.</summary>
    private static (float Across, float Down, bool Stepped) Read(uint units, int down, int across, int? made = null) =>
        Ask(units, down, across, MacWheel.Read, made);

    /// <summary>What <paramref name="ask"/> answers of the scroll event AppKit makes of Quartz's, at this
    /// <paramref name="phase"/> of a swipe or of its <paramref name="momentum"/>.</summary>
    private static T Ask<T>(uint units, int down, int across, Func<IntPtr, T> ask, int? made = null, long phase = 0, long momentum = 0)
    {
        var quartz = CGEventCreateScrollWheelEvent2(IntPtr.Zero, units, 2, made ?? down, across, 0);
        quartz.Should().NotBe(IntPtr.Zero);
        try
        {
            // A wheel's lines are its line deltas, and a trackpad's points its point deltas, with the flag that says
            // which the event is: the fields AppKit reads, stated rather than left to the window server.
            var (first, second) = units == UnitLine ? (DeltaAxis1, DeltaAxis2) : (PointDeltaAxis1, PointDeltaAxis2);
            CGEventSetIntegerValueField(quartz, first, down);
            CGEventSetIntegerValueField(quartz, second, across);
            CGEventSetIntegerValueField(quartz, IsContinuous, units == UnitLine ? 0 : 1);
            CGEventSetIntegerValueField(quartz, ScrollPhase, phase);
            CGEventSetIntegerValueField(quartz, MomentumPhase, momentum);
            (CGEventGetIntegerValueField(quartz, first), CGEventGetIntegerValueField(quartz, second)).Should().Be(
                ((long)down, (long)across), "the event carries the deltas the case means before AppKit reads it");

            var appKit = Send(AppKitClass("NSEvent"), Sel("eventWithCGEvent:"), quartz);
            appKit.Should().NotBe(IntPtr.Zero, "AppKit makes an NSEvent of every Quartz event");
            return ask(appKit);
        }
        finally
        {
            CFRelease(quartz);
        }
    }

    private static IntPtr AppKitClass(string name) => AppKit.Class(name);

    [MacFact]
    public void ATrackpadSwipe_MovesBothAxesAsItCame()
    {
        // A swipe up and to the left: the content goes up and left, so the view travels down and across.
        var (across, down, stepped) = Read(UnitPixel, down: -30, across: -50);

        stepped.Should().BeFalse("a trackpad's deltas are precise, and apply as they come");
        across.Should().Be(50);
        down.Should().Be(30);
    }

    [MacFact]
    public void ASidewaysSwipe_MovesOnlyAcross()
    {
        var (across, down, _) = Read(UnitPixel, down: 0, across: 40);

        across.Should().Be(-40);
        down.Should().Be(0);
    }

    /// <summary>Two fingers' swipe, from the event Quartz makes to what a listener hears (#1662): its phases are what tells it
    /// from a wheel, and the momentum its flick leaves.</summary>
    [MacFact]
    public void ASwipesPhases_ReachAListener_AsOneGesture()
    {
        var stage = new PanZoomStage();
        var trackpad = new MacTrackpad();
        void Swipe(int down, long phase, long momentum = 0) => Ask(UnitPixel, down, 0, gesture =>
        {
            trackpad.Read(gesture, stage.Host, 50, 20, KeyModifiers.None, 0);
            return true;
        }, phase: phase, momentum: momentum);

        const long may = 128, began = 1, changed = 2, ended = 4;
        Swipe(0, may);
        Swipe(-3, began);
        Swipe(-20, changed);
        Swipe(0, ended);
        Swipe(-15, 0, momentum: 1);
        Swipe(-5, 0, momentum: 2);
        Swipe(0, 0, momentum: 3);

        stage.Phases.Should().Equal(PointerPhase.PanZoomStart, PointerPhase.PanZoomUpdate, PointerPhase.PanZoomUpdate,
            PointerPhase.PanZoomEnd);
        stage.Last.Pan.Should().Be(new Point(0, -23));
        stage.Scrolled.Should().Be(43);
    }

    [MacFact]
    public void AWheelNotch_StepsByLines()
    {
        var (across, down, stepped) = Read(UnitLine, down: -3, across: 0);

        stepped.Should().BeTrue("a wheel's lines glide");
        down.Should().Be(3 * Touch.WheelLine);
        across.Should().Be(0);
    }

    /// <summary>
    /// The state the full suite once met (#2167): Quartz made a notch with no lines in it. The reader reads the lines the
    /// event carries, so stated, they are read, and what the window server made of the notch decides nothing.
    /// </summary>
    [MacFact]
    public void AWheelNotch_ReadsTheLinesItsEventCarries_WhateverQuartzMadeOfIt()
    {
        var (_, down, stepped) = Read(UnitLine, down: -3, across: 0, made: 0);

        stepped.Should().BeTrue();
        down.Should().Be(3 * Touch.WheelLine);
    }
}
