namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The entry point of this assembly when a case starts it as a program, to open a REAL Mac window, or to deliver a key
/// press to the shell's view, on the process's main thread, the only one AppKit does either on. Each program has its flag;
/// started with none of them, it does nothing. The test SDK's generated entry point is off for it (<c>GenerateProgramFile</c>).
/// </summary>
public static class MacWindowPrograms
{
    public static int Main(string[] args)
    {
        if (!OperatingSystem.IsMacOS()) return 0;
        return args switch
        {
            [MacLifecycleWindowHost.Flag, ..] => MacLifecycleWindowHost.Run(args),
            [MacSettingsWindowHost.Flag, ..] => MacSettingsWindowHost.Run(args),
            [MacKeyPressHost.Flag, .. var press] => MacKeyPressHost.Run(press),
            [MacCodeKeyPressHost.Flag, .. var press] => MacCodeKeyPressHost.Run(press),
            [MacClassesHost.Flag] => MacClassesHost.Run(),
            _ => 0,
        };
    }
}
