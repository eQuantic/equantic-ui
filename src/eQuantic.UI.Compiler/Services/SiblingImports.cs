using System.Text.RegularExpressions;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The modules of the build a written module imports or re-exports, read from its own text: <c>./Order</c> in an
/// <c>import</c> or an <c>export … from</c> statement. It is what the bundler will ask for, whichever emitter wrote the
/// statement, and every reader of a module's edges asks here: the walk from the roots (<see cref="AppModules"/>), the strings
/// a page ships (<see cref="PageStrings"/>), the referenced types a module means (<see cref="ReferencedNames"/>) and the
/// order the modules are evaluated in (<see cref="ModuleFiles"/>).
/// </summary>
internal static class SiblingImports
{
    private static readonly Regex Statement = new(
        """^(?<statement>\s*(?:import|export)\b[^;'"]*?\bfrom\s*["']\./)(?<module>[^"']+)(?=["'])""",
        RegexOptions.Multiline | RegexOptions.CultureInvariant);

    /// <summary>The modules <paramref name="typeScript"/> imports or re-exports, by name, one for each statement and in
    /// their order.</summary>
    public static IEnumerable<string> Of(string typeScript) =>
        Statement.Matches(typeScript).Select(import => import.Groups["module"].Value);

    /// <summary><paramref name="typeScript"/> with each of its statements taking from the module
    /// <paramref name="module"/> answers for the one it names.</summary>
    public static string Rewritten(string typeScript, Func<string, string> module) =>
        Statement.Replace(typeScript, import => import.Groups["statement"].Value + module(import.Groups["module"].Value));
}
