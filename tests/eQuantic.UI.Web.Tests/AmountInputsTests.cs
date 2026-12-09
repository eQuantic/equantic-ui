using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="MoneyInput"/>, <see cref="NumberInput"/> and <see cref="Currency"/> on the server's side (#1764):
/// how an amount is written and read in the culture, what is handed on, and what the field says. .NET is the
/// oracle for <see cref="Currency.Format"/> (its <c>C</c> with a copy of the culture's format whose symbol and
/// digits are the currency's), and the same C# runs in the browser, transpiled, against the fixture
/// <see cref="AmountInputsFixtureTests"/> writes from these drivers (amount-inputs.spec.ts).
/// </summary>
public class AmountInputsTests
{
    public static readonly string[] Cultures =
        ["", "en", "en-US", "pt-PT", "pt-BR", "de-DE", "de-AT", "de-CH", "nl-NL", "fr-FR", "ja-JP"];

    public static TheoryData<string> AllCultures()
    {
        var data = new TheoryData<string>();
        foreach (var culture in Cultures) data.Add(culture);
        return data;
    }

    // ---- Currency.Format, against .NET's own C ------------------------------------------------------

    [Theory]
    [MemberData(nameof(AllCultures))]
    public void AnAmount_IsWrittenAsDotNetsCurrencyFormat_WithTheCurrencysSymbolAndDigits(string culture)
    {
        foreach (var currency in new[] { Currency.Euro, Currency.UsDollar, Currency.Yen, Currency.SwissFranc })
        {
            foreach (var amount in new long[] { 0, 5, 1250, 123450, -123450, 123456789012, -1 })
            {
                var asked = new CultureInfo(culture);
                var format = (NumberFormatInfo)asked.NumberFormat.Clone();
                format.CurrencySymbol = currency.Symbol;
                format.CurrencyDecimalDigits = currency.MinorDigits;
                var expected = currency.ToMajor(amount).ToString("C", format);

                AmountDriver.Under(culture, () => currency.Format(amount))
                    .Should().Be(expected, "{0} of {1} in '{2}'", amount, currency.Code, culture);
            }
        }
    }

    [Fact]
    public void TheBriefsExamples()
    {
        AmountDriver.Under("pt-PT", () => Currency.Euro.Format(1250)).Should().Be("12,50 €");
        AmountDriver.Under("en", () => Currency.Euro.Format(1250)).Should().Be("€12.50");
    }

    [Fact]
    public void ToMinor_RefusesMoreDigitsThanTheCurrencyHas_AndWhatALongCannotHold()
    {
        Currency.Euro.ToMinor(12.5m).Should().Be(1250);
        Currency.Euro.ToMinor(12.505m).Should().BeNull();
        Currency.Yen.ToMinor(12.5m).Should().BeNull();
        Currency.Euro.ToMinor(-0.01m).Should().Be(-1);
        Currency.Euro.ToMinor(decimal.MaxValue).Should().BeNull();
        Currency.Euro.ToMajor(1250).Should().Be(12.50m);
    }

    // ---- MoneyInput ----------------------------------------------------------------------------------

    [Fact]
    public void AtRest_TheAmountIsGrouped_WithTheSymbolOnTheCulturesSide()
    {
        var pt = AmountDriver.Money("pt-PT", 123450, Currency.Euro);
        pt.Observe().Should().BeEquivalentTo(new { Value = "1\u00A0234,50", Prefix = (string?)null, Suffix = "€", Name = "Price (€)" },
            options => options.ExcludingMissingMembers());

        var en = AmountDriver.Money("en", 123450, Currency.Euro);
        en.Observe().Should().BeEquivalentTo(new { Value = "1,234.50", Prefix = "€", Suffix = (string?)null },
            options => options.ExcludingMissingMembers());

        AmountDriver.Money("en", 1235, Currency.Yen).Observe().Value.Should().Be("1,235");
    }

    /// <summary>Taking the focus rewrites nothing: a value written under a pointer's press moves the browser's
    /// caret to the end, so the text the person clicked into is the text they edit.</summary>
    [Fact]
    public void TakingTheFocus_RewritesNothing_AndLeavingGroupsWhatWasTyped()
    {
        var field = AmountDriver.Money("pt-PT", 123450, Currency.Euro);
        field.Focus(true);
        field.Observe().Value.Should().Be("1\u00A0234,50");
        field.Type("1234,5");
        field.Observe().Value.Should().Be("1234,5");
        field.Focus(false);
        field.Observe().Value.Should().Be("1\u00A0234,50");
    }

    [Fact]
    public void AGroupedAmountEdited_IsStillRead()
    {
        // Deleting a digit of 1,234.50 leaves a group out of place, which the culture's grouping still reads.
        var field = AmountDriver.Money("en", 123450, Currency.Euro);
        field.Type("1,23.50");
        field.Handed.Should().Equal([12350L]);
    }

    [Fact]
    public void TheEntry_IsOfTheDecimalKind()
    {
        AmountDriver.Money("en", null, Currency.Euro, min: 0).Entry().Kind.Should().Be(TextEntryKind.Decimal);
        AmountDriver.Number("en", null, "days", min: 0).Entry().Kind.Should().Be(TextEntryKind.Number);
    }

