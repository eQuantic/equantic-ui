namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A fact that drives the SYSTEM's pointer on a Windows machine: it moves the real cursor and presses the real button,
/// as a person's mouse would. It skips, saying so, unless the machine is Windows and <c>EQ_DRIVE_THE_POINTER=1</c> says
/// the run may take the pointer, so a suite run never moves the cursor of someone working at the machine.
/// </summary>
public sealed class PointerDrivenWindowsFactAttribute : FactAttribute
{
    public PointerDrivenWindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
            Skip = "Requires Windows.";
        else if (Environment.GetEnvironmentVariable("EQ_DRIVE_THE_POINTER") != "1")
            Skip = "Moves the system's cursor: run with EQ_DRIVE_THE_POINTER=1.";
    }
}
