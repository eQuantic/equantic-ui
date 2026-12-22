using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A formula is written with the same help in the browser's twin as in .NET (#989, 7d): the assist's answers
/// (<c>References</c>, <c>ReferenceSlot</c>, <c>CycleAnchor</c>, the completion's items and the hint's label and active
/// parameter) and the controller's formula keys and presses (Point mode, F4, the list's keys) are run in .NET and in the
/// twin the app's build writes, in en-US, pt-PT, pt-BR and de-DE, and compared answer by answer. The twin is built as an
/// app's build builds it (<see cref="FormulaTwin"/>): the package's sources through eqc, the engine from the runtime.
/// <para>
/// Agreement is not correctness (PROVING 9): a few of the answers both sides share are pinned to what the requirements
/// say, in en-US and in pt-PT, so a probe that read both sides wrong in the same way still fails.
/// </para>
/// </summary>
public class FormulaEntryAssistConformanceTests
{
    private static readonly string[] Cultures = ["en-US", "pt-PT", "pt-BR", "de-DE"];

    private const string Reach = "AssistProbe.Run().ToString()";

    /// <summary>The probe: each text in the culture's own punctuation (<c>{s}</c> stands for its list separator), asked
    /// of the assist at a caret or over a selection, and scripts of keys and presses over a controller.</summary>
    private const string Probe =
        """
        using System.Collections.Generic;
        using System.Globalization;
        using System.Threading;
        using System.Threading.Tasks;
        using eQuantic.UI.Code;
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Sheet;
        using eQuantic.UI.Sheet.Formulas;

        namespace Probe;

        public static class AssistProbe
        {
            // A field, so the probe crosses as the class its driver imports and not as functions apart (#2242).
            private static readonly string[] Words = ["refs", "slot", "f4", "names", "hint"];

            private static string Separator()
            {
                var decimalSeparator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
                var listSeparator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
                return listSeparator == decimalSeparator ? ";" : listSeparator;
            }

            private static string Local(string text) => text.Replace("{s}", Separator());

            private static string Marks(IReadOnlyList<SheetReferenceMark> marks)
            {
                var said = "";
                foreach (var mark in marks)
                    said += mark.Span.Start.Column + "-" + mark.Span.End.Column + ":" + mark.Range.TopLeft.ToA1() + ":"
                        + new CellRef(mark.Range.BottomRow, mark.Range.RightCol).ToA1() + "#" + mark.Tint + " ";
                return said;
            }

            private static async Task<string> Hint(ISheetEntryAssist assist, string text)
            {
                var help = await assist.Signatures.SignatureHelpAsync(CodeDocument.FromText(text), new CodePosition(0, text.Length),
                    new CodeSignatureContext(CodeSignatureTrigger.Invoked), CancellationToken.None);
                if (help is null) return "none";
                var signature = help.Signatures[help.ActiveSignature];
                var active = help.ActiveParameter;
                return signature.Label + " @" + (active >= 0 && active < signature.Parameters.Count ? signature.Parameters[active].Label : "-");
            }

            private static async Task<string> Names(ISheetEntryAssist assist, string text)
            {
                var list = await assist.Completion.CompleteAsync(CodeDocument.FromText(text), new CodePosition(0, text.Length),
                    new CodeCompletionContext(CodeCompletionTrigger.Invoked, new SheetEntryLanguage()), CancellationToken.None);
                // In the labels' order: the session orders what a provider answers, so the provider's own order is none.
                var offered = new List<string>();
                foreach (var item in list.Items)
                    offered.Add(" " + item.Label + "=" + item.InsertText + "@" + (item.Replacing is { } replacing ? replacing.Start.Column + "-" + replacing.End.Column : "?"));
                offered.Sort((a, b) => string.CompareOrdinal(a, b));
                return (list.IsIncomplete ? "incomplete:" : "complete:") + string.Join("", offered);
            }

            private static void Type(SheetController sheet, string text)
            {
                foreach (var character in text) sheet.HandleText(character.ToString());
            }

            private static void Key(SheetController sheet, string key, KeyModifiers modifiers = KeyModifiers.None) =>
                sheet.HandleKey(key, modifiers, KeyboardConvention.Standard, null);

            private static Point Center(string a1)
            {
                var cell = CellRef.ParseA1(a1)!.Value;
                return new Point(cell.Col * 96f + 48f, cell.Row * 28f + 14f);
            }

            private static void Press(SheetController sheet, string a1, KeyModifiers modifiers = KeyModifiers.None)
            {
                sheet.HandlePointer(PointerPhase.Down, Center(a1), modifiers, 1, PointerKind.Mouse);
                sheet.HandlePointer(PointerPhase.Up, Center(a1), modifiers, 1, PointerKind.Mouse);
            }

            private static string State(SheetController sheet)
            {
                var pointed = sheet.Pointed is { } range
                    ? range.TopLeft.ToA1() + ":" + new CellRef(range.BottomRow, range.RightCol).ToA1()
                    : "none";
                return sheet.Entry.Document.Text + " | " + sheet.EditMode + " | " + pointed + " | " + sheet.Editing
                    + " | " + sheet.ActiveCell.ToA1() + " | " + Marks(sheet.EntryReferences);
            }

            private static SheetController Sheet(string active)
            {
                var sheet = new SheetController(40, 12, new FormulaCalculator());
                sheet.Selection = new SheetRange(CellRef.ParseA1(active)!.Value);
                return sheet;
            }

            public static async Task<List<string>> Run()
            {
                var answers = new List<string>();
                var calculator = new FormulaCalculator();
                _ = new SheetController(20, 10, calculator);
                var assist = calculator.Assist!;

                foreach (var text in new[] { "=A1+B2:C3+$A$1", "=SUM(A1{s}", "=A1+A2+A3+A4+A5+A6+A7+A8+A9+A1", "=A1:B2+B2:A1",
                             "=SUM(A:A)+SUM($C:B)+SUM(3:3)", "=A50+K1+B2", "A1+B1", "=\"A1\"&B1", "=SUM(A1{s}B2)" })
                    answers.Add(Words[0] + " " + Local(text) + " => " + Marks(assist.References(Local(text))));

                foreach (var text in new[] { "=", "=SUM(1{s}2{s}3{s}", "=B2:B3+", "=SUM(", "=SUM(A1:", "=-", "=5", "=A", "=SUM(1{s}2)", "=\"ab", "=5%" })
                {
                    var local = Local(text);
                    var slot = assist.ReferenceSlot(local, new CodePosition(0, local.Length));
                    answers.Add("slot " + local + " => " + (slot is { } at ? at.Start.Column + "-" + at.End.Column : "none"));
                }

                var cycled = "=A1";
                var selection = new CodeRange(new CodePosition(0, 3));
                for (var press = 0; press < 4; press++)
                {
                    var answer = assist.CycleAnchor(cycled, selection);
                    cycled = answer.Text;
                    selection = answer.Selection;
                    answers.Add("f4 " + cycled + " [" + selection.Start.Column + "-" + selection.End.Column + "]");
                }
                answers.Add("f4 range " + assist.CycleAnchor("=A1:B2", new CodeRange(new CodePosition(0, 6))).Text);
                answers.Add("f4 inside " + assist.CycleAnchor("=A1+B2", new CodeRange(new CodePosition(0, 5))).Text);
                answers.Add("f4 all " + assist.CycleAnchor("=A1+B2", new CodeRange(new CodePosition(0, 0), new CodePosition(0, 6))).Text);
                answers.Add("f4 mixed " + assist.CycleAnchor("=A1:$B$2", new CodeRange(new CodePosition(0, 1), new CodePosition(0, 8))).Text);

                foreach (var text in new[] { "=co", "=um", "=su", "=1co", "co" })
                    answers.Add("names " + text + " => " + await Names(assist, text));

                foreach (var text in new[] { "=SUM(", "=SUM(1{s}", "=SUM(1{s}2{s}", "=SUM(1{s}2{s}3{s}", "=SUM(1{s}2{s}3{s}4{s}",
                             "=IF(1{s}", "=SUM(1{s}IF(", "=SUM(1{s}(2+", "=NOPE(1{s}" })
                    answers.Add("hint " + Local(text) + " => " + await Hint(assist, Local(text)));

                foreach (var text in new[] { "=SUM(", "=A1+SUM(1{s}", "=SUM(1{s}MAX(2", "=SUM(1{s}(2+", "=(1+", "=A1+", "A1+SUM(" })
                {
                    var local = Local(text);
                    var call = assist.CallStart(local, new CodePosition(0, local.Length));
                    answers.Add("call " + local + " => " + (call is { } at ? at.Column.ToString() : "none"));
                }

                // The controller, through its keys and presses.
                var arrows = Sheet("B1");
                Type(arrows, "=");
                Key(arrows, "ArrowDown");
                answers.Add("point " + State(arrows));
                Key(arrows, "ArrowDown", KeyModifiers.Shift);
                answers.Add("point " + State(arrows));
                Type(arrows, "+");
                Key(arrows, "ArrowRight");
                answers.Add("point " + State(arrows));
                Key(arrows, "F2");
                Key(arrows, "ArrowLeft");
                answers.Add("point " + State(arrows));

                var separator = Sheet("D2");
                Type(separator, Local("=SUM(1{s}2{s}3{s}"));
                Key(separator, "ArrowLeft");
                answers.Add("point " + State(separator));

                var pressed = Sheet("B1");
                Type(pressed, "=B2:B3+");
                Press(pressed, "D4");
                answers.Add("press " + State(pressed));
                Press(pressed, "E6", KeyModifiers.Shift);
                answers.Add("press " + State(pressed));
                Key(pressed, "Enter");
                answers.Add("press " + State(pressed) + " B1=" + pressed.Document.GetCell(CellRef.ParseA1("B1")!.Value));

                var noSlot = Sheet("B1");
                Type(noSlot, "=5");
                Press(noSlot, "F5");
                answers.Add("noslot " + State(noSlot));

                var pointedRange = Sheet("C20");
                Type(pointedRange, "=");
                Key(pointedRange, "ArrowDown");
                Key(pointedRange, "ArrowDown", KeyModifiers.Shift);
                Key(pointedRange, "ArrowRight", KeyModifiers.Shift);
                Key(pointedRange, "F4");
                answers.Add("f4 pointed " + State(pointedRange));

                var listed = Sheet("D5");
                Type(listed, "=co");
                // The session answers when the provider's task settles: at once in .NET, after the promise in the browser.
                await Task.Delay(1);
                answers.Add("list open " + listed.Entry.Completion.IsOpen + " " + listed.Entry.Completion.Items.Count);
                Key(listed, "ArrowDown");
                answers.Add("list selected " + listed.Entry.Completion.Selected + " " + State(listed));
                Key(listed, "Tab");
                answers.Add("list taken " + State(listed));
                return answers;
            }
        }
        """;

