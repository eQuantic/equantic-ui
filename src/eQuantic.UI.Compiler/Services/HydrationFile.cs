using eQuantic.UI.Codegen;
using eQuantic.UI.Compiler.CodeGen;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// What each written component carries that no assembly says (#2958), which eqc writes beside the bundle as
/// <c>hydration.json</c> and the server joins to the manifest of the component's own assembly. A project's source generator
/// reads its own compilation, where a base of another project is an assembly whose private members it cannot see, and a
/// plain class library runs no generator at all. eqc holds the source of both, and describes what they load as it writes
/// the twins that adopt it, so the two sides of the wire are said once.
/// <para>
/// A component read here with nothing that crosses is listed with nothing, so the server can tell it from one the build
/// never read.
/// </para>
/// </summary>
internal static class HydrationFile
{
    /// <summary>The file's name in the bundle's folder.</summary>
    public const string FileName = "hydration.json";

    /// <summary>The file's text. A component is named by its assembly and its type, since two assemblies may declare one name.</summary>
    public static string Write(IEnumerable<DescribedComponent> described) => JsonWriter.Document(json =>
        json.Object("components", components =>
        {
            foreach (var component in described.OrderBy(one => one.Assembly, StringComparer.Ordinal).ThenBy(one => one.Name, StringComparer.Ordinal))
                components.Object($"{component.Assembly}:{component.Name}", types =>
                {
                    foreach (var type in component.Members.GroupBy(member => member.DeclaringType, StringComparer.Ordinal))
                        types.Object(type.Key, members =>
                        {
                            foreach (var member in type)
                                members.Object(member.Member, entry =>
                                {
                                    entry.String("kind", member.Kind);
                                    if (member.Projection is { } projection) entry.String("projection", projection);
                                });
                        });
                });
        }));
}
