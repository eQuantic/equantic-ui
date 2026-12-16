using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.Windows;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The arithmetic of a held pointer on Windows (#1664), over a fake system: the hidden cursor waits at the park, and
/// each move's distance from it is the travel. The real window is <see cref="HeldPointerWindowTests"/>, and the Mac's
/// arithmetic <see cref="MacPointerHoldTests"/>.
/// </summary>
[SupportedOSPlatform("windows")]
public class PointerHoldTests
{
    /// <summary>A system whose park is (400, 300), or <paramref name="park"/>, and whose screen begins at x = 0: a
    /// cursor placed left of it lands on the edge, as Windows keeps it.</summary>
    private sealed class WindowsSystem((int X, int Y)? park = null) : PointerHold.ISystem
    {
        public List<string> Calls { get; } = [];

        public (int X, int Y) Park() => park ?? (400, 300);

        public (int X, int Y) PlaceCursor(int x, int y)
        {
            Calls.Add($"place {x},{y}");
            return (Math.Max(0, x), y);
        }

        public void HideCursor() => Calls.Add("hide");
    }

    [WindowsFact]
    public void OnWindows_TheCursorHidesAtThePark_AndEachMoveAwayFromItIsTheTravel()
    {
        var system = new WindowsSystem();
        var hold = new PointerHold(system);

        hold.Begin(100, 50);
        system.Calls.Should().Equal("hide", "place 400,300");

        hold.Moved(410, 290).Should().BeTrue();
        hold.At.Should().Be((110, 40));
        hold.Moved(400, 300).Should().BeFalse("the cursor's own return to the park is no move");
        hold.Moved(300, 300).Should().BeTrue();

        hold.At.Should().Be((10, 40));
        system.Calls.Should().Equal("hide", "place 400,300", "place 400,300", "place 400,300");
    }

    /// <summary>The whole point of the park: a travel many screens wide adds up, where the real cursor would have
    /// stopped at the edge after the first.</summary>
    [WindowsFact]
    public void OnWindows_ATravelPastTheScreensEdge_AddsUpWhole()
    {
        var hold = new PointerHold(new WindowsSystem());

        hold.Begin(20, 300);
        for (var step = 0; step < 100; step++) hold.Moved(400 - 50, 300);

        hold.At.Should().Be((20 - 5000, 300));
    }

    /// <summary>A park the system moved onto the screen (a window half off it) is where the cursor landed: its echo
    /// there is no move, and the travel never runs by itself.</summary>
    [WindowsFact]
    public void OnWindows_AParkTheSystemMovedOntoTheScreen_IsWhereTheCursorLanded()
    {
        var hold = new PointerHold(new WindowsSystem(park: (-200, 300)));

        hold.Begin(50, 300);
        for (var echo = 0; echo < 10; echo++) hold.Moved(0, 300).Should().BeFalse("the cursor landed on the edge");
        hold.Moved(30, 300).Should().BeTrue();

        hold.At.Should().Be((80, 300));
    }

    [WindowsFact]
    public void OnWindows_TheEnd_PutsTheCursorBackWhereTheHoldBegan_Once()
    {
        var system = new WindowsSystem();
        var hold = new PointerHold(system);
        hold.Begin(100, 50);
        hold.Moved(450, 300);

        hold.End();
        hold.End();

        hold.Holding.Should().BeFalse();
        hold.Began.Should().Be((100, 50));
        system.Calls[^1].Should().Be("place 100,50");
        system.Calls.Count(call => call == "place 100,50").Should().Be(1);
        hold.Moved(500, 300).Should().BeFalse("a move after the end is the window's own again");
    }
}
