using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Primitives.AppLifecycleState;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a Mac window and its application add up to as the app's lifecycle (#1566): active, hidden, miniaturized
/// and occluded, each a notification of its own, read together. The pure half; the real window is the next class.
/// The shell's assembly is the Mac's alone, so it runs where the shell does, as the key names do.
/// </summary>
[SupportedOSPlatform("macos")]
public class MacWindowLifecycleTests
{
    private static (MacWindowLifecycle Window, List<AppLifecycleState> Heard) Watched()
    {
        var relay = new AppLifecycleRelay();
        var heard = new List<AppLifecycleState>();
        relay.Subscribe(heard.Add);
        return (new MacWindowLifecycle(relay), heard);
    }

    [MacTheory]
    // active, applicationHidden, miniaturized, occluded
    [InlineData(true, false, false, false, Resumed)]
    [InlineData(false, false, false, false, Inactive)]
    [InlineData(true, false, true, false, Hidden)]
    [InlineData(false, false, true, false, Hidden)]
    [InlineData(true, true, false, false, Hidden)]
    [InlineData(false, true, false, false, Hidden)]
    [InlineData(true, false, false, true, Hidden)]
    [InlineData(false, false, false, true, Hidden)]
    public void TheFourFacts_AddUpToOneState(bool active, bool applicationHidden, bool miniaturized, bool occluded,
        AppLifecycleState expected) =>
        MacWindowLifecycle.StateOf(active, applicationHidden, miniaturized, occluded).Should().Be(expected);

    [MacFact]
    public void BeforeTheWindowAppears_TheAppSaysNothing_ThenEntersTheStateItIsIn()
    {
        var (window, heard) = Watched();

        // AppKit answers "not visible" for a window it has not yet determined, and an app started behind another
        // application's window is not in view either.
        window.Read(active: false, applicationHidden: false, miniaturized: false, occluded: true);
        window.Read(active: true, applicationHidden: false, miniaturized: false, occluded: true);
        heard.Should().BeEmpty("the app is detached until its window first appears");
        window.Read(active: false, applicationHidden: false, miniaturized: false, occluded: false);

        heard.Should().Equal(Inactive);
    }

    [MacFact]
    public void AnAppActiveAndInView_IsResumed()
    {
        var (window, heard) = Watched();

        window.Read(active: true, applicationHidden: false, miniaturized: false, occluded: false);

        heard.Should().Equal(Resumed);
    }

    [MacFact]
    public void AnotherApplicationInFront_IsInactive_AndBackAgain_IsResumed()
    {
        var (window, heard) = Watched();
        window.Read(true, false, false, false);
        heard.Clear();

        window.Read(active: false, applicationHidden: false, miniaturized: false, occluded: false);
        window.Read(active: true, applicationHidden: false, miniaturized: false, occluded: false);

        heard.Should().Equal(Inactive, Resumed);
    }

    [MacTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Miniaturized_WhileActive_IsInactive_ThenHidden_InEitherOrderOfItsFacts(bool resignedFirst)
    {
        var (window, heard) = Watched();
        window.Read(true, false, false, false);
        heard.Clear();

        if (resignedFirst)
        {
            window.Read(active: false, applicationHidden: false, miniaturized: false, occluded: false);
            window.Read(active: false, applicationHidden: false, miniaturized: true, occluded: false);
        }
        else
        {
            window.Read(active: true, applicationHidden: false, miniaturized: true, occluded: false);
            window.Read(active: false, applicationHidden: false, miniaturized: true, occluded: false);
        }

        heard.Should().Equal(Inactive, Hidden);
    }

    [MacFact]
    public void TheApplicationHidden_IsHidden_AndUnhiddenInFront_IsResumedThroughInactive()
    {
        var (window, heard) = Watched();
        window.Read(true, false, false, false);
        heard.Clear();

        window.Read(active: false, applicationHidden: true, miniaturized: false, occluded: true);
        window.Read(active: true, applicationHidden: false, miniaturized: false, occluded: false);

        heard.Should().Equal(Inactive, Hidden, Inactive, Resumed);
    }

    [MacFact]
    public void AWindowCoveredByAnother_IsHidden_EvenWhileTheApplicationIsActive()
    {
        var (window, heard) = Watched();
        window.Read(true, false, false, false);
        heard.Clear();

        window.Read(active: true, applicationHidden: false, miniaturized: false, occluded: true);

        heard.Should().Equal(Inactive, Hidden);
    }

    [MacFact]
    public void Closed_WhileInFront_PassesEveryStateToDetached()
    {
        var (window, heard) = Watched();
        window.Read(true, false, false, false);
        heard.Clear();

        window.Closed();

        heard.Should().Equal(Inactive, Hidden, Paused, Detached);
    }

    [MacFact]
    public void AfterItClosed_AFactThatArrivesLate_DoesNotWalkTheAppBackUp()
    {
        var (window, heard) = Watched();
        window.Read(true, false, false, false);
        window.Closed();
        heard.Clear();

        // The application resigns as it quits: the relay would enter this state directly from detached.
        window.Read(active: false, applicationHidden: false, miniaturized: false, occluded: false);
        window.Closed();

        heard.Should().BeEmpty("a closed window says nothing more");
    }
}
