using System.Text;

namespace eQuantic.UI.Conformance.Tests.Infrastructure;

/// <summary>
/// What a run prints on the console, as one text with no newline at its end, and <see cref="Nothing"/> where it prints none, on either side. .NET's console is one for the whole
/// process, which runs its tests side by side, so each run reads what its own flow of execution wrote and leaves the rest to the
/// console that was there. The browser's is handed whole lines, each of them one text: anything else is written down as what it is,
/// so it differs from every text .NET could print.
/// </summary>
internal sealed class PrintedText : TextWriter
{
    private static readonly AsyncLocal<StringBuilder?> Held = new();
    private static readonly Lazy<bool> Installed = new(() => { Console.SetOut(new PrintedText(Console.Out)); return true; });
    private const string Nothing = "(nothing printed)";
    private readonly TextWriter _console;

    private PrintedText(TextWriter console) => _console = console;

    public override Encoding Encoding => _console.Encoding;

    public override void Write(char value)
    {
        if (Held.Value is { } mine) mine.Append(value);
        else _console.Write(value);
    }

    /// <summary>What <paramref name="run"/> prints in .NET.</summary>
    public static string Of(Action run)
    {
        _ = Installed.Value;
        var mine = Held.Value = new StringBuilder();
        try { run(); }
        finally { Held.Value = null; }
        var text = mine.ToString().ReplaceLineEndings("\n");
        return text.Length == 0 ? Nothing : text.EndsWith('\n') ? text[..^1] : text;
    }

    /// <summary><c>printed(run)</c>, the same in the browser's JavaScript.</summary>
    public const string InTheBrowser = $$"""
        const printed = (run) => {
          const lines = [], log = console.log;
          console.log = (...given) => lines.push(given.length === 1 && typeof given[0] === 'string' ? given[0] : `not one text: ${JSON.stringify(given)}`);
          try { run(); } finally { console.log = log; }
          return lines.length === 0 ? '{{Nothing}}' : lines.join('\n');
        };

        """;
}
