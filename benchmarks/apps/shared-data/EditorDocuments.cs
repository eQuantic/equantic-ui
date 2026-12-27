using System.Text;

namespace BenchBoard.Data;

/// <summary>
/// The files the three code editors open (benchmarks/editors/CONTRACT.md), from the seed: Python a person could have
/// written, the same bytes on every machine. Every line is made here, so a file is as long as its name says.
/// </summary>
public sealed class EditorDocuments(ulong seed)
{
    /// <summary>The names <c>?doc=</c> takes, in the order the report lists them.</summary>
    public static readonly string[] Names = ["1000", "20000", "100000", "long-line", "chinese"];

    /// <summary>How long the long line is: under the 10,000 characters where Monaco stops drawing a line as it ships.</summary>
    private const int LongLine = 9_900;

    private static readonly string[] Nouns =
        ["account", "batch", "cursor", "entry", "folder", "ledger", "order", "packet", "record", "session", "token", "window"];

    private static readonly string[] Verbs = ["apply", "collect", "decode", "flush", "merge", "parse", "resolve", "update"];

    private static readonly string[] ChineseNouns = ["账户", "批次", "订单", "记录", "会话", "窗口", "目录", "数据包"];

    private static readonly string[] ChineseVerbs = ["读取", "合并", "更新", "解析", "提交", "计算"];

    public EditorDocuments() : this(DataGenerator.DefaultSeed)
    {
    }

    /// <summary>The file of that name; an unknown one is an error, never another file.</summary>
    public string Of(string name) => name switch
    {
        "1000" => Python(1_000, Nouns, Verbs, "the"),
        "20000" => Python(20_000, Nouns, Verbs, "the"),
        "100000" => Python(100_000, Nouns, Verbs, "the"),
        "long-line" => WithALongLine(),
        "chinese" => Python(1_000, ChineseNouns, ChineseVerbs, "这个"),
        _ => throw new ArgumentException($"There is no document '{name}'. There are: {string.Join(", ", Names)}."),
    };

    private string Python(int count, string[] nouns, string[] verbs, string article)
    {
        var random = new SeededRandom(seed);
        var lines = new List<string>(count) { "from dataclasses import dataclass", "", "" };
        while (lines.Count < count)
        {
            Class(lines, random, nouns, verbs, article);
        }

        lines.RemoveRange(count, lines.Count - count);
        // What is typed goes to the middle line, which is blank: a new line there starts at the first column, so no
        // editor's own indenting is part of what is compared.
        lines[count / 2] = "";
        // The last line is one a jump can be seen to reach.
        lines[count - 1] = $"LAST_LINE = {count}";
        return string.Join('\n', lines);
    }

    private static void Class(List<string> lines, SeededRandom random, string[] nouns, string[] verbs, string article)
    {
        var noun = nouns[random.Next(nouns.Length)];
        var number = random.Next(9_000) + 1_000;
        lines.Add("@dataclass");
        lines.Add($"class {char.ToUpperInvariant(noun[0])}{noun[1..]}{number}:");
        lines.Add($"    \"\"\"Holds {article} {noun} and what it was last asked for.\"\"\"");
        lines.Add("");
        lines.Add($"    name: str = \"{noun}-{number}\"");
        lines.Add($"    limit: int = {random.Next(500)}");
        lines.Add("");
        for (var methods = 2 + random.Next(3); methods > 0; methods--)
        {
            Method(lines, random, nouns, verbs, article);
        }

        lines.Add("");
    }

    private static void Method(List<string> lines, SeededRandom random, string[] nouns, string[] verbs, string article)
    {
        var verb = verbs[random.Next(verbs.Length)];
        var noun = nouns[random.Next(nouns.Length)];
        lines.Add($"    def {verb}_{noun}_{random.Next(900) + 100}(self, items, scale={random.Next(90) + 10}):");
        lines.Add($"        # Keeps {article} {noun} that is under the limit, and counts the rest.");
        lines.Add($"        total = {random.Next(100)}");
        lines.Add("        for index, item in enumerate(items):");
        lines.Add($"            value = item.get(\"{noun}\", {random.Next(1_000)}) * scale");
        lines.Add("            if value > self.limit and index % 2 == 0:");
        lines.Add($"                total += value - {random.Next(50)}");
        lines.Add("        return total");
        lines.Add("");
    }

    private string WithALongLine()
    {
        var lines = Python(200, Nouns, Verbs, "the").Split('\n');
        var random = new SeededRandom(seed);
        var row = new StringBuilder("VALUES = [");
        while (row.Length < LongLine - 10) row.Append(random.Next(900) + 100).Append(", ");
        while (row.Length < LongLine - 1) row.Append('1');
        lines[lines.Length / 2] = row.Append(']').ToString();
        return string.Join('\n', lines);
    }
}
