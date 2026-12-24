using System.Xml;
using System.Xml.Linq;
using eQuantic.UI.Codegen;

namespace eQuantic.UI.Build;

/// <summary>
/// The lists of an iPhone's manifest that two sides fill: what the app declares in C#, and what Apple's packaging
/// compiled from the app's own Info.plist and any package's partial manifest (#2658).
/// <para>
/// Apple's packaging merges manifests in order, and a list two of them hold is taken whole from the last one, so no
/// order keeps both: an app with a sign-in's scheme in its Info.plist lost the one it declared with
/// <c>builder.Bundle.UrlScheme</c>, and a link to it opened nothing. So the two are put together here, and the result is
/// merged after both.
/// </para>
/// <para>
/// Only the lists where every entry stands by itself are joined. The orientations are not: an app that lists the
/// landscape ones says it does not turn to portrait, so its list replaces the SDK's.
/// </para>
/// </summary>
public static class ManifestLists
{
    /// <summary>The lists that are joined, each with what makes one of the app's and the declared, or nothing where the
    /// app's lacks none.</summary>
    private static readonly Dictionary<string, Func<XElement, XElement, XElement?>> Joined =
        new(StringComparer.Ordinal)
        {
            ["CFBundleURLTypes"] = (held, declared) => Longer(held, TypesMissingFrom(held, declared)),
            ["LSApplicationQueriesSchemes"] = (held, declared) => Longer(held, WordsMissingFrom(held, declared)),
            ["UIRequiredDeviceCapabilities"] = (held, declared) =>
                held.Name.LocalName == "dict" ? Required(held, declared) : Longer(held, WordsMissingFrom(held, declared)),
        };

    /// <summary>
    /// Writes to <paramref name="plistPath"/> each list that the app's compiled manifest and a file of
    /// <paramref name="declaredPaths"/> both hold: the app's entries, then the declared ones it has not. Returns whether
    /// there was one to write. A list only one side holds reaches the app by itself, and so does one that lacks nothing.
    /// </summary>
    /// <param name="compiledPath">The manifest Apple's packaging compiled from the app's own files, as XML.</param>
    /// <param name="declaredPaths">The partial manifests the SDK hands over. One that is not there declares nothing.</param>
    /// <param name="plistPath">The partial manifest to write.</param>
    public static bool Write(string compiledPath, IEnumerable<string> declaredPaths, string plistPath)
    {
        var app = Entries(Read(compiledPath));
        var lists = new List<(string Key, XElement Value)>();
        foreach (var (key, declared) in declaredPaths.Where(File.Exists).SelectMany(path => Entries(Read(path))))
        {
            if (!Joined.TryGetValue(key, out var join) || app.GetValueOrDefault(key) is not { } held) continue;
            if (join(held, declared) is { } both) lists.Add((key, both));
        }

        return PartialManifest.Save(plistPath, lists.Count == 0 ? null : PropertyListWriter.Document(plist =>
        {
            foreach (var (key, value) in lists) plist.Copy(key, value);
        }));
    }

    /// <summary>The app's array and what it lacks after its own entries. A value that is no array is nobody's to join.</summary>
    private static XElement? Longer(XElement held, IEnumerable<XElement> lacking)
    {
        XElement[] missing = held.Name.LocalName == "array" ? [.. lacking] : [];
        return missing.Length == 0 ? null : new XElement("array", held.Elements(), missing);
    }

    /// <summary>
    /// What the device must have, in the other form Apple reads: a dictionary that says of each word whether the device must
    /// have it or must not. The declared ones are the app's words with <c>true</c>, a <c>false</c> of its own included,
    /// since nothing is drawn on a device without them.
    /// </summary>
    private static XElement? Required(XElement held, XElement declared)
    {
        var said = Entries(held);
        string[] lacking = [.. declared.Elements().Select(word => word.Value)
            .Where(word => said.GetValueOrDefault(word)?.Name.LocalName != "true")];
        if (lacking.Length == 0) return null;
        foreach (var word in lacking) said[word] = new XElement("true");
        return new XElement("dict", said.Select(entry => new[] { new XElement("key", entry.Key), entry.Value }));
    }

    /// <summary>The declared URL types, each without the schemes the app's already answer, and none left empty.</summary>
    private static IEnumerable<XElement> TypesMissingFrom(XElement held, XElement declared)
    {
        var answered = held.Elements().SelectMany(Schemes).Select(scheme => scheme.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var type in declared.Elements())
        {
            var left = new XElement(type);
            Schemes(left).Where(scheme => answered.Contains(scheme.Value)).Remove();
            if (Schemes(left).Any()) yield return left;
        }
    }

    /// <summary>The declared words the app's list does not hold. A scheme is the same one in any case of letter.</summary>
    private static IEnumerable<XElement> WordsMissingFrom(XElement held, XElement declared)
    {
        var words = held.Elements().Select(word => word.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return declared.Elements().Where(word => !words.Contains(word.Value));
    }

    private static IEnumerable<XElement> Schemes(XElement type) =>
        Entries(type).GetValueOrDefault("CFBundleURLSchemes")?.Elements() ?? [];

    /// <summary>The keys of a property list's dictionary, each with the element after it.</summary>
    private static Dictionary<string, XElement> Entries(XElement? dictionary) =>
        (dictionary?.Elements("key") ?? []).ToDictionary(
            key => key.Value, key => key.ElementsAfterSelf().First(), StringComparer.Ordinal);

    /// <summary>A property list's one dictionary. Its document type names a file on Apple's server, which is not read.</summary>
    private static XElement? Read(string path)
    {
        using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore });
        return XDocument.Load(reader, LoadOptions.PreserveWhitespace).Root?.Element("dict");
    }
}
