using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// What a member is called on the wire: what its twin is called (<see cref="TwinName.Of"/>), the one rule the server and
/// eqc share, whatever .NET calls it in JSON (#2988). The policy of <c>System.Text.Json</c> lowers the run of capitals a
/// name starts with, and eqc the first alone, so <c>ID</c>, <c>SKU</c> and <c>URLPrice</c> crossed under names no twin
/// reads, and a member with a <c>[JsonPropertyName]</c> under the one an API of the app's gives it. The page the server
/// drew was right, and lost the member the moment the browser took over.
/// </summary>
internal sealed class MemberNames : JsonNamingPolicy
{
    public static readonly MemberNames Policy = new();

    private MemberNames() { }

    public override string ConvertName(string name) => TwinName.Of(name);

    /// <summary>
    /// Gives each member of <paramref name="type"/> its name, over what an attribute says of the app's own JSON. What
    /// <c>[JsonExtensionData]</c> marks is a member like any other here, a dictionary under its own name: its entries
    /// written among the members (#2990) could take the name of one, and the last of the two is what a browser reads.
    /// <para>
    /// A member and the one it overrides or hides are one of the twin's, the value's own, so the other does not cross. .NET
    /// writes both where an attribute gives them two names, and the hidden one alone where a <c>[JsonIgnore]</c> leaves out
    /// the member that hides it: the twin held the base's value in the member the app keeps off the wire.
    /// </para>
    /// </summary>
    public static void Give(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Object) return;
        var given = new HashSet<string>();
        foreach (var member in type.Properties.ToList())
        {
            if (member.AttributeProvider is not MemberInfo declared) continue;
            // Two interfaces that are no base of one another may each declare a name, which one member of the value answers.
            if (IsHidden(declared, type.Type) || !given.Add(declared.Name))
            {
                type.Properties.Remove(member);
                continue;
            }
            member.Name = Policy.ConvertName(declared.Name);
            if (!member.IsExtensionData) continue;
            member.IsExtensionData = false;
            member.CustomConverter = null;
        }
    }

    /// <summary>Whether a type nearer to <paramref name="type"/> than the one that declares <paramref name="member"/> has a
    /// member of its name that JSON could carry.</summary>
    private static bool IsHidden(MemberInfo member, Type type)
    {
        var declaring = member.DeclaringType!;
        return Chain(type).Any(at => at != declaring && declaring.IsAssignableFrom(at)
            && at.GetMember(member.Name, MemberTypes.Property | MemberTypes.Field, Own).Any(IsSeen));
    }

    /// <summary>The names of the properties and fields a value of <paramref name="type"/> has, a base's private ones included.</summary>
    public static IEnumerable<string> Of(Type type) =>
        Chain(type).SelectMany(at => at.GetMembers(Own)).Where(member => member is PropertyInfo or FieldInfo).Select(member => member.Name).Distinct();

    private const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static bool IsSeen(MemberInfo member) => member.IsDefined(typeof(JsonIncludeAttribute), inherit: false) || member switch
    {
        // An indexer is a property to reflection, and Item is what it calls one with no name of its own.
        PropertyInfo indexer when indexer.GetIndexParameters().Length > 0 => false,
        PropertyInfo property => property.GetAccessors().Length > 0,
        FieldInfo field => field.IsPublic,
        _ => false,
    };

    private static IEnumerable<Type> Chain(Type type)
    {
        if (type.IsInterface) return type.GetInterfaces().Prepend(type);
        var chain = new List<Type>();
        for (var at = type; at is not null; at = at.BaseType) chain.Add(at);
        return chain;
    }
}
