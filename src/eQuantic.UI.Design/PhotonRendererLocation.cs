namespace eQuantic.UI.Design;

/// <summary>Where the engine looks for the Photon renderer, <c>eqphoton.dll</c>, which it starts from disk.</summary>
internal static class PhotonRendererLocation
{
    /// <summary>
    /// The host's option, else <c>eqphoton/eqphoton.dll</c> beside the engine's assembly, which is where the package
    /// puts it in a consuming app's output, else <c>eqphoton.dll</c> beside it, which is where the stdio host and the
    /// tests have it.
    /// </summary>
    /// <param name="option">What the host named, or null.</param>
    /// <param name="assemblyLocation">The engine's assembly on disk, empty when it is bundled into a single-file app.</param>
    /// <param name="appDirectory">The app's directory, read only when the assembly has no location of its own: otherwise,
    /// inside a server, it is the server's directory and not the engine's.</param>
    public static string Find(string? option, string? assemblyLocation, string appDirectory)
    {
        if (!string.IsNullOrEmpty(option)) return option;

        var beside = string.IsNullOrEmpty(assemblyLocation) ? appDirectory : Path.GetDirectoryName(assemblyLocation)!;
        var packaged = Path.Combine(beside, "eqphoton", "eqphoton.dll");
        return File.Exists(packaged) ? packaged : Path.Combine(beside, "eqphoton.dll");
    }
}
