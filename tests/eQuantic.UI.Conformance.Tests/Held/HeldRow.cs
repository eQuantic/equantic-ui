namespace eQuantic.UI.Conformance.Tests.Held;

/// <summary>A value a page's prefetch puts in a field whose type says nothing of it, and what the page asks of it.</summary>
/// <param name="Name">The field, after its underscore, and what each line of it opens with.</param>
/// <param name="Value">The value, in C#.</param>
/// <param name="Type">Its type, in C#, which it is tested for and compared as. Null where the page's code names it nowhere but
/// where the value is put.</param>
/// <param name="Reads">What the page reads of it, in C#, where <c>@x</c> is the field.</param>
internal sealed record HeldRow(string Name, string Value, string? Type = null, params string[] Reads)
{
    /// <summary>What the field is declared as.</summary>
    public string Held { get; init; } = "object";

    /// <summary>Whether its text is asked for. A JSON node's is its JSON, which the browser's copy does not write (#3399).</summary>
    public bool Prints { get; init; } = true;

    /// <summary>The lines the page writes of it: a name, and the C# that answers.</summary>
    public IEnumerable<(string Name, string Code)> Lines =>
        (Prints ? [("text", "$\"{@x}\""), ("toString", "@x.ToString()")] : Array.Empty<(string, string)>())
        .Concat(Type is null ? [] : [("is", $"\"\" + (@x is {Type})"), ("equal", $"\"\" + Equals(@x, (object)({Value}))")])
        .Concat(Reads.Select((read, at) => ($"read{at}", $"\"\" + ({read})")))
        .Select(line => ($"{Name}.{line.Item1}", line.Item2.Replace("@x", $"_{Name}!")));
}
