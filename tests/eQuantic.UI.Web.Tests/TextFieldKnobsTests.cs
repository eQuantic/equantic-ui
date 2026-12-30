using eQuantic.UI.Masking;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A text field takes every knob as an argument its factory mirrors (#2142): what a screen passes is what the node
/// holds, and a knob it leaves out keeps the default the property had when it was set in an initializer.
/// </summary>
public sealed class TextFieldKnobsTests
{
    [Fact]
    public void TheTextEntryFactory_GivesTheEntryEveryKnob()
    {
        Action<string> changed = _ => { };
        Action submit = () => { };
        var formatter = new MaskFormatter("000");

        var entry = Components.UI.TextEntry("v", changed, label: "Name", placeholder: "Type", disabled: true, obscure: true,
            description: "Required", invalid: true, onSubmit: submit, kind: TextEntryKind.Email,
            formatter: formatter, role: TypeRole.BodyM, selectOnFocus: true, lines: 3, autofill: Autofill.Name);

        entry.Value.Should().Be("v");
        entry.OnChanged.Should().BeSameAs(changed);
        entry.Label.Should().Be("Name");
        entry.Placeholder.Should().Be("Type");
        entry.Disabled.Should().BeTrue();
        entry.Obscure.Should().BeTrue();
        entry.Description.Should().Be("Required");
        entry.Invalid.Should().BeTrue();
        entry.OnSubmit.Should().BeSameAs(submit);
        entry.Kind.Should().Be(TextEntryKind.Email);
        entry.Formatter.Should().BeSameAs(formatter);
        entry.Role.Should().Be(TypeRole.BodyM);
        entry.SelectOnFocus.Should().BeTrue();
        entry.Lines.Should().Be(3);
        entry.Autofill.Should().Be(Autofill.Name);
    }

    [Fact]
    public void ATextEntryGivenNoKnob_HoldsTheDefaultsItHad()
    {
        var entry = Components.UI.TextEntry("v");

        entry.OnChanged.Should().BeNull();
        entry.Label.Should().BeNull();
        entry.Placeholder.Should().BeNull();
        entry.Disabled.Should().BeFalse();
        entry.Obscure.Should().BeFalse();
        entry.Description.Should().BeNull();
        entry.Invalid.Should().BeFalse();
        entry.OnSubmit.Should().BeNull();
        entry.Kind.Should().Be(TextEntryKind.Text);
        entry.Formatter.Should().BeNull();
        entry.Role.Should().BeNull("an entry that names no role takes its box's, and BodyL outside one (#3010)");
        entry.SelectOnFocus.Should().BeFalse();
        entry.Lines.Should().Be(1, "an entry is a single line unless it names more");
        entry.Autofill.Should().BeNull("text implies none");
    }

    [Fact]
    public void TheTextInputFactory_GivesTheFieldItsFourKnobs()
    {
        var focus = new FocusNode();

        var given = Components.UI.TextInput("v", disabled: true, autofocus: true, obscure: true, focusNode: focus);
        given.Disabled.Should().BeTrue();
        given.Autofocus.Should().BeTrue();
        given.Obscure.Should().BeTrue();
        given.FocusNode.Should().BeSameAs(focus);

        var left = Components.UI.TextInput("v");
        left.Disabled.Should().BeFalse();
        left.Autofocus.Should().BeFalse();
        left.Obscure.Should().BeFalse();
        left.FocusNode.Should().BeNull("the field keeps one at its place");
    }

    [Fact]
    public void TheNumberAndMoneyFactories_GiveTheFieldItsDisabled()
    {
        Components.UI.NumberInput(3, _ => { }, "Quantity", disabled: true).Disabled.Should().BeTrue();
        Components.UI.NumberInput(3, _ => { }, "Quantity").Disabled.Should().BeFalse();
        Components.UI.MoneyInput(300, _ => { }, "Price", Components.Currency.Euro, disabled: true).Disabled.Should().BeTrue();
        Components.UI.MoneyInput(300, _ => { }, "Price", Components.Currency.Euro).Disabled.Should().BeFalse();
    }

    [Fact]
    public void AFieldKeptAcrossARebuild_TakesTheFreshKnobs()
    {
        var kept = Components.UI.TextInput("v", disabled: false, autofocus: false, obscure: false);
        var focus = new FocusNode();
        kept.AdoptConfig(Components.UI.TextInput("v", disabled: true, autofocus: true, obscure: true, focusNode: focus));
        kept.Disabled.Should().BeTrue("the parent rebuilt it disabled");
        kept.Autofocus.Should().BeTrue();
        kept.Obscure.Should().BeTrue();
        kept.FocusNode.Should().BeSameAs(focus);

        var number = Components.UI.NumberInput(3, _ => { }, "Quantity");
        number.AdoptConfig(Components.UI.NumberInput(3, _ => { }, "Quantity", disabled: true));
        number.Disabled.Should().BeTrue();

        var money = Components.UI.MoneyInput(300, _ => { }, "Price", Components.Currency.Euro);
        money.AdoptConfig(Components.UI.MoneyInput(300, _ => { }, "Price", Components.Currency.Euro, disabled: true));
        money.Disabled.Should().BeTrue();
    }
}