    public static TheoryData<string, string, long?> Readings => new()
    {
        // The device's separator, which a phone's decimal keypad shows whatever the page's culture.
        { "pt-PT", "12.5", 1250 },
        { "en", "12,5", 1250 },
        { "pt-PT", "12,5", 1250 },
        { "en", "12.50", 1250 },
        // A thousand in English, never 1.234 euros; en's 12,50 is twelve and a half, never 1250.
        { "en", "1,234", 123400 },
        { "en", "1,234.50", 123450 },
        { "pt-BR", "1.234,50", 123450 },
        { "pt-BR", "1.234", 123400 },
        { "de-DE", "1.234,5", 123450 },
        { "en", "-3.5", -350 },
        { "en", "  7  ", 700 },
    };

    [Theory]
    [MemberData(nameof(Readings))]
    public void WhatIsTyped_IsReadInTheCulture_AndHandedOn(string culture, string typed, long? amount)
    {
        var field = AmountDriver.Money(culture, null, Currency.Euro);
        field.Type(typed);
        field.Handed.Should().Equal([amount]);
        field.Observe().Invalid.Should().BeFalse();
    }

    [Theory]
    [InlineData("pt-PT", "1,234")]   // three fraction digits of a euro: no amount
    [InlineData("en", "12.505")]
    [InlineData("en", "abc")]
    [InlineData("en", "1.2.3")]
    public void TextThatIsNoAmount_IsNotHandedOn_AndTheFieldSaysWhatItWants(string culture, string typed)
    {
        var field = AmountDriver.Money(culture, 500, Currency.Euro);
        field.Type(typed);
        field.Handed.Should().BeEmpty();
        var seen = field.Observe();
        seen.Invalid.Should().BeTrue();
        seen.Caption.Should().Be(AmountDriver.Under(culture, () => SdkStrings.AmountExpected(culture == "en" ? "12.50" : "12,50")));
        // Leaving keeps the text, for the reader to correct.
        field.Focus(false);
        field.Observe().Value.Should().Be(typed);
    }

    [Fact]
    public void AnAmountOutsideTheRange_IsNotHandedOn_AndTheFieldNamesTheRange()
    {
        var least = AmountDriver.Money("pt-PT", null, Currency.Euro, min: 1000);
        least.Type("5");
        least.Handed.Should().BeEmpty();
        least.Observe().Caption.Should().Be("Enter at least 10,00 €");

        var both = AmountDriver.Money("en", null, Currency.Euro, min: 0, max: 10000);
        both.Type("200");
        both.Observe().Caption.Should().Be("Enter a value from €0.00 to €100.00");
        both.Type("99.99");
        both.Handed.Should().Equal([9999L]);
        both.Observe().Invalid.Should().BeFalse();
    }

    [Fact]
    public void EmptyingTheField_HandsOnNull_AndIsNoError()
    {
        var field = AmountDriver.Money("en", 1250, Currency.Euro);
        field.Type("");
        field.Handed.Should().Equal([(long?)null]);
        field.Observe().Invalid.Should().BeFalse();
    }

    [Fact]
    public void TheAppsError_IsShownInsteadOfTheFields()
    {
        var field = AmountDriver.Money("en", null, Currency.Euro, error: "Required");
        field.Type("abc");
        field.Observe().Caption.Should().Be("Required");
    }

    /// <summary>The buffer outlives a parent that hands back what was typed or leaves the amount where it
    /// was, and goes when the app moves the amount somewhere the buffer does not say (a form reset).</summary>
    [Fact]
    public void WhatIsTyped_OutlivesARebuild_UntilTheAppMovesTheAmount()
    {
        var field = AmountDriver.Money("pt-PT", null, Currency.Euro);
        field.Type("12,5");
        field.Adopt(1250);
        field.Observe().Value.Should().Be("12,5", "the parent handed back what was typed: no reformatting under the caret");

        field.Type("12,5x");
        field.Adopt(1250);
        field.Observe().Value.Should().Be("12,5x", "the amount did not move, so the half-typed text stays");

        field.Adopt(null);
        field.Observe().Value.Should().Be("", "the app reset the amount");
    }

    [Fact]
    public void ADisabledField_TakesNoTyping()
    {
        var field = AmountDriver.Money("en", 1250, Currency.Euro, disabled: true);
        field.Render().Attributes.Should().NotBeNull();
        var input = AmountDriver.Walk(field.Render()).Single(n => n.Tag == "input");
        input.Attributes.Should().ContainKey("disabled");
    }

    // ---- NumberInput ---------------------------------------------------------------------------------

    [Fact]
    public void ANumber_CarriesItsUnit_AndIsHandedOnInsideItsRange()
    {
        var days = AmountDriver.Number("pt-PT", 3, "dias", min: 1, max: 30);
        days.Observe().Should().BeEquivalentTo(new { Value = "3", Suffix = "dias", Name = "Price (dias)" },
            options => options.ExcludingMissingMembers());

        days.Type("45");
        days.Handed.Should().BeEmpty();
        days.Observe().Caption.Should().Be("Enter a value from 1 dias to 30 dias");

        days.Type("12");
        days.Handed.Should().Equal([12]);

        days.Type("2,5");
        days.Observe().Caption.Should().Be("Enter a whole number, such as 12");

        days.Type("");
        days.Handed.Should().Equal([12, (int?)null]);
    }

