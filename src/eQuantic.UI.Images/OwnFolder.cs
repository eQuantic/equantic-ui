namespace eQuantic.UI.Images;

/// <summary>
/// The folder an app's optimized images are cached in when it names none: one of the app's own under the system's temporary
/// folder, which a published app may write to where its own folder may not. On Linux every user of the machine shares that
/// folder, so this one is named after the user the app runs as, and nobody else may read it or write to it: the copies in it
/// are served as the app's own pictures.
/// </summary>
internal static class OwnFolder
{
    private const UnixFileMode Mine = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    /// <summary>
    /// The folder of <paramref name="app"/> under <paramref name="temporary"/>, made if it is not there. Where one of that name
    /// is somebody else's, or open to others, it is a new one no other user can open. Null when the machine lets the app
    /// make neither, and then nothing is cached.
    /// </summary>
    public static string? Of(string app, string? temporary = null)
    {
        var root = Path.Combine(temporary ?? Path.GetTempPath(), $"equantic-images-{Name(Environment.UserName)}");
        try
        {
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(root);
            else Directory.CreateDirectory(root, Mine);
            // Making the app's folder inside is what proves the root is this user's: a root closed to everyone but another
            // user refuses it, and one open to others is told by its mode.
            if (IsMineAlone(root)) return Directory.CreateDirectory(Path.Combine(root, Name(app))).FullName;
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
        }

        if (temporary is not null) return null;
        try
        {
            return Directory.CreateTempSubdirectory("equantic-images-").FullName;
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static bool IsMineAlone(string folder) =>
        OperatingSystem.IsWindows()
        || (new DirectoryInfo(folder).LinkTarget is null && (File.GetUnixFileMode(folder) & ~Mine) == UnixFileMode.None);

    private static string Name(string said)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var name = new string(said.Select(c => invalid.Contains(c) ? '-' : c).ToArray()).Trim('.', ' ');
        return name.Length > 0 ? name : "app";
    }
}
