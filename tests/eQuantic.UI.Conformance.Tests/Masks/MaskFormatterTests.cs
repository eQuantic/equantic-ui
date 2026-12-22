using System.ComponentModel;
using System.Globalization;
using eQuantic.UI.Masking;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// <see cref="MaskFormatter"/> answers a text entry's edits as <c>MaskedTextBox</c> edits (#1972): the spec's scenarios,
/// the values it reads from a text, and seeded sessions of 2,000 edits on every mask of the corpus, each edit asked of
/// winforms' composites over .NET's real <see cref="MaskedTextProvider"/> too.
/// </summary>
public class MaskFormatterTests
{
    private static T InCulture<T>(string culture, Func<T> run)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            return run();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>Types <paramref name="text"/> one edit per character at the caret, from an empty field or
    /// <paramref name="from"/>.</summary>
    private static TextEditingValue Typed(MaskFormatter formatter, string text, TextEditingValue? from = null)
    {
        var value = from ?? new TextEditingValue("", 0, 0);
        foreach (var ch in text)
            value = formatter.Format(value, new TextEdit(value.SelectionStart, value.SelectionEnd, ch.ToString(), TextEditKind.Typed));
        return value;
    }

    [Theory]
    [InlineData("000.000.000-00", "pt-BR", "12345678901", "123,456,789-01")]
    [InlineData(@"000\.000\.000-00", "pt-BR", "12345678901", "123.456.789-01")]
    [InlineData("00/00/0000", "pt-BR", "28112026", "28/11/2026")]
    [InlineData("00/00/0000", "de-DE", "28112026", "28.11.2026")]
    [InlineData("$999,999.00", "en-US", "12345678", "$123,456.78")]
    [InlineData("$999,999.00", "pt-BR", "12345678", "R$123.456,78")]
    [InlineData("$999,999.00", "de-DE", "12345678", "\u20AC123.456,78")]
    [InlineData(">LL-0000", "pt-BR", "ab1234", "AB-1234")]
    [InlineData("00:00", "fi-FI", "1230", "12.30")]
    public void AMask_IsReadInTheCulture(string mask, string culture, string typed, string text) =>
        InCulture(culture, () => Typed(new MaskFormatter(mask), typed).Text).Should().Be(text);

    [Fact]
    public void TheCaret_SkipsALiteralOnTheNextCharacter() => InCulture("pt-BR", () =>
    {
        var formatter = new MaskFormatter("000.000.000-00");
        var three = Typed(formatter, "123");
        three.Should().Be(TextEditingValue.Collapsed("123", 3), "the caret stands before the separator after the third digit");
        Typed(formatter, "4", three).Should().Be(TextEditingValue.Collapsed("123,4", 5), "and the fourth lands after it");
        return 0;
    });

    [Fact]
    public void ABackspace_OverALiteral_MovesTheCaretAndRemovesNothing() => InCulture("pt-BR", () =>
    {
        var formatter = new MaskFormatter("000.000.000-00");
        var full = TextEditingValue.Collapsed("123,456,789-01", 4);
        var first = formatter.Format(full, new TextEdit(3, 4, "", TextEditKind.DeletedBackward));
        first.Should().Be(TextEditingValue.Collapsed("123,456,789-01", 3));
        formatter.Format(first, new TextEdit(2, 3, "", TextEditKind.DeletedBackward))
            .Should().Be(TextEditingValue.Collapsed("124,567,890-1", 2), "what follows shifts left over the literal");
        return 0;
    });

    [Fact]
    public void ADelete_AtALiteral_StepsOverIt() => InCulture("pt-BR", () =>
        new MaskFormatter("000.000.000-00").Format(TextEditingValue.Collapsed("123,456,789-01", 3),
            new TextEdit(3, 4, "", TextEditKind.DeletedForward))).Should().Be(TextEditingValue.Collapsed("123,456,789-01", 4));

    [Fact]
    public void APaste_TheMaskCannotHoldWhole_KeepsWhatFits() => InCulture("pt-BR", () =>
        new MaskFormatter("000.000.000-00").Format(new TextEditingValue("", 0, 0),
            new TextEdit(0, 0, "1234567890199", TextEditKind.Pasted)).Text).Should().Be("123,456,789-01");

    [Fact]
    public void APaste_WithSpaces_EmptiesAPositionPerSpace() => InCulture("pt-BR", () =>
    {
        var formatter = new MaskFormatter("(00) 00000-0000");
        var full = formatter.Fit("11987654321");
        return formatter.Format(new TextEditingValue(full, 0, full.Length), new TextEdit(0, full.Length, "+55 11 98765-4321", TextEditKind.Pasted)).Text;
    }).Should().Be("(55)  11 9-8765", "the provider holds (55) _11_9-8765, and the field shows a space for an empty position");

