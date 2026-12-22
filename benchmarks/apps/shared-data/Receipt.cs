namespace BenchBoard.Data;

/// <summary>What the server answers a valid submit with: the reference the confirmation shows.</summary>
public sealed record Receipt(string Reference)
{
    /// <summary>
    /// The reference of an entry: a 32-bit FNV-1a of its fields, so the same entry gets the same
    /// reference from all three implementations, which is what the harness compares.
    /// </summary>
    public static Receipt Of(FormEntry entry)
    {
        var text = $"{entry.Name}|{entry.Email}|{entry.Age}|{entry.City}|{entry.Country}|{entry.Company}|{entry.Message}";
        var hash = 2166136261u;
        foreach (var c in text)
        {
            hash = (hash ^ c) * 16777619u;
        }

        return new Receipt($"BB-{hash:X8}");
    }
}
