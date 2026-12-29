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
    public bool Allows(string? path)
    {
        if (string.IsNullOrEmpty(path) || _roots is null) return true;
        // Refused by its spelling alone: making a network path absolute can ask that network's server for it.
        if (!AllowsReference(path)) return false;
        return _roots.Any(root => Inside(root, Path.GetFullPath(path)));
    }

    /// <summary>Whether an assembly a reference list names may be read. Any on this machine may, since a package's live in
    /// NuGet's cache, outside every root, and one on the network only from a server a root of the host's is on.</summary>
    public bool AllowsReference(string path) =>
        _roots is null || !OperatingSystem.IsWindows() || ServerOf(path) is not { } server
        || _roots.Any(root => string.Equals(ServerOf(root), server, StringComparison.OrdinalIgnoreCase));

    /// <summary>The server Windows asks for <paramref name="path"/>, or null for a path of this machine's own drives. A
    /// device path that names no server answers its prefix, so it matches a root written the same way and no other.</summary>
    internal static string? ServerOf(string path)
    {
        // Two separators first, either way they are written, or the other prefix .NET reads as a device's.
        var twoSeparators = path.Length > 1 && path[0] is '\\' or '/' && path[1] is '\\' or '/';
        if (!twoSeparators && !path.StartsWith(@"\??\", StringComparison.Ordinal)) return null;
        return path.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries) switch
        {
            ["?" or "??" or ".", var share, var server, ..] when share.Equals("UNC", StringComparison.OrdinalIgnoreCase) => server,
            [var first, ..] => first,
            _ => "",
        };
    }

    /// <summary>Refuses a request that names a path outside the roots in any field the protocol reads as one, before an
    /// operation sees it: an operation a host adds is handed no path it would have to check.</summary>
    public void Require(DesignParams parameters)
    {
        foreach (var (name, path) in new[]
                 {
                     ("projectDir", parameters.ProjectDir), ("refsFile", parameters.RefsFile),
                     ("generatedDir", parameters.GeneratedDir), ("runtimeModules", parameters.RuntimeModules),
                     ("path", parameters.Path), ("origin", FileOf(parameters.Origin)), ("target", FileOf(parameters.Target)),
                 })
            if (!Allows(path)) throw Refusal(name, path);

        foreach (var buffer in parameters.Buffers ?? [])
            if (!Allows(buffer.Path)) throw Refusal("buffers", buffer.Path);
    }

    /// <summary>The refusal of <paramref name="path"/>, naming the parameter it came in.</summary>
    public static InvalidOperationException Refusal(string name, string? path) =>
        new($"'{name}' names {path}, which is outside the directories this engine may read");

    /// <summary>The file an origin or a target names, before its first '|': path|line:character|line:character.</summary>
    public static string? FileOf(string? origin) => origin?.Split('|')[0];

    internal static bool Inside(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        return relative == "."
               || (!Path.IsPathRooted(relative)
                   && relative != ".."
                   && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                   && !relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal));
    }
}
