using System.Collections;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A <see cref="TextInput"/> hands its formatter to the entry it draws, and a parent's later build reaches it through
/// <see cref="TextInput.AdoptConfig"/> (#1974): the instance is kept by position, so a formatter it only read once
/// would stay the first one in silence. <see cref="FormInput"/> hands its own to the TextInput it draws.
/// </summary>
public class TextInputTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>A formatter that answers every edit with the field as it was: what the test reads is which one the
    /// entry holds.</summary>
    private sealed class Refusing : ITextInputFormatter
    {
        public TextEditingValue Format(TextEditingValue current, TextEdit edit) => current;
        public TextEditingValue? Command(TextEditingValue current, TextCommand command) => null;
        public bool Prose => false;
        public bool Overwriting => false;
        public bool IsLiteral(string text, int index) => false;
    }

    /// <summary>Every node of a built tree, through each property that holds a node or a list of them.</summary>
    private static IEnumerable<VisualNode> Walk(VisualNode node)
    {
        yield return node;
        foreach (var property in node.GetType().GetProperties())
        {
            if (property.GetIndexParameters().Length > 0) continue;
            var value = property.GetValue(node);
            if (value is VisualNode child && !ReferenceEquals(child, node))
                foreach (var deeper in Walk(child)) yield return deeper;
            else if (value is IEnumerable list and not string)
                foreach (var item in list.OfType<VisualNode>())
                    foreach (var deeper in Walk(item)) yield return deeper;
        }
    }

    private static TextEntry Entry(VisualNode built) => Walk(built).OfType<TextEntry>().Single();

    [Fact]
    public void AFormatter_ReachesTheEntry_AcrossARebuild()
    {
        var first = new Refusing();
        var second = new Refusing();
        var kept = new TextInput("", _ => { }, "CPF") { Formatter = first };
        Entry(kept.Build(new ComponentContext(Theme))).Formatter.Should().BeSameAs(first);

        kept.AdoptConfig(new TextInput("", _ => { }, "CPF") { Formatter = second });

        Entry(kept.Build(new ComponentContext(Theme))).Formatter.Should().BeSameAs(second,
            "the parent's second build handed a second formatter, and the kept instance draws it");
    }

    [Fact]
    public void AFormInput_HandsItsFormatterToTheField()
    {
        var formatter = new Refusing();
        var form = new FormController();
        form.Add("cpf");
        var heard = (Focus)new FormInput(form, "cpf", "CPF") { Formatter = formatter }.Build(new ComponentContext(Theme));
        ((TextInput)heard.Child).Formatter.Should().BeSameAs(formatter);
    }

    [Fact]
    public void AnEntryWithoutAFormatter_TakesEditsAsMade() =>
        Entry(new TextInput("", _ => { }, "Name").Build(new ComponentContext(Theme))).Formatter.Should().BeNull();
}
