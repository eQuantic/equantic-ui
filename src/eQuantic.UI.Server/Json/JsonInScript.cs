namespace eQuantic.UI.Server.Json;

/// <summary>
/// JSON written into a script, where the browser reads it as an object literal and not as JSON. The two differ in one name: a literal's
/// <c>"__proto__": value</c> sets what the object derives from and adds no member, so JSON that holds one lost it in the page that is
/// loaded and kept it in the one a navigation brings, which is parsed (#3331). In brackets it is a member as any other.
/// </summary>
internal static class JsonInScript
{
    // No text holds this: a quote inside one is escaped, and a colon follows nothing but a name.
    private const string Name = "\"__proto__\":";

    public static string Of(string json) => json.Replace(Name, "[\"__proto__\"]:", StringComparison.Ordinal);
}
