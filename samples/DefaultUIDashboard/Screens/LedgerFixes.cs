using eQuantic.UI.Code;

namespace DefaultUIDashboard.Screens;

/// <summary>
/// What can be done at a place of the code screen's file, for the light bulb and ⌘.: a fix of each problem
/// <see cref="LedgerLint"/> found there, the same fix over the whole file, and a region around the lines selected,
/// which says why it cannot run while none are. A language server answers the same question for a real app, as LSP's
/// <c>textDocument/codeAction</c>.
/// </summary>
public sealed class LedgerFixes : ICodeActionProvider
{
    private const string UseOffset = "Use DateTimeOffset";

    private sealed record Repair(string Title, string Text);

    public Task<IReadOnlyList<CodeAction>> ActionsAsync(CodeActionRequest request, CancellationToken cancellation)
    {
        // A selection over several problems of one kind is one fix of them all.
        var titles = new List<string>();
        var fixes = new List<List<CodeTextEdit>>();
        foreach (var problem in request.Problems)
        {
            if (Fix(request.Document, problem) is not { } fix) continue;
            var at = titles.IndexOf(fix.Title);
            if (at < 0)
            {
                at = titles.Count;
                titles.Add(fix.Title);
                fixes.Add([]);
            }
            fixes[at].Add(new CodeTextEdit(problem.Range, fix.Text));
        }
        var found = new List<CodeAction>();
        for (var i = 0; i < titles.Count; i++)
            found.Add(new CodeAction(titles[i])
            {
                Kind = CodeActionKind.QuickFix,
                IsPreferred = true,
                Edits = [new CodeDocumentEdit(fixes[i])],
            });
        if (titles.Contains(UseOffset))
            found.Add(new CodeAction(UseOffset + " in the whole file")
            {
                Kind = CodeActionKind.Source,
                Edits = [new CodeDocumentEdit(Everywhere(request.Document, "public DateTime "))],
            });
        // Only what the person asked for by hand: a bulb on every line would say nothing.
        if (request.Trigger == CodeActionTrigger.Invoked) found.Add(Region(request));
        return Task.FromResult<IReadOnlyList<CodeAction>>(found);
    }

    /// <summary>What to write over <paramref name="problem"/> to be rid of it, and what that is called. Null for a problem
    /// with no fix.</summary>
    private static Repair? Fix(CodeDocument document, CodeDiagnostic problem) => problem.Code switch
    {
        "CS0103" => Nearest(document, document.TextIn(problem.Range)) is { } field ? new Repair($"Change to '{field}'", field) : null,
        "IDE0028" => new Repair("Use a collection expression", "[]"),
        "LL0001" => new Repair(UseOffset, "DateTimeOffset"),
        _ => null,
    };

    private static CodeAction Region(CodeActionRequest request)
    {
        var first = request.Range.Start.Line;
        var last = request.Range.End.Line;
        var text = request.Document.Line(first);
        var indent = text.Substring(0, text.Length - text.TrimStart().Length);
        return new CodeAction("Surround with a region")
        {
            Kind = CodeActionKind.Surround,
            DisabledReason = request.Range.IsEmpty ? "Select the lines first" : null,
            Edits =
            [
                new CodeDocumentEdit(
                [
                    new CodeTextEdit(new CodeRange(new CodePosition(first, 0)), indent + "#region Name\n"),
                    new CodeTextEdit(new CodeRange(new CodePosition(last, request.Document.Line(last).Length)), "\n" + indent + "#endregion"),
                ]),
            ],
        };
    }

    /// <summary>The type of every property <paramref name="declared"/> starts, written as a <c>DateTimeOffset</c>.</summary>
    private static List<CodeTextEdit> Everywhere(CodeDocument document, string declared)
    {
        var edits = new List<CodeTextEdit>();
        for (var line = 0; line < document.LineCount; line++)
        {
            var at = document.Line(line).IndexOf(declared, StringComparison.Ordinal);
            if (at < 0) continue;
            var type = at + "public ".Length;
            edits.Add(new CodeTextEdit(new CodeRange(new CodePosition(line, type), new CodePosition(line, type + "DateTime".Length)), "DateTimeOffset"));
        }
        return edits;
    }

    /// <summary>The field of the file that <paramref name="name"/> is most likely a slip of, at most two letters from it, or
    /// null.</summary>
    private static string? Nearest(CodeDocument document, string name)
    {
        string? nearest = null;
        var least = 3;
        for (var line = 0; line < document.LineCount; line++)
        {
            var text = document.Line(line).Trim();
            if (!text.StartsWith("private ", StringComparison.Ordinal)) continue;
            var at = text.IndexOf(" _", StringComparison.Ordinal);
            if (at < 0) continue;
            var end = at + 1;
            while (end < text.Length && CodeDocument.IsWordChar(text[end])) end++;
            var field = text.Substring(at + 1, end - at - 1);
            var apart = Apart(name, field);
            if (apart >= least) continue;
            least = apart;
            nearest = field;
        }
        return nearest;
    }

    /// <summary>How many letters have to be put in, taken out or changed to read <paramref name="a"/> as
    /// <paramref name="b"/>.</summary>
    private static int Apart(string a, string b)
    {
        var row = new List<int>();
        for (var j = 0; j <= b.Length; j++) row.Add(j);
        for (var i = 1; i <= a.Length; i++)
        {
            var corner = row[0];
            row[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var changed = corner + (a[i - 1] == b[j - 1] ? 0 : 1);
                corner = row[j];
                row[j] = Math.Min(changed, Math.Min(row[j], row[j - 1]) + 1);
            }
        }
        return row[b.Length];
    }
}
