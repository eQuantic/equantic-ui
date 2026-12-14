namespace eQuantic.UI.Native.Shell.Apple;

/// <summary>
/// Where UIKit says a scene is, by the raw values of its own <c>UISceneActivationState</c>: the shell casts the
/// scene's state to this, so what decides the app's lifecycle can be read, and tested, away from UIKit (#1566).
/// </summary>
public enum AppleSceneActivation
{
    /// <summary>Not yet attached to a screen: nothing is known of where the app is.</summary>
    Unattached = -1,

    /// <summary>In front and receiving events.</summary>
    ForegroundActive = 0,

    /// <summary>In view without the focus: a call, a system alert, the app switcher.</summary>
    ForegroundInactive = 1,

    /// <summary>Out of view.</summary>
    Background = 2,
}
