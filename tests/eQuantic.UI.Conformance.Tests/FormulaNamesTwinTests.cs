using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A formula is typed and read with the functions' names in the page's language in the browser as in .NET (#2213). The
/// package is built as an app's build builds it (<see cref="FormulaTwin"/>), its strings beside its sources: .NET reads them
/// from the assembly's satellites and the twin from the catalogue the build wrote. Every built-in is shown and read back in
/// each language, and what the two sides share is pinned to the names Excel has.
/// </summary>
public class FormulaNamesTwinTests
{
    private static readonly string[] Cultures = ["en-US", "pt-BR", "pt-PT", "es-ES", "es-MX", "fr-FR", "de-DE", "de-CH"];

    private const string Probe =
        """
        using System.Collections.Generic;
        using eQuantic.UI.Sheet;
        using eQuantic.UI.Sheet.Formulas;

        namespace Probe;

        public static class NamesProbe
        {
            private static readonly string[] Typed = [
                "=SOMA(1,5;2)", "=SUMA(1,5;2)", "=SOMME(1,5;2)", "=SUMME(1,5;2)", "=SUMME(1.5;2)", "=SUM(1.5,2)", "=soma(1)",
                "=É.NÃO.DISP(NÃO.DISP())", "=E(1=1)", "=Y(1=1)", "=O(1=1)", "=ET(1=1)", "=GROSS(1)", "=LÄNGE(1)", "=NOPE(1)",
                "=VERDADEIRO", "=VERDADERO", "=VRAI", "=WAHR", "=TRUE", "=VERDADEIRO()", "=DOBRO(4)",
            ];

            public static List<string> Run()
            {
                var catalog = FormulaCatalog.Standard.With(new FormulaFunction("Dobro", [new FormulaParameter("number")],
                    args => SheetValue.FromNumber(args.Number(0) * 2)));
                var document = new SheetDocument(20, 10) { Calculator = new FormulaCalculator(catalog) };
                var answers = new List<string>();
                foreach (var typed in Typed)
                {
                    var reading = document.Calculator.Store(typed);
                    var cell = new CellRef(0, 0);
                    document.SetCell(cell, reading.Input);
                    answers.Add(typed + " " + reading.Problem + " " + reading.Input + " " + document.Entered(cell) + " " + document.Shown(cell));
                }
                foreach (var function in catalog.Functions)
                {
                    var stored = "=" + function.Name.ToUpperInvariant() + "(1)";
                    var shown = document.Calculator.Display(stored);
                    answers.Add(stored + " " + shown + " " + document.Calculator.Store(shown).Input);
                }
                return answers;
            }
        }
        """;

    [SkippableFact]
    public void TheNames_AreShownAndReadInTheTwin_AsInDotNet()
    {
        using var twin = new FormulaTwin("NamesProbe.Run().Count.ToString()", ("NamesProbe.cs", Probe));
        var inDotNet = twin.DotNetAnswers("NamesProbe", Cultures);
        var inTwin = twin.TwinAnswers("NamesProbe", Cultures);

        foreach (var culture in Cultures)
            string.Join("\n", inTwin[culture]).Should().Be(string.Join("\n", inDotNet[culture]), $"the names are the same on both sides in {culture}");

        // Agreement is not correctness: what both sides answer is what Excel writes in each language.
        void Answers(string culture, string answer) => inTwin[culture].Should().Contain(answer, $"in {culture}");
        Answers("pt-BR", "=SOMA(1,5;2) None =SUM(1.5,2) =SOMA(1,5;2) 3,5");
        Answers("pt-BR", "=É.NÃO.DISP(NÃO.DISP()) None =ISNA(NA()) =É.NÃO.DISP(NÃO.DISP()) TRUE");
        Answers("pt-BR", "=E(1=1) None =AND(1=1) =E(1=1) TRUE");
        Answers("pt-BR", "=VERDADEIRO None =TRUE =TRUE TRUE");
        Answers("pt-BR", "=DOBRO(4) None =DOBRO(4) =DOBRO(4) 8");
        Answers("pt-BR", "=NOPE(1) None =NOPE(1) =NOPE(1) #NAME?");
        Answers("es-ES", "=SUMA(1,5;2) None =SUM(1.5,2) =SUMA(1,5;2) 3,5");
        Answers("es-ES", "=Y(1=1) None =AND(1=1) =Y(1=1) TRUE");
        Answers("es-ES", "=O(1=1) None =OR(1=1) =O(1=1) TRUE");
        Answers("es-MX", "=O(1=1) None =OR(1=1) =O(1=1) TRUE");
        Answers("fr-FR", "=SOMME(1,5;2) None =SUM(1.5,2) =SOMME(1,5;2) 3,5");
        Answers("de-DE", "=SUMME(1,5;2) None =SUM(1.5,2) =SUMME(1,5;2) 3,5");
        Answers("de-CH", "=SUMME(1.5;2) None =SUM(1.5,2) =SUMME(1.5;2) 3.5");
        Answers("pt-PT", "=SOMA(1,5;2) None =SOMA(1.5,2) =SOMA(1,5;2) #NAME?");
        Answers("en-US", "=SUM(1.5,2) None =SUM(1.5,2) =SUM(1.5,2) 3.5");
        foreach (var culture in Cultures)
            inTwin[culture].Where(answer => answer.StartsWith("=SUM(1) ")).Should().ContainSingle()
                .Which.Should().EndWith(" =SUM(1)", "what is shown is read back as the same function");
    }
}
