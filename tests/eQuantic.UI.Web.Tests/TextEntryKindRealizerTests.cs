using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What a <see cref="TextEntry"/>'s kind says to the browser on the server's side (#1761): the keyboard a
/// phone opens, the autofill offered and that a value is not prose, and a <see cref="TextInput"/>'s prefix and
/// suffix. Cross-pinned by text-input.spec.ts, which lowers the same entries in the browser's twin, and by the
/// component parity fixture.
/// </summary>
public class TextEntryKindRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static HtmlNode Input(TextEntry entry) => WebRealizer.Lower(entry, Theme).Render().Children[0];

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    private static string Text(HtmlNode span) =>
        span.Children.FirstOrDefault(c => c.Tag == "#text")?.TextContent ?? "";

    public static TheoryData<TextEntryKind, string, string?, string?> Kinds => new()
    {
        { TextEntryKind.Email, "text", "email", "email" },
        { TextEntryKind.Phone, "tel", "tel", "tel" },
        { TextEntryKind.Url, "text", "url", "url" },
        { TextEntryKind.Number, "text", "numeric", null },
        { TextEntryKind.Decimal, "text", "decimal", null },
        // No inputmode opens a pad with a minus on an iPhone: a signed number asks for the text keyboard (#2077).
        { TextEntryKind.SignedNumber, "text", "text", null },
        { TextEntryKind.SignedDecimal, "text", "text", null },
    };

    /// <summary>Derived, never listed: every kind but prose says its keyboard, so a kind added to the vocabulary
    /// without an arm here does not fall through to the text field's silence.</summary>
    [Fact]
    public void EveryKindButText_SaysItsKeyboard()
    {
        foreach (var kind in Enum.GetValues<TextEntryKind>().Where(kind => kind != TextEntryKind.Text))
            Input(new TextEntry("", kind: kind)).Attributes.Should().ContainKey("inputmode", "{0} is a kind", kind);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void AKind_OpensItsKeyboard_OffersItsAutofill_AndIsNoProse(
        TextEntryKind kind, string type, string? mode, string? autofill)
    {
        var input = Input(new TextEntry("", kind: kind));

        input.Attributes["type"].Should().Be(type);
        input.Attributes.GetValueOrDefault("inputmode").Should().Be(mode);
        input.Attributes.GetValueOrDefault("autocomplete").Should().Be(autofill);
        input.Attributes["spellcheck"].Should().Be("false");
        input.Attributes["autocapitalize"].Should().Be("none");
        // Safari autocorrects, and offers words over the keyboard, until it reads off (#2115).
        input.Attributes["autocorrect"].Should().Be("off");
    }

    [Fact]
    public void Text_SaysNothingOfAKind()
    {
        var input = Input(new TextEntry("hello"));

        input.Attributes["type"].Should().Be("text");
        input.Attributes.Should().NotContainKeys("inputmode", "autocomplete", "spellcheck", "autocapitalize", "autocorrect");
    }

    /// <summary>The selection API refuses `type="email"` and `type="number"` (`setSelectionRange` throws), and
    /// the client places an autofocused entry's caret with it: the kind is the keyboard's, never the type's.</summary>
    [Fact]
    public void NoKind_TakesATypeTheSelectionApiRefuses()
    {
        foreach (var kind in Enum.GetValues<TextEntryKind>())
            Input(new TextEntry("", kind: kind)).Attributes["type"].Should().BeOneOf("text", "tel");
    }

    [Fact]
    public void AnObscuredNumber_IsAPassword_OnTheDigits_WithNoAutofill()
    {
        var input = Input(new TextEntry("", kind: TextEntryKind.Number, obscure: true));
        input.Attributes["type"].Should().Be("password");
        input.Attributes["inputmode"].Should().Be("numeric");

        var signed = Input(new TextEntry("", kind: TextEntryKind.SignedNumber, obscure: true));
        signed.Attributes["type"].Should().Be("password");
        signed.Attributes["inputmode"].Should().Be("text");

        var phone = Input(new TextEntry("", kind: TextEntryKind.Phone, obscure: true));
        phone.Attributes["type"].Should().Be("password");
        phone.Attributes["inputmode"].Should().Be("tel");
        phone.Attributes.Should().NotContainKey("autocomplete");
    }

    [Fact]
    public void AMultiLineEntry_IsProse_WhateverItsKind()
    {
        var area = Input(new TextEntry("", kind: TextEntryKind.Email, lines: 3));
        area.Tag.Should().Be("textarea");
        area.Attributes.Should().NotContainKeys("type", "inputmode", "autocomplete", "spellcheck");
    }

    /// <summary>What a field names is asked for in HTML's own words (#1762), and none is asked for as <c>off</c>.</summary>
    public static TheoryData<Autofill, string> Words => new()
    {
        { Autofill.None, "off" },
        { Autofill.Name, "name" },
        { Autofill.GivenName, "given-name" },
        { Autofill.FamilyName, "family-name" },
        { Autofill.Organization, "organization" },
        { Autofill.JobTitle, "organization-title" },
        { Autofill.Email, "email" },
        { Autofill.Phone, "tel" },
        { Autofill.Url, "url" },
        { Autofill.Username, "username" },
        { Autofill.CurrentPassword, "current-password" },
        { Autofill.NewPassword, "new-password" },
        { Autofill.OneTimeCode, "one-time-code" },
        { Autofill.StreetAddress, "street-address" },
        { Autofill.StreetAddressLine1, "address-line1" },
        { Autofill.StreetAddressLine2, "address-line2" },
        { Autofill.City, "address-level2" },
        { Autofill.Region, "address-level1" },
        { Autofill.PostalCode, "postal-code" },
        { Autofill.Country, "country-name" },
        { Autofill.CreditCardName, "cc-name" },
        { Autofill.CreditCardNumber, "cc-number" },
        { Autofill.CreditCardExpiration, "cc-exp" },
        { Autofill.CreditCardSecurityCode, "cc-csc" },
        { Autofill.Birthday, "bday" },
    };

    [Theory]
    [MemberData(nameof(Words))]
    public void AnAutofillAFieldNames_IsAskedInHtmlsWord_AndChangesNothingElse(Autofill autofill, string word)
    {
        var named = Input(new TextEntry("", autofill: autofill)).Attributes;

        named["autocomplete"].Should().Be(word);
        named.Where(a => a.Key != "autocomplete").Should().BeEquivalentTo(Input(new TextEntry("")).Attributes,
            "the keyboard and the spelling stay the kind's");
    }

    [Fact]
    public void EveryAutofill_IsInTheTable() =>
        Words.Select(row => (Autofill)row[0]).Should().BeEquivalentTo(Enum.GetValues<Autofill>());

    /// <summary>What a field names wins over what its kind implies, and stands where a kind implies nothing: in a field that
    /// hides what is typed, and in one of several lines.</summary>
    [Fact]
    public void WhatAFieldNames_WinsOverItsKind_AndStandsWhereAKindImpliesNothing()
    {
        Input(new TextEntry("", kind: TextEntryKind.Email, autofill: Autofill.Username)).Attributes
            .Should().Contain("autocomplete", "username").And.Contain("inputmode", "email");
        Input(new TextEntry("", kind: TextEntryKind.Email, autofill: Autofill.None)).Attributes["autocomplete"].Should().Be("off");
        Input(new TextEntry("", obscure: true, autofill: Autofill.CurrentPassword)).Attributes
            .Should().Contain("type", "password").And.Contain("autocomplete", "current-password");

        var area = Input(new TextEntry("", lines: 3, autofill: Autofill.StreetAddress));
        area.Tag.Should().Be("textarea");
        area.Attributes["autocomplete"].Should().Be("street-address");
        area.Attributes.Should().NotContainKeys("inputmode", "spellcheck");
    }

    /// <summary>A field stays as it is built again, and asks for what it is given now.</summary>
    [Fact]
    public void ATextInput_BuiltAgain_AsksForWhatItIsGivenNow()
    {
        var kept = new TextInput("", _ => { }, "Password", obscure: true, autofill: Autofill.CurrentPassword);

        kept.AdoptConfig(new TextInput("", _ => { }, "Password", obscure: true, autofill: Autofill.NewPassword));

        kept.Autofill.Should().Be(Autofill.NewPassword);
    }

    [Fact]
    public void ATextInput_AndAFormInput_HandTheirAutofillToTheEntry()
    {
        var form = new FormController();
        form.Add("name");
        foreach (var field in new VisualNode[]
        {
            new TextInput("", null, semanticLabel: "Name", autofill: Autofill.Name),
            new FormInput(form, "name", "Name", autofill: Autofill.Name),
        })
            Walk(WebRealizer.Lower(field, Theme).Render()).Single(n => n.Tag == "input").Attributes["autocomplete"]
                .Should().Be("name", "{0} names it", field.GetType().Name);
    }

    [Fact]
    public void ATextInput_HandsItsKindToTheEntry()
    {
        var tree = WebRealizer.Lower(new TextInput("", null, semanticLabel: "E-mail", kind: TextEntryKind.Email), Theme).Render();
        var input = Walk(tree).Single(n => n.Tag == "input");
        input.Attributes["inputmode"].Should().Be("email");
        input.Attributes["aria-label"].Should().Be("E-mail");
    }

    [Fact]
    public void APrefixAndASuffix_AreDrawnAroundTheEntry_AndFollowItsSemanticLabel()
    {
        var tree = WebRealizer.Lower(new TextInput("12", null, semanticLabel: "Price", prefix: "€", suffix: "per kg"), Theme).Render();

        var input = Walk(tree).Single(n => n.Tag == "input");
        input.Attributes["aria-label"].Should().Be("Price (€ per kg)");

        // In the row that holds the entry: the prefix before its field, the suffix after it.
        var (row, field) = AmountDriver.Around(tree);
        var texts = row.Children.Select(c => Walk(c).Where(n => n.Tag == "span").Select(Text).FirstOrDefault(t => t.Length > 0)).ToList();
        texts.Should().HaveCount(3);
        texts[field - 1].Should().Be("€");
        texts[field + 1].Should().Be("per kg");
    }

    [Fact]
    public void WithNoAffix_TheNameIsTheSemanticLabel_AndWithNone_ThereIsNone()
    {
        Walk(WebRealizer.Lower(new TextInput("", null, semanticLabel: "Name"), Theme).Render())
            .Single(n => n.Tag == "input").Attributes["aria-label"].Should().Be("Name");
        Walk(WebRealizer.Lower(new TextInput("", null, suffix: "g"), Theme).Render())
            .Single(n => n.Tag == "input").Attributes.Should().NotContainKey("aria-label");
    }

    /// <summary>Beside a title the affixes are read where they stand, and the title alone names the entry: a part for
    /// an affix would reach the entry in its row first, and the title one level out would name the dialog (#1609).</summary>
    [Fact]
    public void BesideATitle_TheAffixesAreReadWhereTheyStand_AndTheTitleNamesTheEntry()
    {
        var tree = WebRealizer.Lower(new TextInput("12", null, "Price", prefix: "€", suffix: "per kg"), Theme).Render();

        var input = Walk(tree).Single(n => n.Tag == "input");
        input.Attributes.Should().NotContainKey("aria-label");
        var titled = Walk(tree).Single(n => n.Attributes.GetValueOrDefault("id") == input.Attributes["aria-labelledby"]);
        string.Concat(Walk(titled).Where(n => n.Tag == "#text").Select(n => n.TextContent)).Should().Be("Price");
    }
}
