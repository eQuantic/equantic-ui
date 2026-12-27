using System.Diagnostics;

namespace Instruments;

/// <summary>The repository an instrument runs in.</summary>
public static class Repository
{
    /// <summary>The repository's root: the nearest folder at or above <paramref name="start"/> that holds
    /// Directory.Build.props.</summary>
    public static string Root(string start)
    {
        var root = start;
        while (!File.Exists(Path.Combine(root, "Directory.Build.props")))
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("run it inside the repository");
        return root;
    }

    /// <summary>A path from the root, with forward slashes.</summary>
    public static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');

    /// <summary>Whether a path lies in a build's output, under a bin or an obj folder.</summary>
    public static bool InBuildOutput(string root, string path) =>
        Path.GetRelativePath(root, path).Split(Path.DirectorySeparatorChar).Any(segment => segment is "bin" or "obj");

    /// <summary>The commit checked out, abbreviated, or null when git cannot say.</summary>
    public static string? Commit(string root)
    {
        try
        {
            var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var argument in new[] { "-C", root, "rev-parse", "--short=9", "HEAD" }) start.ArgumentList.Add(argument);
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEnd().Trim();
            process.StandardError.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0 && output.Length > 0 ? output : null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}
