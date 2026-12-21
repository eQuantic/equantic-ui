namespace eQuantic.UI.Design;

/// <summary>Whether every path a request names lies inside the roots a host gave the engine.</summary>
internal static class RequestPaths
{
    /// <summary>Why the request is refused, naming the parameter and the path, or null when every path is inside.</summary>
    public static string? Refusal(DesignParams parameters, IReadOnlyList<string> roots)
    {
        foreach (var (name, path) in Named(parameters))
        {
            if (string.IsNullOrEmpty(path)) continue;
            if (!roots.Any(root => Inside(root, path)))
                return $"'{name}' names {path}, which is outside the directories this engine may read";
        }
        return null;
    }

    private static IEnumerable<(string Name, string? Path)> Named(DesignParams parameters)
    {
        yield return ("projectDir", parameters.ProjectDir);
        yield return ("refsFile", parameters.RefsFile);
        yield return ("generatedDir", parameters.GeneratedDir);
        yield return ("runtimeModules", parameters.RuntimeModules);
        yield return ("path", parameters.Path);
        // An origin and a target name their file before the first '|': path|line:character|line:character.
        yield return ("origin", FileOf(parameters.Origin));
        yield return ("target", FileOf(parameters.Target));
        foreach (var buffer in parameters.Buffers ?? []) yield return ("buffers", buffer.Path);
    }

    private static string? FileOf(string? origin) =>
        origin is null ? null : origin.Split('|')[0];

    private static bool Inside(string root, string path)
    {
        var relative = Path.GetRelativePath(Path.GetFullPath(root), Path.GetFullPath(path));
        return relative == "."
               || (!Path.IsPathRooted(relative)
                   && relative != ".."
                   && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                   && !relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal));
    }
}