    [Fact]
    public void Overtyping_ReplacesWithoutShifting() => InCulture("pt-BR", () =>
    {
        var formatter = new MaskFormatter("000.000.000-00", insertKeyMode: InsertKeyMode.Overwrite);
        formatter.Overwriting.Should().BeTrue();
        var nine = formatter.Format(TextEditingValue.Collapsed("123,456,789-01", 0), new TextEdit(0, 0, "9", TextEditKind.Typed));
        nine.Should().Be(TextEditingValue.Collapsed("923,456,789-01", 1));
        return formatter.Format(TextEditingValue.Collapsed(nine.Text, 3), new TextEdit(3, 3, "8", TextEditKind.Typed));
    }).Should().Be(TextEditingValue.Collapsed("923,856,789-01", 5));

    [Fact]
    public void Inserting_IntoAFullField_ChangesNothing() => InCulture("pt-BR", () =>
    {
        var current = TextEditingValue.Collapsed("12345-678", 0);
        return new MaskFormatter("00000-000").Format(current, new TextEdit(0, 0, "9", TextEditKind.Typed)) == current;
    }).Should().BeTrue("a refused edit answers the field's state itself");

    [Fact]
    public void TheOverwriteToggle_IsTakenOnlyByTheDefaultMode() => InCulture("pt-BR", () =>
    {
        var current = TextEditingValue.Collapsed("12", 1);
        var toggled = new MaskFormatter("00000-000");
        toggled.Command(current, TextCommand.ToggleOverwrite).Should().Be(current);
        toggled.Overwriting.Should().BeTrue();
        toggled.Command(current, TextCommand.ToggleOverwrite);
        toggled.Overwriting.Should().BeFalse();
        new MaskFormatter("00000-000", insertKeyMode: InsertKeyMode.Insert).Command(current, TextCommand.ToggleOverwrite)
            .Should().Be(current);
        new MaskFormatter("00000-000", insertKeyMode: InsertKeyMode.Insert).Overwriting.Should().BeFalse();
        return 0;
    });

    [Fact]
    public void ARawValue_FillsTheMask_AndReadsBothWays() => InCulture("pt-BR", () =>
    {
        var formatter = new MaskFormatter("000.000.000-00");
        var fitted = formatter.Fit("12345678901");
        fitted.Should().Be("123,456,789-01");
        formatter.Fit("123,456,789-01").Should().Be(fitted, "the formatted text fills it as the raw value does");
        var shorter = formatter.Format(TextEditingValue.Collapsed(fitted, 14), new TextEdit(13, 14, "", TextEditKind.DeletedBackward));
        shorter.Text.Should().Be("123,456,789-0");
        return formatter.Read(shorter.Text);
    }).Should().Be(new MaskedText("1234567890", "123,456,789-0", false, false));

    [Fact]
    public void AnOptionalGap_SurvivesTheRoundTrip() => InCulture("pt-BR", () =>
    {
        var formatter = new MaskFormatter("(99) 9999-9999");
        var read = formatter.Read("(1 ) 2345-678");
        read.Should().Be(new MaskedText("1 2345678", "(1 ) 2345-678", true, false));
        return formatter.Fit(read.Value);
    }).Should().Be("(1 ) 2345-678");

    [Fact]
    public void IsLiteral_NamesTheMasksOwnCharacters() => InCulture("pt-BR", () =>
    {
        var formatter = new MaskFormatter("$999,999.00");
        return Enumerable.Range(0, 12).Select(i => formatter.IsLiteral("R$123.456,78", i) ? 'L' : 'e').ToArray();
    }).Should().Equal("LLeeeLeeeLee".ToCharArray());

    /// <summary>A typed edit with no text, as a cancelled composition commits, types nothing: at a caret it changes
    /// nothing, and over a range it replaces the range with nothing, as a paste of nothing does.</summary>
    [Fact]
    public void ATypedEditOfNothing_TypesNothing() => InCulture("pt-BR", () =>
    {
        var formatter = new MaskFormatter("000.000.000-00");
        var atCaret = TextEditingValue.Collapsed("123", 1);
        formatter.Format(atCaret, new TextEdit(1, 1, "", TextEditKind.Typed)).Should().Be(atCaret,
            "nothing was typed, and no character after the caret is deleted");
        var range = new TextEditingValue("123,456", 1, 5);
        var replaced = formatter.Format(range, new TextEdit(1, 5, "", TextEditKind.Typed));
        replaced.Should().Be(new MaskFormatter("000.000.000-00").Format(range, new TextEdit(1, 5, "", TextEditKind.Pasted)));
        return replaced;
    }).Should().Be(TextEditingValue.Collapsed("156", 1));