    [Fact]
    public void ALargeNumber_IsGroupedAtRest()
    {
        var grams = AmountDriver.Number("en", 12500, "g");
        grams.Observe().Value.Should().Be("12,500");
        grams.Focus(true);
        grams.Observe().Value.Should().Be("12,500");
        grams.Type("1500");
        grams.Handed.Should().Equal([1500]);
        // No group separator is read: English's 2,5 would be twenty-five.
        grams.Type("2,5");
        grams.Handed.Should().Equal([1500]);
        grams.Observe().Invalid.Should().BeTrue();
    }

    // ---- A sign below zero (#2077) ----------------------------------------------------------------------

    /// <summary>
    /// The keyboard follows what the field takes: a field whose minimum is zero or more keeps the pad, and every
    /// other one takes a negative value, so a phone opens a keyboard with the minus, since an iPhone's digits and
    /// decimal pads have none (#2077, #2115). With no minimum the field hands on a negative value, and one whose
    /// maximum is below zero takes nothing else, so both take a sign. <c>Min is &lt; 0</c> (no minimum keeps the
    /// pad), <c>Min &lt; 0 || Max &lt; 0</c> (it still does) and <c>Min is not &gt; 0</c> (a minimum of zero
    /// takes a sign), the readings a hurried fix would take, each fail here.
    /// </summary>
    [Fact]
    public void TheKeyboardFollowsWhatTheFieldTakes_OnlyAMinimumOfZeroOrMoreKeepsThePad()
    {
        AmountDriver.Money("pt-PT", null, Currency.Euro, min: -100000).Entry().Kind.Should().Be(TextEntryKind.SignedDecimal);
        AmountDriver.Money("pt-PT", null, Currency.Euro, min: -1).Observe().Keyboard.Should().Be("text");
        AmountDriver.Money("pt-PT", null, Currency.Euro).Observe().Keyboard.Should().Be("text", "with no minimum it hands on a negative amount");
        AmountDriver.Money("pt-PT", null, Currency.Euro, max: -1).Observe().Keyboard.Should().Be("text", "below zero is all it takes");
        AmountDriver.Money("pt-PT", null, Currency.Euro, min: 0).Observe().Keyboard.Should().Be("decimal");
        AmountDriver.Money("pt-PT", null, Currency.Euro, min: 500, max: 1000).Entry().Kind.Should().Be(TextEntryKind.Decimal);

        AmountDriver.Number("pt-PT", null, "°C", min: -10).Entry().Kind.Should().Be(TextEntryKind.SignedNumber);
        AmountDriver.Number("pt-PT", null, "°C", min: -1).Observe().Keyboard.Should().Be("text");
        AmountDriver.Number("pt-PT", null, "°C").Observe().Keyboard.Should().Be("text", "with no minimum it hands on a negative number");
        AmountDriver.Number("pt-PT", null, "°C", max: -1).Observe().Keyboard.Should().Be("text", "below zero is all it takes");
        AmountDriver.Number("pt-PT", null, "dias", min: 0).Observe().Keyboard.Should().Be("numeric");
        AmountDriver.Number("pt-PT", null, "dias", min: 1, max: 30).Entry().Kind.Should().Be(TextEntryKind.Number);
    }

    /// <summary>With no minimum a negative value is handed on, so the keyboard that cannot type one was the field
    /// contradicting itself (#2115).</summary>
    [Fact]
    public void WithNoMinimum_ANegativeValueIsHandedOn_AndItsKeyboardHasTheMinus()
    {
        var balance = AmountDriver.Money("pt-PT", null, Currency.Euro);
        balance.Type("-12,5");
        balance.Handed.Should().Equal([-1250L]);
        balance.Observe().Keyboard.Should().Be("text");

        var offset = AmountDriver.Number("pt-PT", null, "dias");
        offset.Type("-3");
        offset.Handed.Should().Equal([-3L]);
        offset.Observe().Keyboard.Should().Be("text");
    }

    /// <summary>The Euribor of 2020 and an adjustment in Portugal: what the issue could not type on an iPhone.</summary>
    [Fact]
    public void ANegativeAmountAndANegativeNumber_AreTypedAndHandedOn()
    {
        var adjustment = AmountDriver.Money("pt-PT", null, Currency.Euro, min: -100000, max: 100000);
        adjustment.Type("-0,5");
        adjustment.Handed.Should().Equal([-50L]);
        adjustment.Observe().Invalid.Should().BeFalse();

        var offset = AmountDriver.Number("pt-PT", null, "°C", min: -10, max: 40);
        offset.Type("-5");
        offset.Handed.Should().Equal([-5L]);
        offset.Type("-15");
        offset.Handed.Should().Equal([-5L]);
        offset.Observe().Invalid.Should().BeTrue();
    }
}
