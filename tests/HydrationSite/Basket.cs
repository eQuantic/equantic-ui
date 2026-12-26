namespace HydrationSite;

/// <summary>What a person buys, with a count of its own no property shows.</summary>
public sealed class Basket
{
    private readonly List<string> _lines = [];
    private int _added;

    public string Owner { get; set; } = "";
    public IReadOnlyList<string> Lines => _lines;

    public void Add(string line)
    {
        _lines.Add(line);
        _added++;
    }

    public string Said() => $"{Owner} has {_lines.Count}, {_added} added here.";
}
