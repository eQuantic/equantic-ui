namespace eQuantic.UI.Build;

/// <summary>
/// A partial Info.plist, the way an iPhone's app takes what the SDK writes: Apple's packaging owns the whole file and
/// merges this one into it.
/// </summary>
internal static class PartialManifest
{
    /// <summary>
    /// Leaves <paramref name="document"/> at <paramref name="path"/>, or no file when there is none, and returns
    /// whether there is one.
    /// <para>
    /// With nothing declared the file is REMOVED, not merely left unwritten: the SDK merges it
    /// whenever it exists, so one left by an earlier build would go on asking for a permission, or
    /// answering a scheme, the app has since stopped declaring. And it is written only when what it
    /// says CHANGED: Apple's packaging rewrites the app's manifest whenever this file is newer, so
    /// a file touched on every build would cost every build that work.
    /// </para>
    /// </summary>
    internal static bool Save(string path, string? document)
    {
        if (document is null)
        {
            // Asked of the file: Delete answers a missing DIRECTORY with an exception, and a
            // first build has not made it yet.
            if (File.Exists(path)) File.Delete(path);
            return false;
        }

        if (File.Exists(path) && File.ReadAllText(path) == document) return true;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, document);
        return true;
    }
}
