namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A fact that needs a PERSON at a Windows machine: a prompt only they can answer, Windows Hello's face, finger or PIN,
/// or one the system draws on their screen. It skips, saying so, unless the machine is Windows and
/// <c>EQ_PERSON_PRESENT=1</c> says someone is there, so CI and an unattended run never wait on a prompt nobody sees,
/// and a suite run never draws one on the screen of someone who did not ask for it.
/// </summary>
public sealed class PersonAtWindowsFactAttribute : FactAttribute
{
    public PersonAtWindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
            Skip = "Requires Windows.";
        else if (Environment.GetEnvironmentVariable("EQ_PERSON_PRESENT") != "1")
            Skip = "Requires a person to answer a Windows prompt: run with EQ_PERSON_PRESENT=1.";
    }
}
