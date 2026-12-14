using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a component hears when the app changes state (#1566). Every target reports where the app is now, from
/// its own facts, and the relay decides what is heard: each state between the two, in order, so a component
/// acting on one state hears it whichever way the app went.
/// </summary>
public class AppLifecycleRelayTests
{
    [Fact]
    public void BeforeTheViewShows_TheAppIsDetached_AndHearsNothingUntilAReport()
    {
        var relay = new AppLifecycleRelay();
        var heard = new List<AppLifecycleState>();
        using var _ = relay.Subscribe(heard.Add);

        relay.Current.Should().Be(AppLifecycleState.Detached);
        heard.Should().BeEmpty();
    }

    /// <summary>
    /// Started behind another window, the app is hidden from its first report. Flutter walks up from detached
    /// and says resumed first, and a component that starts its work on resumed starts it for a screen nobody
    /// saw: from detached the app enters the state reported and nothing before it.
    /// </summary>
    [Fact]
    public void FromDetached_TheAppEntersTheStateReported_AndNothingBeforeIt()
    {
        var relay = new AppLifecycleRelay();
        var heard = new List<AppLifecycleState>();
        using var _ = relay.Subscribe(heard.Add);

        relay.Report(AppLifecycleState.Hidden);

        heard.Should().Equal(AppLifecycleState.Hidden);
        relay.Current.Should().Be(AppLifecycleState.Hidden);
    }

    [Fact]
    public void Minimized_WhileInFront_IsHeardAsInactive_ThenHidden_AndRestoredTheSameWayBack()
    {
        var relay = new AppLifecycleRelay();
        relay.Report(AppLifecycleState.Resumed);
        var heard = new List<AppLifecycleState>();
        using var _ = relay.Subscribe(heard.Add);

        relay.Report(AppLifecycleState.Hidden);
        relay.Report(AppLifecycleState.Resumed);

        heard.Should().Equal(
            AppLifecycleState.Inactive, AppLifecycleState.Hidden,
            AppLifecycleState.Inactive, AppLifecycleState.Resumed);
    }

    [Fact]
    public void ClosedWhileInFront_PassesEveryStateOnItsWayToDetached()
    {
        var relay = new AppLifecycleRelay();
        relay.Report(AppLifecycleState.Resumed);
        var heard = new List<AppLifecycleState>();
        using var _ = relay.Subscribe(heard.Add);

        relay.Report(AppLifecycleState.Detached);

        heard.Should().Equal(
            AppLifecycleState.Inactive, AppLifecycleState.Hidden, AppLifecycleState.Paused, AppLifecycleState.Detached);
        relay.Current.Should().Be(AppLifecycleState.Detached);
    }

    [Fact]
    public void AStateSaidTwice_IsHeardOnce()
    {
        var relay = new AppLifecycleRelay();
        var heard = new List<AppLifecycleState>();
        using var _ = relay.Subscribe(heard.Add);

        relay.Report(AppLifecycleState.Resumed);
        relay.Report(AppLifecycleState.Resumed);

        heard.Should().Equal(AppLifecycleState.Resumed);
    }

    [Fact]
    public void EveryListenerHearsEachStep_BeforeTheNextStepIsHeard()
    {
        var relay = new AppLifecycleRelay();
        relay.Report(AppLifecycleState.Resumed);
        var heard = new List<string>();
        using var a = relay.Subscribe(state => heard.Add($"a:{state}"));
        using var b = relay.Subscribe(state => heard.Add($"b:{state}"));

        relay.Report(AppLifecycleState.Hidden);

        heard.Should().Equal("a:Inactive", "b:Inactive", "a:Hidden", "b:Hidden");
    }

    [Fact]
    public void ADisposedListenerHearsNothing_EvenWhenItDisposesFromItsOwnCallback()
    {
        var relay = new AppLifecycleRelay();
        var heard = new List<AppLifecycleState>();
        IDisposable? subscription = null;
        subscription = relay.Subscribe(state =>
        {
            heard.Add(state);
            subscription!.Dispose();
        });

        relay.Report(AppLifecycleState.Resumed);
        relay.Report(AppLifecycleState.Hidden);
        subscription.Dispose();

        heard.Should().Equal(AppLifecycleState.Resumed);
    }

    /// <summary>A component unmounted at Inactive, in the middle of a walk to Hidden, must not hear Hidden: its
    /// SetState would reach a component no longer in the tree.</summary>
    [Fact]
    public void AListenerDisposedInTheMiddleOfAWalk_HearsNoneOfTheRest()
    {
        var relay = new AppLifecycleRelay();
        relay.Report(AppLifecycleState.Resumed);
        var heard = new List<AppLifecycleState>();
        IDisposable? subscription = null;
        subscription = relay.Subscribe(state =>
        {
            heard.Add(state);
            subscription!.Dispose();
        });

        relay.Report(AppLifecycleState.Paused);

        heard.Should().Equal(AppLifecycleState.Inactive);
    }

    /// <summary>Current moves with each step, as Flutter's lifecycleState does: a listener told Inactive on the way
    /// to Paused reads Inactive, not the end of the walk.</summary>
    [Fact]
    public void CurrentIsTheStepBeingTold_WhileAWalkIsHeard()
    {
        var relay = new AppLifecycleRelay();
        relay.Report(AppLifecycleState.Resumed);
        var read = new List<string>();
        using var _ = relay.Subscribe(state => read.Add($"{state}:{relay.Current}"));

        relay.Report(AppLifecycleState.Paused);

        read.Should().Equal("Inactive:Inactive", "Hidden:Hidden", "Paused:Paused");
    }

    /// <summary>
    /// A report made from inside a listener, as a modal dialog's message pump delivers an activation inside the
    /// callback that opened it, waits for the walk being told: both are heard whole, in the order they were made,
    /// and Current ends at the last report, never at the end of a walk computed before it.
    /// </summary>
    [Fact]
    public void AReportMadeWhileAWalkIsTold_WaitsItsTurn_AndEachIsHeardWhole()
    {
        var relay = new AppLifecycleRelay();
        relay.Report(AppLifecycleState.Resumed);
        var heard = new List<AppLifecycleState>();
        var reentered = false;
        using var _ = relay.Subscribe(state =>
        {
            heard.Add(state);
            if (state != AppLifecycleState.Inactive || reentered) return;
            reentered = true;
            relay.Report(AppLifecycleState.Resumed);
        });

        relay.Report(AppLifecycleState.Paused);

        heard.Should().Equal(
            AppLifecycleState.Inactive, AppLifecycleState.Hidden, AppLifecycleState.Paused,
            AppLifecycleState.Hidden, AppLifecycleState.Inactive, AppLifecycleState.Resumed);
        relay.Current.Should().Be(AppLifecycleState.Resumed);
    }

    [Fact]
    public void AListenerThatThrows_EndsItsWalkWhereItWasTold_AndTheNextReportIsHeard()
    {
        var relay = new AppLifecycleRelay();
        relay.Report(AppLifecycleState.Resumed);
        var heard = new List<AppLifecycleState>();
        var thrown = false;
        using var _ = relay.Subscribe(state =>
        {
            heard.Add(state);
            if (state != AppLifecycleState.Inactive || thrown) return;
            thrown = true;
            throw new InvalidOperationException("a listener failed");
        });

        var report = () => relay.Report(AppLifecycleState.Hidden);
        report.Should().Throw<InvalidOperationException>();
        relay.Current.Should().Be(AppLifecycleState.Inactive, "the walk ended at the last state told");

        relay.Report(AppLifecycleState.Hidden);
        heard.Should().Equal(AppLifecycleState.Inactive, AppLifecycleState.Hidden);
    }

    [Theory]
    [InlineData(AppLifecycleState.Resumed, AppLifecycleState.Paused,
        new[] { AppLifecycleState.Inactive, AppLifecycleState.Hidden, AppLifecycleState.Paused })]
    [InlineData(AppLifecycleState.Paused, AppLifecycleState.Resumed,
        new[] { AppLifecycleState.Hidden, AppLifecycleState.Inactive, AppLifecycleState.Resumed })]
    [InlineData(AppLifecycleState.Paused, AppLifecycleState.Detached, new[] { AppLifecycleState.Detached })]
    [InlineData(AppLifecycleState.Detached, AppLifecycleState.Resumed, new[] { AppLifecycleState.Resumed })]
    [InlineData(AppLifecycleState.Inactive, AppLifecycleState.Inactive, new AppLifecycleState[0])]
    public void TheWalk_BetweenTwoStates(AppLifecycleState from, AppLifecycleState to, AppLifecycleState[] steps) =>
        AppLifecycleRelay.StepsBetween(from, to).Should().Equal(steps);
}
