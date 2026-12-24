using eQuantic.UI.Codegen;

namespace eQuantic.UI.Build;

/// <summary>
/// The facts an app stated about itself on <c>builder.Bundle</c>, as an iPhone reads them (#878): a partial Info.plist of
/// its own, beside the one <see cref="CapabilityManifest"/> writes.
/// <para>
/// Two files, because Apple's packaging merges manifests in order and the last one wins a key two of them hold, whole. A
/// fact the app states by name has to win, over the name and the version the packaging writes by itself, so this one is
/// merged last. A LIST merged last would replace the one the app or a package it uses already has, and a sign-in's own
/// URL scheme with it, so the schemes stay in the other file, which is merged before.
/// </para>
/// </summary>
public static class PhoneFactManifest
{
    /// <summary>
    /// Writes the facts <paramref name="assemblyPath"/> states to <paramref name="plistPath"/>, and returns whether there
    /// was one to write. The ones <see cref="PhoneFactRule"/> names stay out, and the generator has named the line that
    /// states one. So does a text stated under a key the app's schemes fill, as in the Mac's Info.plist.
    /// </summary>
    public static bool Write(string assemblyPath, string plistPath)
    {
        var declared = BundleManifest.Read(assemblyPath);
        var answers = BundleManifest.Schemes(declared).Length > 0;
        var asks = answers || OpenedSchemes.Read(assemblyPath).Any();
        var facts = declared.Where(fact => fact.Kind != BundleManifest.ValueKind.UrlScheme
            && !PhoneFactRule.OnlyAMacReads(fact.Key)
            && PhoneFactRule.SettledByTheProject(fact.Key) is null
            && !(answers && fact.Key == "CFBundleURLTypes")
            && !(asks && fact.Key == "LSApplicationQueriesSchemes")).ToArray();

        return PartialManifest.Save(plistPath, facts.Length == 0 ? null : PropertyListWriter.Document(plist =>
        {
            foreach (var fact in facts)
            {
                if (fact.Kind == BundleManifest.ValueKind.Flag) plist.Bool(fact.Key, fact.Value == "true");
                else plist.String(fact.Key, fact.Value);
            }
        }));
    }
}
