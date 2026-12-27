using System.Reflection;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// A member whose <c>[JsonIgnore(Condition = …)]</c> leaves out a null or a default is written all the same (#2922). The
/// browser gives what arrived to an object its own constructor made, where a member that is not there says nothing: a
/// <c>Text</c> the prefetch set to null kept the text the constructor gave it, and a count set to 0 its first value.
/// </summary>
internal static class ConditionalMembers
{
    /// <summary>Has each of them written whatever it holds.</summary>
    public static void Write(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Object) return;
        foreach (var member in type.Properties)
            if (member.AttributeProvider?.GetCustomAttributes(typeof(JsonIgnoreAttribute), inherit: true) is [JsonIgnoreAttribute
                { Condition: JsonIgnoreCondition.WhenWritingNull or JsonIgnoreCondition.WhenWritingDefault }])
                member.ShouldSerialize = static (_, _) => true;
    }
}
