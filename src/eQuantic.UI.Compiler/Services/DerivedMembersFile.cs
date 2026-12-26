using eQuantic.UI.Codegen;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// <c>derived-members.json</c>, which eqc writes beside the bundle and the server reads (#2357): each record's and struct's
/// twin the bundle was written from, by its assembly and its type, with the members it computes. A page's state, a Server
/// Action's result and a topic's payload leave those out where the browser rebuilds the value on its twin.
/// <para>
/// A twin that computes nothing is listed too, with nothing: the list says which types the browser rebuilds, and what such
/// a value holds is rebuilt with it. A type it does not name crosses whole, so a list that is missing, or older than the
/// app's assembly, costs bytes and never a member.
/// </para>
/// </summary>
internal static class DerivedMembersFile
{
    /// <summary>The file's name in the bundle's folder.</summary>
    public const string FileName = "derived-members.json";

    /// <summary>The file's text for <paramref name="twins"/>, in the order of their names, so a build writes it as the last
    /// one did when nothing in it changed.</summary>
    public static string Write(IEnumerable<TwinDerivation> twins) => JsonWriter.Document(json =>
    {
        foreach (var assembly in twins.GroupBy(twin => twin.Assembly).OrderBy(assembly => assembly.Key, StringComparer.Ordinal))
            json.Object(assembly.Key, types =>
            {
                foreach (var twin in assembly.OrderBy(twin => twin.Type, StringComparer.Ordinal))
                    types.Strings(twin.Type, twin.Derived.Order(StringComparer.Ordinal));
            });
    });
}
