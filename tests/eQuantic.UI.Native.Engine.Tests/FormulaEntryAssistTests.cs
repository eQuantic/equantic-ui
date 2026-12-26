using System.Globalization;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the calculator offers the entry while a formula is typed (#989, 7d), at the assist's own level: the references
/// a text holds and their tints, where a pointed reference goes, F4's cycle of a reference's anchors, the completion of
/// the catalogue's names through the entry's real completion session, and the hint of the call being typed. Each
/// scenario of the change's delta spec that the assist answers, in the culture the person types in.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class FormulaEntryAssistTests : IDisposable
{
    private static readonly FormulaCatalog Catalog = FormulaCatalog.Standard;

    // The sessions answer on the UI thread: with none, at once, as a test reads them. And the scenarios are en-US's
    // (a comma separates a call's arguments) whatever culture the machine running them reads.
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;
    private readonly System.Globalization.CultureInfo _culture = System.Globalization.CultureInfo.CurrentCulture;

    public FormulaEntryAssistTests()
    {
        UiDispatcher.Current = null;
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
    }

    public void Dispose()
    {
        UiDispatcher.Current = _outer;
        System.Globalization.CultureInfo.CurrentCulture = _culture;
    }

    /// <summary>The assist of a calculator a 20-by-10 sheet holds, over <paramref name="catalog"/>.</summary>
    private static ISheetEntryAssist Assist(FormulaCatalog? catalog = null)
    {
        var calculator = new FormulaCalculator(catalog ?? Catalog);
        _ = new SheetController(20, 10, calculator);
        return calculator.Assist!;
    }

    private static void In(string culture, Action body)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            body();
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    private static CodePosition At(int column) => new(0, column);

    private static CodeRange Span(int from, int to) => new(At(from), At(to));

    private static SheetRange Range(string a1) => SheetReference.TryParse(a1, 1_048_576, 16_384, out var range)
        ? range
        : throw new ArgumentException(a1);

    private static string Marks(IReadOnlyList<SheetReferenceMark> marks) =>
        string.Join(" ", marks.Select(mark => $"{mark.Span.Start.Column}-{mark.Span.End.Column}:"
            + $"{mark.Range.TopLeft.ToA1()}:{new CellRef(mark.Range.BottomRow, mark.Range.RightCol).ToA1()}#{mark.Tint}"));

    [Fact]
    public void ACalculatorHeldByNoSheet_OffersNoAssist()
    {
        new FormulaCalculator().Assist.Should().BeNull();
    }

    // ---- the references and their tints ---------------------------------------------------------

    [Fact]
    public void ThreeReferences_TheSameRangeTakesTheSameTint_WhateverItsAnchors()
    {
        var marks = Assist().References("=A1+B2:C3+$A$1");

        Marks(marks).Should().Be("1-3:A1:A1#0 4-9:B2:C3#1 10-14:A1:A1#0");
    }

    [Fact]
    public void AnUnfinishedFormula_IsMarked()
    {
        Marks(Assist().References("=SUM(A1,")).Should().Be("5-7:A1:A1#0");
    }

    [Fact]
    public void NineDistinctCells_TakeNineTints_InOrderOfFirstAppearance()
    {
        var marks = Assist().References("=A1+A2+A3+A4+A5+A6+A7+A8+A9+A1");

        marks.Select(mark => mark.Tint).Should().Equal(0, 1, 2, 3, 4, 5, 6, 7, 8, 0);
    }

    [Fact]
    public void ARangeWrittenEitherWay_IsOneRange()
    {
        Marks(Assist().References("=A1:B2+B2:A1")).Should().Be("1-6:A1:B2#0 7-12:A1:B2#0");
    }

    [Fact]
    public void WholeColumnsAndRows_AreMarked_OnTheSheetsOwnSize()
    {
        Marks(Assist().References("=SUM(A:A)+SUM($C:B)+SUM(3:3)"))
            .Should().Be("5-8:A1:A20#0 14-18:B1:C20#1 24-27:A3:J3#2");
    }

    [Fact]
    public void AReferencePastTheSheet_IsNotMarked()
    {
        Marks(Assist().References("=A50+K1+B2")).Should().Be("8-10:B2:B2#0");
    }

    [Fact]
    public void ATextNotClaimed_HoldsNoReference()
    {
        Assist().References("A1+B1").Should().BeEmpty();
    }

    [Fact]
    public void AReferenceInsideAText_IsNoReference()
    {
        Marks(Assist().References("=\"A1\"&B1")).Should().Be("6-8:B1:B1#0");
    }

    [Fact]
    public void InPortuguese_TheCulturesSeparatorParts_TheReferences()
    {
        In("pt-PT", () => Marks(Assist().References("=SUM(A1;B2)")).Should().Be("5-7:A1:A1#0 8-10:B2:B2#1"));
    }

    // ---- where a pointed reference goes --------------------------------------------------------

    [Theory]
    [InlineData("=", 1)]
    [InlineData("=SUM(1,2,3,", 11)]
    [InlineData("=B2:B3+", 7)]
    [InlineData("=SUM(", 5)]
    [InlineData("=SUM( ", 6)]
    [InlineData("=-", 2)]
    [InlineData("=1>", 3)]
    [InlineData("=SUM(A1:", 8)]
    [InlineData("=A1:", 4)]
    public void WhereAnOperandMayStart_IsASlot(string text, int caret)
    {
        Assist().ReferenceSlot(text, At(caret)).Should().Be(new CodeRange(At(caret)));
    }

    // ---- where the call the hint explains starts ------------------------------------------------

    [Theory]
    [InlineData("=SUM(", 1)]
    [InlineData("=A1+SUM(1,", 4)]
    [InlineData("=SUM(1,MAX(2", 7)]
    [InlineData("=SUM(1,(2+", 1)]
    [InlineData("=SUM(1,MAX(2)+", 1)]
    public void TheCallTheHintExplains_StartsAtItsName(string text, int start)
    {
        Assist().CallStart(text, At(text.Length)).Should().Be(At(start));
    }

    [Theory]
    [InlineData("=(1+")]
    [InlineData("=A1+")]
    [InlineData("A1+SUM(")]
    [InlineData("=\"SUM(")]
    public void OutsideACall_NoCallStarts(string text)
    {
        Assist().CallStart(text, At(text.Length)).Should().BeNull();
    }

    [Theory]
    [InlineData("=5", 2)]
    [InlineData("=A", 2)]
    [InlineData("=SUM", 4)]
    [InlineData("=B2", 3)]
    [InlineData("=SUM(1,2)", 9)]
    [InlineData("=\"ab", 4)]
    [InlineData("=5%", 3)]
    [InlineData("=SUM(1,2)", 0)]
    [InlineData("A1+", 3)]
    public void WhereNoOperandMayStart_IsNoSlot(string text, int caret)
    {
        Assist().ReferenceSlot(text, At(caret)).Should().BeNull();
    }

    [Fact]
    public void InPortuguese_TheSlotFollowsTheCulturesSeparator_NotTheComma()
    {
        In("pt-PT", () =>
        {
            Assist().ReferenceSlot("=SUM(1;", At(7)).Should().NotBeNull();
            // A comma is pt-PT's decimal separator: `1,` is a number being written.
            Assist().ReferenceSlot("=SUM(1,", At(7)).Should().BeNull();
        });
    }

    // ---- F4 ------------------------------------------------------------------------------------

    [Fact]
    public void TheCycle_GoesRoundTheFourStates_TheReferenceSelectedEachTime()
    {
        var assist = Assist();
        var text = "=A1";
        var selection = new CodeRange(At(3));
        var seen = new List<string>();
        for (var press = 0; press < 4; press++)
        {
            (text, selection) = assist.CycleAnchor(text, selection);
            seen.Add(text + " " + selection.Start.Column + "-" + selection.End.Column);
        }

        seen.Should().Equal("=$A$1 1-5", "=A$1 1-4", "=$A1 1-4", "=A1 1-3");
    }

    [Fact]
    public void ATypedRange_CyclesTheEndAtTheCaret()
    {
        var assist = Assist();
        var text = "=A1:B2";
        var selection = new CodeRange(At(6));
        var seen = new List<string>();
        for (var press = 0; press < 4; press++)
        {
            (text, selection) = assist.CycleAnchor(text, selection);
            seen.Add(text);
        }

        seen.Should().Equal("=A1:$B$2", "=A1:B$2", "=A1:$B2", "=A1:B2");
    }

    [Fact]
    public void TheCaretInsideAReference_CyclesThatOne()
    {
        Assist().CycleAnchor("=A1+B2", new CodeRange(At(5))).Should().Be(("=A1+$B$2", Span(4, 8)));
    }

    [Fact]
    public void TheCaretBetweenALetterAndItsRow_SelectsWhatChanged_SoTypingReplacesIt()
    {
        Assist().CycleAnchor("=A1+B1", new CodeRange(At(2))).Should().Be(("=$A$1+B1", Span(1, 5)));
    }

    [Fact]
    public void ASelection_CyclesEveryReferenceItTouches_AndSelectsThemAll()
    {
        Assist().CycleAnchor("=A1+B2", Span(0, 6)).Should().Be(("=$A$1+$B$2", Span(1, 10)));
    }

    [Fact]
    public void ASelectionOfMixedStates_FollowsTheFirst()
    {
        Assist().CycleAnchor("=A1:$B$2", Span(1, 8)).Should().Be(("=$A$1:$B$2", Span(1, 10)));
    }

    [Fact]
    public void APointedRangePassedAsTheSelection_CyclesWhole()
    {
        Assist().CycleAnchor("=C21:D22", Span(1, 8)).Should().Be(("=$C$21:$D$22", Span(1, 12)));
    }

    [Theory]
    [InlineData("=5", 2)]
    [InlineData("=SUM(1)", 7)]
    [InlineData("A1", 2)]
    [InlineData("=A1+B1", 4)]
    public void NothingToCycle_LeavesTheTextAndTheSelection(string text, int caret)
    {
        Assist().CycleAnchor(text, new CodeRange(At(caret))).Should().Be((text, new CodeRange(At(caret))));
    }

    // ---- completion, through the entry's own session --------------------------------------------

    /// <summary>The entry a cell is typed into, the code engine's over the sheet's language, with the assist's
    /// providers, as the sheet's controller holds it, and <paramref name="typed"/> typed into it a character at a
    /// time.</summary>
    private static CodeEditorController Typed(string typed, FormulaCatalog? catalog = null)
    {
        var assist = Assist(catalog);
        var entry = new CodeEditorController("", new SheetEntryLanguage());
        entry.Completion.Providers.Add(assist.Completion);
        entry.SignatureHelp.Providers.Add(assist.Signatures);
        entry.SignatureHelp.Delay = TimeSpan.Zero;
        foreach (var character in typed) entry.HandleText(character.ToString());
        return entry;
    }

    [Fact]
    public void Co_ListsTheNamesThatStartWithIt_Alphabetically_TheFirstSelected()
    {
        var entry = Typed("=co");

        entry.Completion.IsOpen.Should().BeTrue();
        entry.Completion.Items.Select(match => match.Item.Label)
            .Should().Equal("COLUMN", "COLUMNS", "CONCAT", "CONCATENATE", "COUNT", "COUNTA", "COUNTBLANK", "COUNTIF", "COUNTIFS");
        entry.Completion.Selected.Should().Be(0);

        entry.Completion.Accept().Should().BeTrue();
        entry.Document.Text.Should().Be("=COLUMN(");
    }

    [Fact]
    public void Um_OpensNothing_ForTheListIsByPrefixOnly()
    {
        var entry = Typed("=um");

        entry.Completion.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void AnAppsOwnFunction_IsListed()
    {
        var catalog = Catalog.With(new FormulaFunction("Double", [new FormulaParameter("number")],
            args => SheetValue.FromNumber(args.Number(0) * 2)));

        var entry = Typed("=dou", catalog);

        entry.Completion.Items.Select(match => match.Item.Label).Should().Equal("DOUBLE");
    }

    [Fact]
    public void ANameAfterAnOperand_OrInAText_IsNotCompleted()
    {
        Typed("=1co").Completion.IsOpen.Should().BeFalse();
        Typed("=\"co").Completion.IsOpen.Should().BeFalse();
        Typed("co").Completion.IsOpen.Should().BeFalse();
    }

    // ---- the hint --------------------------------------------------------------------------------

    private static (string Label, string? Active) Hint(string text, int? caret = null)
    {
        var help = Assist().Signatures
            .SignatureHelpAsync(CodeDocument.FromText(text), At(caret ?? text.Length),
                new CodeSignatureContext(CodeSignatureTrigger.Invoked), CancellationToken.None)
            .Result;
        if (help is null) return ("", null);
        var signature = help.Signatures[help.ActiveSignature];
        var active = help.ActiveParameter;
        return (signature.Label, active >= 0 && active < signature.Parameters.Count ? signature.Parameters[active].Label : null);
    }

    [Theory]
    [InlineData("=SUM(", "SUM(number1, [number2], ...)", "number1")]
    [InlineData("=SUM(1,", "SUM(number1, [number2], ...)", "[number2]")]
    [InlineData("=SUM(1,2,", "SUM(..., [number3], [number4], ...)", "[number3]")]
    [InlineData("=SUM(1,2,3,", "SUM(..., [number4], [number5], ...)", "[number4]")]
    [InlineData("=SUM(1,2,3,4,", "SUM(..., [number5], [number6], ...)", "[number5]")]
    public void SumsLabel_AtArgumentsZeroToFour(string text, string label, string active)
    {
        Hint(text).Should().Be((label, active));
    }

    [Theory]
    [InlineData("=SUMIFS(", "SUMIFS(sum_range, criteria_range1, criteria1, ...)", "sum_range")]
    [InlineData("=SUMIFS(A1,B1,", "SUMIFS(sum_range, criteria_range1, criteria1, ...)", "criteria1")]
    [InlineData("=SUMIFS(A1,B1,1,", "SUMIFS(..., criteria_range2, criteria2, ...)", "criteria_range2")]
    [InlineData("=SUMIFS(A1,B1,1,C1,", "SUMIFS(..., criteria_range2, criteria2, ...)", "criteria2")]
    [InlineData("=COUNTIFS(A1,1,B1,1,", "COUNTIFS(..., criteria_range3, criteria3, ...)", "criteria_range3")]
    public void ParametersThatRepeatTogether_AreHintedInPairs(string text, string label, string active)
    {
        Hint(text).Should().Be((label, active));
    }

    [Fact]
    public void AnOptionalParameter_IsInBrackets_AndNoRepeatAddsNoEllipsis()
    {
        Hint("=IF(1,").Should().Be(("IF(logical_test, value_if_true, [value_if_false])", "value_if_true"));
    }

    [Fact]
    public void TheInnermostCall_IsHinted_AndAGroupIsNoCall()
    {
        Hint("=SUM(1,IF(").Should().Be(("IF(logical_test, value_if_true, [value_if_false])", "logical_test"));
        Hint("=SUM(1,(2+").Should().Be(("SUM(number1, [number2], ...)", "[number2]"));
        Hint("=SUM(1,IF(1,2,3),").Should().Be(("SUM(..., [number3], [number4], ...)", "[number3]"));
    }

    [Fact]
    public void TheHint_FollowsTheCaret()
    {
        Hint("=SUM(1,2)", 8).Active.Should().Be("[number2]");
        Hint("=SUM(1,2)", 6).Active.Should().Be("number1");
        Hint("=SUM(1,2)", 9).Label.Should().BeEmpty("past the call's closing parenthesis there is no call");
    }

    [Fact]
    public void AFunctionTheCatalogueDoesNotHold_IsNotHinted()
    {
        Hint("=NOPE(1,").Label.Should().BeEmpty();
    }

    [Fact]
    public void InPortuguese_TheHintIsWrittenWithTheCulturesSeparator()
    {
        In("pt-PT", () =>
        {
            Hint("=SUM(1;").Should().Be(("SUM(number1; [number2]; ...)", "[number2]"));
            Assist().Signatures.SignatureRetriggerCharacters.Should().Equal(';');
        });
    }

    [Fact]
    public void TheHintOpensAsTheParenthesisIsTyped_AndMovesWithTheSeparator()
    {
        var entry = Typed("=SUM(");
        entry.SignatureHelp.IsOpen.Should().BeTrue();
        entry.SignatureHelp.Signature!.Label.Should().Be("SUM(number1, [number2], ...)");
        entry.SignatureHelp.ActiveParameter.Should().Be(0);

        entry.HandleText("1");
        entry.HandleText(",");

        entry.SignatureHelp.ActiveParameter.Should().Be(1);
    }
}
