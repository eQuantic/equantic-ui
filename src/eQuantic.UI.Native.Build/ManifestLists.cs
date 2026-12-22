using System.Xml;
using System.Xml.Linq;
using eQuantic.UI.Codegen;

namespace eQuantic.UI.Build;

/// <summary>
/// The lists of an iPhone's manifest that two sides fill: what the app declares in C#, and what its own Info.plist or a
/// package's partial manifest holds (#2658).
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
    /// <summary>The lists that are joined, each with what tells the entries the app lacks from the ones it has.</summary>
    private static readonly Dictionary<string, Func<XElement, XElement, IEnumerable<XElement>>> Joined =
        new(StringComparer.Ordinal)
        {
            ["CFBundleURLTypes"] = TypesMissingFrom,
            ["LSApplicationQueriesSchemes"] = WordsMissingFrom,
            ["UIRequiredDeviceCapabilities"] = WordsMissingFrom,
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
        var lists = new List<(string Key, XElement[] Entries)>();
        foreach (var (key, declared) in declaredPaths.Where(File.Exists).SelectMany(path => Entries(Read(path))))
        {
            if (!Joined.TryGetValue(key, out var missingFrom)) continue;
            if (app.GetValueOrDefault(key) is not { Name.LocalName: "array" } held) continue;
            XElement[] missing = [.. missingFrom(held, declared)];
            if (missing.Length > 0) lists.Add((key, [.. held.Elements(), .. missing]));
        }

        return PartialManifest.Save(plistPath, lists.Count == 0 ? null : PropertyListWriter.Document(plist =>
        {
            foreach (var (key, entries) in lists) plist.Array(key, entries);
        }));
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
