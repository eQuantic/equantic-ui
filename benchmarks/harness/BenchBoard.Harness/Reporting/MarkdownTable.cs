using System.Text;

namespace BenchBoard.Harness.Reporting;

/// <summary>A Markdown table, written one row at a time.</summary>
public sealed class MarkdownTable(params string[] header)
{
    private readonly List<string[]> _rows = [];

    public MarkdownTable Row(params string[] cells)
    {
        _rows.Add(cells);
        return this;
    }

    public override string ToString()
    {
        var table = new StringBuilder();
        table.Append("| ").AppendJoin(" | ", header).AppendLine(" |");
        table.Append("|").Append(string.Concat(header.Select(_ => "---|"))).AppendLine();
        foreach (var row in _rows) table.Append("| ").AppendJoin(" | ", row).AppendLine(" |");
        return table.ToString();
    }
}
