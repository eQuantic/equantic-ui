using System.Globalization;
using eQuantic.UI.Code;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A formula is typed and read with the functions' names in the interface's language (#2213): a cell holds
/// <c>=SUM(1.5,2)</c> and a person in Brazil types and reads <c>=SOMA(1,5;2)</c>. What is shown is always read back as the
/// same function, an English name is read in every language, and a name an app gave a function of its own is never taken by
/// a translation.
/// </summary>
public class FormulaNamesInTheCultureTests
{
    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    /// <summary>Runs <paramref name="body"/> with the interface in <paramref name="ui"/> and the numbers in
    /// <paramref name="format"/>, the same when none is given, and puts the thread's own back.</summary>
    private static void In(string ui, Action body, string? format = null)
    {
        var before = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(ui);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(format ?? ui);
            body();
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = before;
        }
    }

    private static FormulaDialect Typed(FormulaCatalog catalog) => FormulaDialect.OfTheCulture(SheetValueReader.Default, catalog);

    private static FormulaFunction Own(string name) =>
        new(name, [new FormulaParameter("number")], args => SheetValue.FromNumber(args.Number(0) * 2));

    [Theory]
    [InlineData("pt-BR", "=SOMA(1,5;2)")]
    [InlineData("es-ES", "=SUMA(1,5;2)")]
    [InlineData("fr-FR", "=SOMME(1,5;2)")]
    [InlineData("de-DE", "=SUMME(1,5;2)")]
    [InlineData("de-CH", "=SUMME(1.5;2)")]
    [InlineData("pt-PT", "=SUM(1,5;2)")]
    [InlineData("en-US", "=SUM(1.5,2)")]
    public void ASum_IsTypedAndShownInTheLanguage_AndStoredAsExcels(string culture, string typed)
    {
        In(culture, () =>
        {
            var sheet = new SheetController(20, 10, new FormulaCalculator());
            sheet.BeginEdit(typed, SheetEditMode.Enter);

            sheet.CommitEdit().Should().BeTrue();

            sheet.Document.GetCell(At("A1")).Should().Be("=SUM(1.5,2)", "the cell holds Excel's own form in every language");
            sheet.Document.GetValue(At("A1")).Should().Be(SheetValue.FromNumber(3.5));
            sheet.FormulaBar.Reading.Text.Should().Be(typed);
        });
    }

    [Fact]
    public void TheNamesAreTheInterfacesLanguage_AndTheSeparatorsTheFormats()
    {
        In("de", () =>
        {
            var calculator = new FormulaCalculator();

            calculator.Store("=SUMME(1.5,2)").Input.Should().Be("=SUM(1.5,2)");
            calculator.Display("=SUM(1.5,2)").Should().Be("=SUMME(1.5,2)");
        }, format: "en-US");
    }

    [Theory]
    [InlineData("pt-BR")]
    [InlineData("es")]
    [InlineData("fr")]
    [InlineData("de")]
    [InlineData("en")]
    public void EveryBuiltIn_IsReadBack_FromTheNameItIsShownUnder(string culture)
    {
        In(culture, () =>
        {
            var dialect = Typed(FormulaCatalog.Standard);
            foreach (var function in FormulaCatalog.Standard.Functions)
            {
                var shown = dialect.NameOf(function);

                shown.Should().Be(function.LocalName!(), function.Name + " is shown by its name in " + culture);
                dialect.Stored(shown).Should().Be(function.Name);
                dialect.Stored(shown.ToLowerInvariant()).Should().Be(function.Name, "a name is typed in any case");
                dialect.Stored(function.Name).Should().Be(function.Name, "an English name is read in every language");
            }
        });
    }

    [Theory]
    [InlineData("pt-BR", "=e(1=1;2=2)", "=AND(1=1,2=2)", "=E(1=1;2=2)")]
    [InlineData("pt-BR", "=É.NÃO.DISP(NÃO.DISP())", "=ISNA(NA())", "=É.NÃO.DISP(NÃO.DISP())")]
    [InlineData("pt-BR", "=SUM(1;2)", "=SUM(1,2)", "=SOMA(1;2)")]
    [InlineData("pt-BR", "=SOMMA(1;2)", "=SOMMA(1,2)", "=SOMMA(1;2)")]
    [InlineData("es-ES", "=Y(1=1;O(1=2;2=2))", "=AND(1=1,OR(1=2,2=2))", "=Y(1=1;O(1=2;2=2))")]
    [InlineData("fr-FR", "=SI(ET(1=1;2=2);\"a\";\"b\")", "=IF(AND(1=1,2=2),\"a\",\"b\")", "=SI(ET(1=1;2=2);\"a\";\"b\")")]
    [InlineData("de-DE", "=gross(\"a\")&LÄNGE(\"bc\")", "=UPPER(\"a\")&LEN(\"bc\")", "=GROSS(\"a\")&LÄNGE(\"bc\")")]
    public void WhatIsTyped_IsStoredByTheEnglishName_AndShownByTheLocalOne(string culture, string typed, string stored, string shown)
    {
        In(culture, () =>
        {
            var calculator = new FormulaCalculator();

            var reading = calculator.Store(typed);

            reading.Problem.Should().Be(SheetEntryProblem.None);
            reading.Input.Should().Be(stored);
            calculator.Display(stored).Should().Be(shown);
        });
    }

    [Fact]
    public void ALocalName_IsNoFunctionInACell_WhichHoldsExcelsForm()
    {
        In("pt-BR", () =>
        {
            var document = new SheetDocument { Calculator = new FormulaCalculator() };

            document.SetCell(At("A1"), "=SOMA(1,2)");

            document.GetValue(At("A1")).Should().Be(SheetValue.FromError(SheetError.Name),
                "a workbook means the same in every language, so a cell is never read by the reader's");
        });
    }

    [Fact]
    public void AFunctionOfTheApps_KeepsItsName_AndATranslationNeverTakesIt()
    {
        In("pt-BR", () =>
        {
            var calculator = new FormulaCalculator(FormulaCatalog.Standard.With(Own("Soma")).With(Own("Dobro")));

            calculator.Store("=dobro(4)").Input.Should().Be("=DOBRO(4)");
            calculator.Display("=DOBRO(4)").Should().Be("=DOBRO(4)");
            calculator.Store("=SOMA(4)").Input.Should().Be("=SOMA(4)", "SOMA is the app's own function there");
            calculator.Display("=SOMA(4)").Should().Be("=SOMA(4)");
            calculator.Display("=SUM(4)").Should().Be("=SUM(4)", "shown as SOMA it would be read back as the app's");
            calculator.Store("=SUM(4)").Input.Should().Be("=SUM(4)");
        });
    }

    [Fact]
    public void AnAppsFunctionThatReplacesABuiltIn_IsShownByItsOwnName()
    {
        In("pt-BR", () =>
        {
            var calculator = new FormulaCalculator(FormulaCatalog.Standard.Without("SUM").With(Own("SUM")));

            calculator.Display("=SUM(4)").Should().Be("=SUM(4)");
            calculator.Store("=SOMA(4)").Input.Should().Be("=SOMA(4)", "the function that SOMA names is not in the catalogue");
        });
    }

    [Theory]
    [InlineData("=VERDADEIRO", "=TRUE")]
    [InlineData("=falso", "=FALSE")]
    [InlineData("=TRUE", "=TRUE")]
    [InlineData("=VERDADEIRO()", "=TRUE()")]
    [InlineData("=SE(VERDADEIRO;1;2)", "=IF(TRUE,1,2)")]
    public void TrueAndFalse_AreReadByTheirNamesInTheLanguage_ByTheSheetsWordsAndInEnglish(string typed, string stored)
    {
        In("pt-BR", () =>
        {
            new FormulaCalculator().Store(typed).Input.Should().Be(stored);

            var document = new SheetDocument
            {
                Calculator = new FormulaCalculator(),
                Reader = new SheetValueReader("Sim", "Não"),
            };
            document.Calculator!.Store(typed).Input.Should().Be(stored);
            document.Calculator.Store("=SIM").Input.Should().Be("=TRUE");
            document.Calculator.Display("=TRUE").Should().Be("=SIM", "the sheet's own word is the one it shows");
        });
    }

    [Fact]
    public void AStructureChange_WritesTheCellInExcelsForm_AndShowsTheLanguages()
    {
        In("pt-BR", () =>
        {
            var sheet = new SheetController(20, 10, new FormulaCalculator());
            sheet.Document.SetCell(At("B5"), "=SUM(A1:A3)");

            sheet.Insert(SheetAxis.Rows, 0);

            sheet.Document.GetCell(At("B6")).Should().Be("=SUM(A2:A4)");
            sheet.Document.Entered(At("B6")).Should().Be("=SOMA(A2:A4)");
        });
    }

    [Fact]
    public async Task TheListOffersTheLanguagesNames_AndNoEnglishOne()
    {
        var offered = new List<string>();
        var english = new List<string>();
        await InAsync("pt-BR", async assist =>
        {
            offered = await Offered(assist, "=som");
            english = await Offered(assist, "=roundu");
        });

        offered.Should().Contain("SOMA(").And.OnlyContain(name => name.StartsWith("SOM"));
        english.Should().BeEmpty("a list of two languages would offer each function twice");
    }

    [Fact]
    public async Task TheHintNamesTheFunctionInTheLanguage_HoweverItWasTyped()
    {
        var labels = new List<string>();
        await InAsync("pt-BR", async assist =>
        {
            foreach (var text in new[] { "=SOMA(1;", "=sum(1;" })
            {
                var help = await assist.Signatures.SignatureHelpAsync(CodeDocument.FromText(text), new CodePosition(0, text.Length),
                    new CodeSignatureContext(CodeSignatureTrigger.Invoked), CancellationToken.None);
                labels.Add(help!.Signatures[0].Label);
            }
        });

        labels.Should().OnlyContain(label => label == "SOMA(number1; [number2]; ...)").And.HaveCount(2);
    }

    private static async Task InAsync(string culture, Func<ISheetEntryAssist, Task> body)
    {
        var before = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var document = new SheetDocument { Calculator = new FormulaCalculator() };
            await body(document.Calculator!.Assist!);
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = before;
        }
    }

    private static async Task<List<string>> Offered(ISheetEntryAssist assist, string text)
    {
        var list = await assist.Completion.CompleteAsync(CodeDocument.FromText(text), new CodePosition(0, text.Length),
            new CodeCompletionContext(CodeCompletionTrigger.Invoked, new SheetEntryLanguage()), CancellationToken.None);
        return list.Items.Select(item => item.InsertText!).ToList();
    }
}
