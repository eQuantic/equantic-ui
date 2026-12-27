namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The references file the SDK writes for an app, as every fixture of this project hands it to a session.
/// <para>
/// It is the list the test host was started with, which holds .NET and every assembly this project references, the
/// component library among them. What is LOADED is not that list: the CLR loads an assembly when a type of it is first
/// used, so a list read from there held the component library only when another test had reached it before (#2717).
/// The host names <c>System.Private.CoreLib</c> twice and the SDK's file names nothing twice, so it is written once: the
/// Photon renderer reads the file by assembly name.
/// </para>
/// </summary>
internal static class AppReferences
{
    /// <summary>Writes the file into <paramref name="directory"/> and answers its path.</summary>
    public static string WriteTo(string directory)
    {
        var file = Path.Combine(directory, "equantic.refs.txt");
        var trusted = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        File.WriteAllLines(file, trusted.DistinctBy(Path.GetFileName));
        return file;
    }
}
