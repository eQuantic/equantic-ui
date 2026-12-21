namespace eQuantic.UI.Design;

/// <summary>
/// Which paths a session may read: inside the roots its host named, or any path when the host allowed it. A session
/// asks before every read a request leads to, at the top of the method that takes the path, so the refusal stands
/// between the request and the file system whichever host calls the session.
/// </summary>
internal sealed class PathAccess
{
    private readonly string[]? _roots;

    /// <exception cref="InvalidOperationException">The options give neither roots nor <c>AllowAnyPath</c>.</exception>
    public PathAccess(DesignEngineOptions options)
    {
        // Which paths a request may name is the host's decision, made once, and never a default: a session inside a
        // server that forgot it would read any file its callers name.
        if (!options.AllowAnyPath && options.Roots.Count == 0)
            throw new InvalidOperationException(
                "The design engine was given no roots: name the directories a request may read in " +
                "DesignEngineOptions.Roots, or set DesignEngineOptions.AllowAnyPath for a host whose caller is the " +
                "machine's own user.");
        _roots = options.AllowAnyPath ? null : options.Roots.Select(Path.GetFullPath).ToArray();
    }

    /// <summary>Whether <paramref name="path"/> may be read. A path that is not given is never read, so it passes.</summary>
    public bool Allows(string? path) =>
        string.IsNullOrEmpty(path) || _roots is null || _roots.Any(root => Inside(root, Path.GetFullPath(path)));

    /// <summary>The refusal of <paramref name="path"/>, naming the parameter it came in.</summary>
    public static InvalidOperationException Refusal(string name, string? path) =>
        new($"'{name}' names {path}, which is outside the directories this engine may read");

    /// <summary>The file an origin or a target names, before its first '|': path|line:character|line:character.</summary>
    public static string? FileOf(string? origin) => origin?.Split('|')[0];

    private static bool Inside(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        return relative == "."
               || (!Path.IsPathRooted(relative)
                   && relative != ".."
                   && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                   && !relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal));
    }
}
