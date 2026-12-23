using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a function answers and reads, alike on both targets (#2212), over the twin an app's build makes
/// (<see cref="FormulaTwin"/>): an app's own functions, one answering a value from a lambda and one a reference from a
/// method, a branch never taken, the range between two references and the arrays of a range. The same C# runs in .NET,
/// and a few answers are pinned, so a probe that read both sides wrong in the same way still fails.
/// </summary>
public class FormulaOperandTwinConformanceTests
{
    private static readonly string[] Cultures = ["en-US", "pt-BR"];

    private const string Probe = """
        using System.Collections.Generic;
        using System.Globalization;
        using eQuantic.UI.Sheet;
        using eQuantic.UI.Sheet.Formulas;

        namespace Probe;

        public static class OperandProbe
        {
            private static readonly string[] Formulas =
            [
                "=TRIPLE(4)",
                "=SUM(LASTOF(C1:E1),10)",
                "=SUM(PICK(TRUE,C1:E1))",
                "=PICK(FALSE,1)",
                "=IF(TRUE,1,TRIPLE(\"x\"))",
                "=SUM(IF(TRUE,C1:E1))",
                "=SUM(C1:LASTOF(C1:E1))",
                "=SUM(TRIPLE(C1:E1))",
                "=SUM((A1:A3=\"a\")*C1:C3)",
                "=SUM(--(A:A=\"\"))",
                "=CONCAT(A1:A3&\"-\")",
                "=SUM(C1:C3*C1:C2)",
                "=LEN(A1:A3)",
                "=Z9OF()",
                "=TEXTJOIN(D2:D4,TRUE,\"a\",\"b\",\"c\",\"d\")",
                "=TEXTJOIN(D2:D4&\"\",TRUE,\"a\",\"b\",\"c\",\"d\")",
                "=MOD(1125899999999,1)",
                "=MOD(-1125900000000,1)",
                "=SUM(LEN(REPT(\"a\",30000)&ROW(1:1048576)))",
            ];

            private static FormulaOperand LastOf(FormulaArguments args)
            {
                if (args.Reference(0) is not { } cells) return SheetValue.FromError(SheetError.Value);
                return FormulaOperand.FromReference(new SheetRange(new CellRef(cells.BottomRow, cells.RightCol)));
            }

            public static List<string> Run()
            {
                var catalog = FormulaCatalog.Standard
                    .With(new FormulaFunction("TRIPLE", [new FormulaParameter("number")],
                        args => SheetValue.FromNumber(args.Number(0) * 3)))
                    .With(new FormulaFunction("LASTOF", [new FormulaParameter("reference")], LastOf))
                    .With(new FormulaFunction("PICK", [new FormulaParameter("test"), new FormulaParameter("value")],
                        args => args.Boolean(0) ? args.Argument(1) : SheetValue.FromText("no")))
                    .With(new FormulaFunction("Z9OF", [],
                        args => FormulaOperand.FromReference(new SheetRange(new CellRef(8, 25)))));
                var document = new SheetDocument(20, 26);
                document.Calculator = new FormulaCalculator(catalog);
                string[] letters = ["a", "b", "a"];
                for (var i = 0; i < 3; i++)
                {
                    document.SetCell(new CellRef(i, 0), letters[i]);
                    document.SetCell(new CellRef(0, 2 + i), (i + 1).ToString(CultureInfo.InvariantCulture));
                }
                document.SetCell(new CellRef(1, 2), "5");
                document.SetCell(new CellRef(2, 2), "7");
                document.SetCell(new CellRef(1, 3), "/");
                document.SetCell(new CellRef(3, 3), "*");
                for (var i = 0; i < Formulas.Length; i++) document.SetCell(new CellRef(i + 1, 5), Formulas[i]);

                var answers = new List<string>();
                Answers(document, answers);
                document.SetCell(new CellRef(0, 4), "30");
                Answers(document, answers);
                return answers;
            }

            private static void Answers(SheetDocument document, List<string> into)
            {
                for (var i = 0; i < Formulas.Length; i++)
                {
                    var value = document.GetValue(new CellRef(i + 1, 5));
                    into.Add(value.Kind + "|" + value.Number.ToString("G17", CultureInfo.InvariantCulture) + "|" + value.Text
                        + "|" + value.Error);
                }
            }
        }
        """;

    [SkippableFact]
    public void AnAppsFunctions_AndArrays_AnswerInTheTwin_WhatTheyAnswerInDotNet()
    {
        using var twin = new FormulaTwin("OperandProbe.Run().Count.ToString()", ("OperandProbe.cs", Probe));
        var inTwin = twin.TwinAnswers("OperandProbe", Cultures);
        var inDotNet = twin.DotNetAnswers("OperandProbe", Cultures);

        foreach (var culture in Cultures)
        {
            inTwin[culture].Should().Equal(inDotNet[culture], $"the twin answers what .NET answers in {culture}");
            // Before E1 changes, then after: the reference an app's function answers is followed.
            inDotNet[culture].Take(19).Select(answer => answer.Split('|')).Select(part => part[0] == "Number" ? part[1] : part[0] == "Text" ? part[2] : part[3])
                .Should().Equal("12", "13", "6", "no", "1", "6", "6", "18", "8", "1048573", "a-b-a-", "NotAvailable", "Value", "Reference",
                    "a/bc*d", "a/bc*d", "0", "Number", "Number");
            inDotNet[culture][19 + 1].Should().StartWith("Number|40|", $"LASTOF follows E1 in {culture}");
        }
    }
}
