using eQuantic.UI.Codegen;

namespace eQuantic.UI.Build;

/// <summary>
/// A partial Info.plist, the way an iPhone's app takes what the SDK writes: Apple's packaging owns the whole file and
/// merges this one into it.
/// </summary>
internal static class PartialManifest
{
    /// <summary>
    /// Leaves <paramref name="document"/> at <paramref name="path"/>, and returns whether there is one.
    /// <para>
    /// It is written only when what it says CHANGED: Apple's packaging rewrites the app's manifest whenever
    /// this file is newer, so a file touched on every build would cost every build that work.
    /// </para>
    /// <para>
    /// And with nothing declared, a file an earlier build left is EMPTIED. Left as it was, it would go on asking
    /// for a permission, or answering a scheme, the app has since stopped declaring. Removed, it is no longer
    /// newer than anything: the packaging finds its work up to date, and the app built before keeps what the
    /// file said (#878). An app that never declared anything has no file.
    /// </para>
    /// </summary>
    internal static bool Save(string path, string? document)
    {
        var left = File.Exists(path) ? File.ReadAllText(path) : null;
        var written = document ?? (left is null ? null : PropertyListWriter.Document(static _ => { }));
        if (written != left)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, written);
        }

        return document is not null;
    }
}