    private static FormulaTwin Twin() => new(Reach, ("AssistProbe.cs", Probe));

    [SkippableFact]
    public void TheAssistAndTheControllersFormulaKeys_AnswerTheSameInTheTwin_AsInDotNet()
    {
        using var twin = Twin();
        var inDotNet = twin.DotNetAnswers("AssistProbe", Cultures);
        var inTwin = twin.TwinAnswers("AssistProbe", Cultures);

        foreach (var culture in Cultures)
        {
            inDotNet[culture].Length.Should().BeGreaterThan(40, $".NET answered every question in {culture}");
            inTwin[culture].Should().HaveCount(inDotNet[culture].Length, $"the twin answered every question in {culture}");
            var diverging = inDotNet[culture]
                .Select((expected, index) => (Index: index, Expected: expected, Actual: inTwin[culture][index]))
                .Where(answer => answer.Expected != answer.Actual)
                .Select(answer => $"{culture} #{answer.Index}\n  .NET: {answer.Expected}\n  twin: {answer.Actual}")
                .ToList();
            string.Join("\n", diverging).Should().BeEmpty($"every answer is the same in the twin, in {culture}");
        }
    }

    /// <summary>Agreement is not correctness: what both sides answer is what the requirements say.</summary>
    /// <summary>What .NET answers in every culture, for every row that reads one of the answers: a twin is an app built whole.</summary>
    private static readonly Lazy<Dictionary<string, string[]>> InDotNet = new(() =>
    {
        using var twin = Twin();
        return twin.DotNetAnswers("AssistProbe", Cultures);
    });

