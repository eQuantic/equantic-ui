using System.Globalization;
using eQuantic.UI.Masking;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// A <see cref="MaskFormatter"/> remembers what it showed (#1972): a run of typing is one step, a paste is its own, a
/// new step drops the redo branch, the history keeps at most 100 steps, and a text the formatter did not write (a form
/// reset, a page that rewrote it) clears it.
/// </summary>
public class MaskFormatterHistoryTests
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    private static TextEditingValue Type(MaskFormatter formatter, TextEditingValue value, string text)
    {
        foreach (var ch in text)
            value = formatter.Format(value, new TextEdit(value.SelectionStart, value.SelectionEnd, ch.ToString(), TextEditKind.Typed));
        return value;
    }

    private static T InBrazil<T>(Func<T> run)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = Brazil;
        try
        {
            return run();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void UndoAPaste_TakesBackThePasteThenTheRunOfTyping() => InBrazil(() =>
    {
        var formatter = new MaskFormatter("000.000.000-00");
        var typed = Type(formatter, new TextEditingValue("", 0, 0), "123");
        var pasted = formatter.Format(typed, new TextEdit(3, 3, "45678901", TextEditKind.Pasted));
        pasted.Text.Should().Be("123,456,789-01");

        var first = formatter.Command(pasted, TextCommand.Undo);
        first.Should().Be(TextEditingValue.Collapsed("123", 3), "the paste is one step");
        var second = formatter.Command(first!.Value, TextCommand.Undo);
        second.Should().Be(new TextEditingValue("", 0, 0), "and the three digits typed one after another are one more");
        formatter.Command(second!.Value, TextCommand.Undo).Should().Be(second.Value, "nothing is left to undo");

        formatter.Command(second.Value, TextCommand.Redo).Should().Be(TextEditingValue.Collapsed("123", 3));
        return 0;
    });

    [Fact]
    public void AValueFromOutside_IsNotUndone() => InBrazil(() =>
    {
        var formatter = new MaskFormatter("000.000.000-00");
        Type(formatter, new TextEditingValue("", 0, 0), "123");
        var reset = new TextEditingValue("", 0, 0);
        formatter.Format(reset, new TextEdit(0, 0, "", TextEditKind.DeletedBackward)).Should().Be(reset);
        return formatter.Command(reset, TextCommand.Undo);
    }).Should().Be(new TextEditingValue("", 0, 0), "the page took the text away, and undo never brings it back");

    [Fact]
    public void AReset_IsNotUndone_EvenAfterTheFieldIsTypedInAgain() => InBrazil(() =>
    {
        var formatter = new MaskFormatter("000.000.000-00");
        Type(formatter, new TextEditingValue("", 0, 0), "123");
        var four = Type(formatter, new TextEditingValue("", 0, 0), "4");
        var back = formatter.Command(four, TextCommand.Undo);
        back.Should().Be(new TextEditingValue("", 0, 0), "what was typed after the reset is undone");
        return formatter.Command(back!.Value, TextCommand.Undo);
    }).Should().Be(new TextEditingValue("", 0, 0), "and nothing from before it");

    [Fact]
    public void ANewStep_DropsTheRedoBranch() => InBrazil(() =>
    {
        var formatter = new MaskFormatter("000.000.000-00");
        var typed = Type(formatter, new TextEditingValue("", 0, 0), "12");
        var undone = formatter.Command(typed, TextCommand.Undo)!.Value;
        var other = Type(formatter, undone, "9");
        other.Text.Should().Be("9");
        return formatter.Command(other, TextCommand.Redo);
    }).Should().Be(TextEditingValue.Collapsed("9", 1), "the future not taken stops existing once something else is typed");

    [Fact]
    public void ACaretMovedElsewhere_EndsTheRunOfTyping() => InBrazil(() =>
    {
        var formatter = new MaskFormatter("000.000.000-00");
        var typed = Type(formatter, new TextEditingValue("", 0, 0), "123");
        var moved = Type(formatter, TextEditingValue.Collapsed(typed.Text, 0), "9");
        moved.Text.Should().Be("912,3");
        return formatter.Command(moved, TextCommand.Undo);
    }).Should().Be(TextEditingValue.Collapsed("123", 0), "typing after the caret moved is a step of its own");

    [Fact]
    public void TheHistory_KeepsAHundredSteps() => InBrazil(() =>
    {
        var formatter = new MaskFormatter("0");
        var value = new TextEditingValue("", 0, 0);
        for (var i = 0; i < 120; i++)
        {
            value = formatter.Format(new TextEditingValue(value.Text, 0, value.Text.Length),
                new TextEdit(0, value.Text.Length, (i % 10).ToString(CultureInfo.InvariantCulture), TextEditKind.Pasted));
        }
        var undone = 0;
        while (formatter.Command(value, TextCommand.Undo) is { } previous && previous != value)
        {
            value = previous;
            undone++;
        }
        return undone;
    }).Should().Be(MaskHistory.Limit);
}
