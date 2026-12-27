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
        Action<bool> focus = _ => { };
        var formatter = new MaskFormatter("000");

        var entry = Components.UI.TextEntry("v", changed, label: "Name", placeholder: "Type", disabled: true, obscure: true,
            description: "Required", invalid: true, onSubmit: submit, onFocusChanged: focus, kind: TextEntryKind.Email,
            formatter: formatter, role: TypeRole.BodyM, autofocus: true, selectOnFocus: true, lines: 3);

        entry.Value.Should().Be("v");
        entry.OnChanged.Should().BeSameAs(changed);
        entry.Label.Should().Be("Name");
        entry.Placeholder.Should().Be("Type");
        entry.Disabled.Should().BeTrue();
        entry.Obscure.Should().BeTrue();
        entry.Description.Should().Be("Required");
        entry.Invalid.Should().BeTrue();
        entry.OnSubmit.Should().BeSameAs(submit);
        entry.OnFocusChanged.Should().BeSameAs(focus);
        entry.Kind.Should().Be(TextEntryKind.Email);
        entry.Formatter.Should().BeSameAs(formatter);
        entry.Role.Should().Be(TypeRole.BodyM);
        entry.Autofocus.Should().BeTrue();
        entry.SelectOnFocus.Should().BeTrue();
        entry.Lines.Should().Be(3);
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
        entry.OnFocusChanged.Should().BeNull();
        entry.Kind.Should().Be(TextEntryKind.Text);
        entry.Formatter.Should().BeNull();
        entry.Role.Should().BeNull("an entry that names no role takes its box's, and BodyL outside one (#3010)");
        entry.Autofocus.Should().BeFalse();
        entry.SelectOnFocus.Should().BeFalse();
        entry.Lines.Should().Be(1, "an entry is a single line unless it names more");
    }

    [Fact]
    public void TheTextInputFactory_GivesTheFieldItsFourKnobs()
    {
        Action<bool> focus = _ => { };

        var given = Components.UI.TextInput("v", disabled: true, autofocus: true, obscure: true, onFocusChanged: focus);
        given.Disabled.Should().BeTrue();
        given.Autofocus.Should().BeTrue();
        given.Obscure.Should().BeTrue();
        given.OnFocusChanged.Should().BeSameAs(focus);

        var left = Components.UI.TextInput("v");
        left.Disabled.Should().BeFalse();
        left.Autofocus.Should().BeFalse();
        left.Obscure.Should().BeFalse();
        left.OnFocusChanged.Should().BeNull();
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
        Action<bool> focus = _ => { };
        kept.AdoptConfig(Components.UI.TextInput("v", disabled: true, autofocus: true, obscure: true, onFocusChanged: focus));
        kept.Disabled.Should().BeTrue("the parent rebuilt it disabled");
        kept.Autofocus.Should().BeTrue();
        kept.Obscure.Should().BeTrue();
        kept.OnFocusChanged.Should().BeSameAs(focus);

        var number = Components.UI.NumberInput(3, _ => { }, "Quantity");
        number.AdoptConfig(Components.UI.NumberInput(3, _ => { }, "Quantity", disabled: true));
        number.Disabled.Should().BeTrue();

        var money = Components.UI.MoneyInput(300, _ => { }, "Price", Components.Currency.Euro);
        money.AdoptConfig(Components.UI.MoneyInput(300, _ => { }, "Price", Components.Currency.Euro, disabled: true));
        money.Disabled.Should().BeTrue();
    }
}