    [SkippableTheory]
    [InlineData("en-US", "refs =A1+B2:C3+$A$1 => 1-3:A1:A1#0 4-9:B2:C3#1 10-14:A1:A1#0 ")]
    [InlineData("pt-PT", "refs =SUM(A1;B2) => 5-7:A1:A1#0 8-10:B2:B2#1 ")]
    [InlineData("en-US", "slot =SUM(1,2,3, => 11-11")]
    [InlineData("pt-PT", "slot =SUM(1;2;3; => 11-11")]
    [InlineData("en-US", "slot =SUM(A1: => 8-8")]
    [InlineData("en-US", "f4 =$A$1 [1-5]")]
    [InlineData("en-US", "f4 range =A1:$B$2")]
    [InlineData("en-US", "f4 mixed =$A$1:$B$2")]
    [InlineData("en-US", "names =co => incomplete: COLUMN=COLUMN(@1-3 COLUMNS=COLUMNS(@1-3 CONCAT=CONCAT(@1-3 CONCATENATE=CONCATENATE(@1-3 COUNT=COUNT(@1-3 COUNTA=COUNTA(@1-3 COUNTBLANK=COUNTBLANK(@1-3 COUNTIF=COUNTIF(@1-3 COUNTIFS=COUNTIFS(@1-3")]
    [InlineData("en-US", "names =um => incomplete:")]
    [InlineData("en-US", "hint =SUM(1,2,3, => SUM(..., [number4], [number5], ...) @[number4]")]
    [InlineData("pt-PT", "hint =SUM(1; => SUM(number1; [number2]; ...) @[number2]")]
    [InlineData("en-US", "point =B2 | Point | B2:B2 | True | B1 | ")]
    [InlineData("en-US", "point =B2:B3+C1 | Point | C1:C1 | True | B1 | ")]
    [InlineData("en-US", "point =SUM(1,2,3,C2 | Point | C2:C2 | True | D2 | ")]
    [InlineData("en-US", "press =B2:B3+D4 | Point | D4:D4 | True | B1 | ")]
    [InlineData("en-US", "press =B2:B3+D4:E6 | Point | D4:E6 | True | B1 | ")]
    [InlineData("en-US", "noslot  | Enter | none | False | F5 | ")]
    [InlineData("en-US", "f4 pointed =$C$21:$D$22 | Point | C21:D22 | True | C20 | ")]
    [InlineData("en-US", "list taken =COLUMNS( | Enter | none | True | D5 | ")]
    public void TheAnswersBothSidesShare_AreWhatTheRequirementsSay(string culture, string fragment)
    {
        var answers = InDotNet.Value[culture];

        answers.Should().Contain(answer => answer.StartsWith(fragment, StringComparison.Ordinal),
            $"in {culture}, one answer starts with {fragment}");
    }
}
