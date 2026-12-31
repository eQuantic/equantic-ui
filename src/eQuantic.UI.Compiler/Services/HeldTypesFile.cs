using eQuantic.UI.Codegen;
using eQuantic.UI.Compiler.CodeGen;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// <c>held-types.json</c>, which eqc writes beside the bundle and the server reads (#3165): for each component whose state, or whose
/// Server Actions' answers, hold a value as an <c>object</c>, by its assembly and its type, the types its module says how to build
/// there (<see cref="HeldTypes"/>). The server writes no other name, so what an app's types are called is never sent to a page that
/// does not hold them.
/// </summary>
internal static class HeldTypesFile
{
    /// <summary>The file's name in the bundle's folder.</summary>
    public const string FileName = "held-types.json";

    /// <summary>The file's text, in the order of the names, so a build writes it as the last one did when nothing in it changed.</summary>
    public static string Write(IEnumerable<HeldTypeNames> components) => JsonWriter.Document(json =>
    {
        foreach (var assembly in components.GroupBy(component => component.Assembly).OrderBy(assembly => assembly.Key, StringComparer.Ordinal))
            json.Object(assembly.Key, types =>
            {
                // Two pages may close one generic component over the same type, and each says how to build it.
                foreach (var component in assembly.GroupBy(component => component.Component).OrderBy(component => component.Key, StringComparer.Ordinal))
                    types.Strings(component.Key, component.SelectMany(one => one.Names).Distinct().Order(StringComparer.Ordinal));
            });
    });
}
