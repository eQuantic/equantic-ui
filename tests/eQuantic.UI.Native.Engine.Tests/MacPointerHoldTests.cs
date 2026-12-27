using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.MacOS;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The arithmetic of a held pointer on macOS (#1664), over a fake system: the cursor is detached from the mouse, and
/// each event's own delta is the travel. Windows' is <see cref="PointerHoldTests"/>.
/// </summary>
[SupportedOSPlatform("macos")]
public class MacPointerHoldTests
{
    private sealed class MacSystem : MacPointerHold.ISystem
    {
        public List<string> Calls { get; } = [];

        public void Detach() => Calls.Add("detach");

        public void Attach() => Calls.Add("attach");
    }

    [MacFact]
    public void OnMac_TheCursorIsDetached_AndEachEventsDeltaIsTheTravel()
    {
        var system = new MacSystem();
        var hold = new MacPointerHold(system);

        hold.Begin(100, 50);
        hold.Moved(-30.5, 4);
        hold.Moved(-2000, -10);

        hold.At.Should().Be((100 - 2030.5f, 44f));
        hold.End();
        hold.End();
        system.Calls.Should().Equal("detach", "attach");
        hold.Moved(10, 10);
        hold.At.Should().Be((100 - 2030.5f, 44f), "a delta after the end is no longer the hold's");
    }
}
