using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What an event carries, written as .NET writes it: a class over <c>EventArgs</c>, raised through an
/// <c>EventHandler&lt;T&gt;</c>, both sides executed (#3099). Its module imported <c>./EventArgs</c>, which nobody writes, so a
/// page that raised one did not build. <c>EventArgs</c> gives its heir nothing, and the twin has no base.
/// </summary>
public class EventArgsConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;

        public class RowPicked : EventArgs
        {
            public RowPicked(int row) : base() { Row = row; }
            public int Row { get; }
            public virtual string Told => "row " + Row;
        }

        public sealed class CellPicked(int row, string column) : RowPicked(row)
        {
            public string Column { get; } = column;
            public override string Told => base.Told + " " + Column;
        }

        public sealed class Closing : EventArgs { public bool Cancel { get; set; } }

        public sealed class Grid
        {
            public event EventHandler<RowPicked>? Picked;
            public event EventHandler<Closing>? Closed;
            public void Pick(RowPicked picked) => Picked?.Invoke(this, picked);
            public bool Close() { var closing = new Closing(); Closed?.Invoke(this, closing); return !closing.Cancel; }
        }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("an event carries a class over EventArgs",
            "var told = \"\"; var grid = new Grid(); grid.Picked += (sender, e) => told += e.Told + (sender == grid); grid.Pick(new RowPicked(3)); return told;"),
        ("a class over one of the app's, over EventArgs",
            "var told = \"\"; var grid = new Grid(); grid.Picked += (_, e) => told += e.Told + (e is CellPicked cell ? cell.Column : \"none\"); grid.Pick(new CellPicked(4, \"B\")); grid.Pick(new RowPicked(5)); return told;"),
        ("a handler answers through what the event carries",
            "var grid = new Grid(); var open = grid.Close(); grid.Closed += (_, e) => e.Cancel = true; return open + \"|\" + grid.Close();"),
        ("its text, its equality and its type",
            "var first = new RowPicked(1); object other = new RowPicked(1); return first + \"|\" + first.Equals(other) + \"|\" + first.Equals(first) + \"|\" + (other is RowPicked) + \"|\" + (other is Closing);"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AClassOverEventArgs_AnswersAsDotNets(bool typeAnnotations) => ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
