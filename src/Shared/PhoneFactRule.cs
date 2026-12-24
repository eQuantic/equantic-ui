namespace eQuantic.UI;

/// <summary>
/// Which of the facts an app states on <c>builder.Bundle</c> an iPhone's manifest leaves out.
/// <para>
/// Two places have to agree and cannot reference each other: the generator, which names the line that states one
/// in an iPhone's build (<c>EQ3009</c>), and <c>eqicon</c>, which writes the manifest without it (#878). A key one
/// of them forgot would be a fact dropped without a word, or a warning about a fact that is in the app.
/// </para>
/// </summary>
internal static class PhoneFactRule
{
    /// <summary>
    /// Whether <paramref name="key"/> is one only a Mac reads: what <c>builder.Bundle</c> writes for
    /// <c>MinimumSystemVersion</c>, <c>Agent</c> and <c>Category</c>.
    /// </summary>
    internal static bool OnlyAMacReads(string key) =>
        key is "LSMinimumSystemVersion" or "LSUIElement" or "LSApplicationCategoryType";

    /// <summary>
    /// The project's property a phone's build takes <paramref name="key"/> from, or null for a key it takes
    /// from none. The app is compiled for that minimum, signed under that identifier and launched by that
    /// file's name before the manifest is merged, so another value in it would describe an app that was not
    /// built.
    /// </summary>
    internal static string? SettledByTheProject(string key) => key switch
    {
        "CFBundleIdentifier" => "ApplicationId",
        "MinimumOSVersion" => "SupportedOSPlatformVersion",
        "CFBundleExecutable" => "AssemblyName",
        _ => null,
    };
}