    /// <summary>A command the formatter takes and refuses answers the field as it is, never null: null tells the
    /// host the formatter does not take the command, and the host's own undo or overwrite would then bypass the
    /// mask.</summary>
    [Fact]
    public void ARefusedCommand_AnswersTheFieldAsItIs() => InCulture("pt-BR", () =>
    {
        var current = TextEditingValue.Collapsed("12", 1);
        new MaskFormatter("00000-000", insertKeyMode: InsertKeyMode.Insert).Command(current, TextCommand.ToggleOverwrite)
            .Should().Be(current, "an insert-only mask refuses the overwrite toggle");
        new MaskFormatter("00000-000", insertKeyMode: InsertKeyMode.Overwrite).Command(current, TextCommand.ToggleOverwrite)
            .Should().Be(current, "an overwrite-only mask refuses it too");
        var fresh = new MaskFormatter("00000-000");
        fresh.Command(current, TextCommand.Undo).Should().Be(current, "an empty history refuses undo");
        fresh.Command(current, TextCommand.Redo).Should().Be(current, "and redo");
        return fresh.Command(current, (TextCommand)99);
    }).Should().BeNull("a command it does not handle at all is the host's");

    [Fact]
    public void AnEmptyMask_IsRefusedAsDotNetRefusesIt() =>
        FluentActions.Invoking(() => new MaskFormatter("")).Should().Throw<ArgumentException>();

    [Fact]
    public void AMask_IsNoProse() => new MaskFormatter("0000").Prose.Should().BeFalse();

    public static IEnumerable<object[]> SessionMasks() => MaskSession.CorpusMasks().Select(m => new object[] { m.Mask, m.Culture });

    /// <summary>
    /// 2,000 seeded edits per mask, each asked of winforms' composites over .NET's provider as <c>MaskedTextBox</c> is
    /// handed it (a Backspace at the caret where it was pressed, a selection as it was), and compared with what the
    /// formatter answered: the text it shows and the selection, cut to that text. After a command the composites start
    /// again from the text the formatter answered.
    /// </summary>
    [Theory]
    [MemberData(nameof(SessionMasks))]
    public void ASeededSession_EditsAsMaskedTextBox(string mask, string culture)
    {
        var steps = new MaskSession(mask, culture, MaskSession.SeedOf(mask, culture)).Run(2000);
        var overwrite = false;
        var box = Box(mask, culture, "");
        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            if (step.Command is { } command)
            {
                if (command == TextCommand.ToggleOverwrite && step.Answer is not null) overwrite = !overwrite;
                box = Box(mask, culture, (step.Answer ?? step.Current).Text);
                continue;
            }

            var edit = step.Edit!.Value;
            var current = step.Current;
            box.SelectionStart = current.SelectionStart;
            box.SelectionLength = current.SelectionEnd - current.SelectionStart;
            switch (edit.Kind)
            {
                case TextEditKind.Typed:
                    foreach (var ch in edit.Text) box.Type(ch, overwrite, _ => { });
                    break;
                case TextEditKind.Pasted:
                    box.Paste(edit.Text, _ => { });
                    break;
                default:
                    box.Delete(edit.Kind == TextEditKind.DeletedForward, _ => { });
                    break;
            }

            var text = Drawn(box.Provider);
            var start = Math.Min(box.SelectionStart, text.Length);
            var end = Math.Min(box.SelectionStart + box.SelectionLength, text.Length);
            var answer = step.Answer!.Value;
            $"{answer.Text}|{answer.SelectionStart}|{answer.SelectionEnd}".Should().Be($"{text}|{start}|{end}",
                $"step {i} of {mask} in {culture}, {edit} on {current}, edits as MaskedTextBox does");
        }
    }

    private static MaskedTextBoxComposites Box(string mask, string culture, string text)
    {
        var provider = ProviderSubject.Make(mask, culture, MaskOptions.None);
        for (var position = 0; position < text.Length && position < provider.Length; position++)
            if (provider.IsEditPosition(position)) provider.Replace(text[position], position);
        return new MaskedTextBoxComposites(provider);
    }

    private static string Drawn(MaskedTextProvider provider)
    {
        var last = provider.LastAssignedPosition;
        return last < 0 ? "" : provider.ToString(true, false, true, 0, last + 1);
    }
}
