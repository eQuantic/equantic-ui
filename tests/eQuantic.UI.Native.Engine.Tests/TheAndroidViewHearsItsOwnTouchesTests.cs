using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A touch reaches Photon from the view it landed on. Android measures an event from the corner of who hears it: the
/// view, which the host draws from, or the activity's window, which starts at the top of the screen. Below Android 15
/// the two are a status bar apart, and every touch of an app landed that much lower than the finger (#3304). The shell
/// builds for Android alone, so what a suite can read on any machine is its source.
/// </summary>
public partial class TheAndroidViewHearsItsOwnTouchesTests
{
    /// <summary>The methods Android hands an event to, each measured from its receiver's corner.</summary>
    [GeneratedRegex(@"override\s+bool\s+(OnTouchEvent|DispatchTouchEvent|OnGenericMotionEvent|DispatchGenericMotionEvent)\(")]
    private static partial Regex HearsAnEvent();

    [GeneratedRegex(@"\bclass\s+\w+[^{]*:\s*(?:\w+\.)*Activity\b")]
    private static partial Regex IsAnActivity();

    [Fact]
    public void NoActivityHearsATouch_AndTheViewDoes()
    {
        var files = Directory.EnumerateFiles(Shell(), "*.cs").Select(path => (Name: Path.GetFileName(path), Code: File.ReadAllText(path))).ToArray();
        var activities = files.Where(file => IsAnActivity().IsMatch(file.Code)).ToArray();

        activities.Select(file => file.Name).Should().Contain("PhotonActivity.cs", "the guard reads the activity, so it has to know it");
        activities.Where(file => HearsAnEvent().IsMatch(file.Code)).Select(file => file.Name).Should().BeEmpty(
            "an event an activity hears is measured from the window's corner; let the view hear it");
        files.Where(file => HearsAnEvent().IsMatch(file.Code)).Select(file => file.Name).Should().Contain("PhotonSurfaceView.cs");
    }

    /// <summary>
    /// Android hands a view its touch ahead of the letters its keyboard typed before it, which wait in the main thread's
    /// queue (#3374). So the activity puts a touch in that queue too, at the moment of the touch: posted without the
    /// moment, it would go behind the letters typed after it.
    /// </summary>
    [Fact]
    public void ATouchTakesItsTurnAmongTheLetters()
    {
        var activity = File.ReadAllText(Path.Combine(Shell(), "PhotonActivity.cs"));

        activity.Should().Contain("_view.Touched = Heard;", "a touch the host is told of at once goes past what was typed before it");
        activity.Should().Contain("if (!Lingers) SyncKeyboard();", "a keyboard started over in the middle of a word loses a letter");
        activity.Should().MatchRegex(@"_turn = Math\.Max\(_turn, e\.EventTime\);[\s\S]*?_queue\.PostAtTime\([\s\S]*?\}, _turn\);");
    }

    private static string Shell()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !Directory.Exists(Path.Combine(here.FullName, "src", "eQuantic.UI.Native.Shell.Android")))
            here = here.Parent;
        here.Should().NotBeNull("the guard reads the shell's source, so it has to find the tree");
        return Path.Combine(here!.FullName, "src", "eQuantic.UI.Native.Shell.Android");
    }
}
