using System.Text;
using BenchBoard.Harness.Reporting;
using BenchBoard.Harness.Reporting.Published;

namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>Writes the editors' <c>REPORT.md</c> from the record that <c>REPORT.json</c> is.</summary>
public sealed class EditorReportMarkdown
{
    /// <param name="history">The published runs, which the report's last table lists.</param>
    public string Render(EditorReport report, IReadOnlyList<RunIndexEntry> history)
    {
        var text = new StringBuilder();
        text.AppendLine("# The code editor, beside Monaco and CodeMirror 6");
        text.AppendLine();
        text.AppendLine("> Written by the harness (`benchmarks/harness`) from a run's raw JSON, and never by hand. "
            + "What is compared, what is on in each editor and the fairness rules are in [README.md](README.md).");
        if (report.State == FigureState.Pending)
        {
            text.AppendLine(">");
            text.AppendLine($"> No run has been published yet: every value below is {Placeholder.Token}, and the first published run replaces each of them.");
        }
        else if (report.Setup is { } setup)
        {
            text.AppendLine(">");
            text.AppendLine($"> **This is the `{setup}` setup, with each editor as it ships, and not the main run.** The three do not have the same features on.");
        }

        text.AppendLine();
        Run(text, report);
        Editors(text, report);
        foreach (var table in report.Tables) Table(text, report, table);
        Limits(text);
        text.AppendLine("## History");
        text.AppendLine();
        text.Append(RunHistory.Table(history));
        return text.ToString();
    }

    private static void Run(StringBuilder text, EditorReport report)
    {
        var run = report.Run;
        string Cell(string? words) => report.State == FigureState.Pending ? Placeholder.Token : words ?? "no data";
        text.AppendLine("## This run");
        text.AppendLine();
        text.AppendLine(new MarkdownTable("", "")
            .Row("Run", Cell(run.Id))
            .Row("Date", Cell(run.StartedAt?.ToString("yyyy-MM-dd HH:mm 'UTC'")))
            .Row("eQuantic.UI commit", Cell(run.Commit))
            .Row("Release", Cell(run.Release ?? "not a release tag"))
            .Row("Mode", Cell(run.Quick is true ? "quick (a smoke run: not publishable)" : "main run"))
            .Row("Rounds", Cell($"{run.Rounds} (the first is the warm-up, kept and not counted)"))
            .Row("Seed", Cell(run.Seed?.ToString()))
            .Row("Machine", Cell(run.Machine))
            .Row("States compared before it, in each editor", EditorFigureText.Of(report.StatesCompared))
            .ToString());
    }

    private static void Editors(StringBuilder text, EditorReport report)
    {
        text.AppendLine("## The three");
        text.AppendLine();
        text.AppendLine($"The least figure of each row is in bold, whoever has it, and less is better in all {report.Rows}. Where the three are written alike, none is. "
            + "A bold figure says which is least and not that a person would feel the difference.");
        text.AppendLine();
        var table = new MarkdownTable("Editor", "Version", "Rows where it has the least");
        foreach (var editor in report.Editors)
            table.Row(editor.Name, editor.Version.State == FigureState.Pending ? Placeholder.Token : editor.Version.Text ?? "no data", EditorFigureText.Of(editor.Least));
        text.AppendLine(table.ToString());
    }

    private static void Table(StringBuilder text, EditorReport report, EditorReportTable table)
    {
        text.AppendLine($"## {table.Title}");
        text.AppendLine();
        text.AppendLine(table.Explains);
        text.AppendLine();
        var rows = new MarkdownTable(["", .. report.Editors.Select(editor => editor.Name)]);
        foreach (var row in table.Rows) rows.Row([row.Label, .. row.Figures.Select(Cell)]);
        text.AppendLine(rows.ToString());
    }

    private static string Cell(EditorFigure figure)
    {
        var words = EditorFigureText.Of(figure.Value);
        if (figure.Least) words = $"**{words}**";
        return figure.Value is { State: FigureState.Measured, Failed: { } failed } ? $"{words} ({failed} of {figure.Value.Of} failed)" : words;
    }

    private static void Limits(StringBuilder text)
    {
        text.AppendLine("## What this does not say");
        text.AppendLine();
        text.AppendLine("- It is Chromium, headless, on one machine, with an emulated network and CPU where the section says so.");
        text.AppendLine("- Monaco and CodeMirror have been in production for years. eQuantic.UI's editor is a preview and lacks some of what they do, line wrapping for one. [README.md](README.md) has the table.");
        text.AppendLine("- eQuantic.UI's page draws the file's first lines on the server, which the other two do not do. Its first line on a slow network is that, and not a faster editor.");
        text.AppendLine("- The keys come 60 ms apart with no pause. Nothing here measures accessibility, input methods or a phone.");
        text.AppendLine();
    }
}
