namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A fact that changes a setting of the WHOLE Windows session, as a person would in Settings: client-area animations, the
/// high contrast feature, light or dark. Every window of the session hears the change, and the test puts the setting back
/// as it found it. It skips, saying so, unless the machine is Windows and <c>EQ_DRIVE_THE_SETTINGS=1</c> says the run may
/// change them, so a suite run never turns a contrast theme on over the screen of someone working at the machine (#499).
/// </summary>
public sealed class SettingsDrivenWindowsFactAttribute : FactAttribute
{
    public SettingsDrivenWindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
            Skip = "Requires Windows.";
        else if (Environment.GetEnvironmentVariable("EQ_DRIVE_THE_SETTINGS") != "1")
            Skip = "Changes the session's animation, contrast and mode settings: run with EQ_DRIVE_THE_SETTINGS=1.";
    }
}
