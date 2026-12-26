using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The server's page gives a field its autofocus before any script runs (#1900): the browser reads the attribute as it
/// parses. A <see cref="Focus"/> asks for its FIRST stop, so the attribute goes there and only when that stop is one a
/// person types into; whatever else stands first is the client's to focus, and a field after it is not the one that asked.
/// The browser's lowering answers the same cases in <c>focusables.spec.ts</c>.
/// </summary>
public class AFieldsAutofocusOnTheServersPageTests
{
    private static Box Marker() => new(new BoxStyle { Width = 10, Height = 10 });

    private static TextEntry Field(TextEntryKind kind = TextEntryKind.Text, bool obscure = false, bool disabled = false, int lines = 1) =>
        new("", _ => { }, label: "Name", kind: kind, obscure: obscure, disabled: disabled, lines: lines);

    private static Column Both(VisualNode first, VisualNode then)
    {
        var column = new Column();
        column.Add(first);
        column.Add(then);
        return column;
    }

    /// <summary>The tags of what the page writes <c>autofocus</c> on, each with its type.</summary>
    private static List<string> Asking(VisualNode child, FocusNode? node = null, bool? canRequestFocus = null) =>
        Asked(new Focus(child, node, autofocus: true, canRequestFocus: canRequestFocus));

    /// <summary>As <see cref="Asking"/>, of a tree that asks by itself.</summary>
    private static List<string> Asked(VisualNode tree)
    {
        var found = new List<string>();
        Walk(WebRealizer.Lower(tree, PhotonTheme.Instance).Render());
        return found;

        void Walk(HtmlNode at)
        {
            if (at.Attributes.ContainsKey("autofocus")) found.Add($"{at.Tag} {at.Attributes.GetValueOrDefault("type")}".Trim());
            foreach (var child in at.Children) Walk(child);
        }
    }

    [Fact]
    public void AField_IsAskedFor_WhateverItsKind()
    {
        Asking(Field()).Should().Equal("input text");
        Asking(Field(TextEntryKind.Phone)).Should().Equal("input tel");
        Asking(Field(obscure: true)).Should().Equal("input password");
        Asking(Field(lines: 3)).Should().Equal("textarea");
    }

    [Fact]
    public void ACodeSurfaceAndASheet_AreAskedFor_AtTheirTextDoor()
    {
        Asking(new CodeSurface(Marker(), new CodeEditorController("one"))).Should().Equal("textarea");
        Asking(new SheetSurface(Marker(), new SheetController(rows: 2, cols: 2))).Should().Equal("textarea");
    }

    [Fact]
    public void AnEditor_AsksForItsCode_WhateverItsLineNumbersDo()
    {
        Asked(new CodeEditor("x", "csharp") { Autofocus = true }).Should().Equal("textarea");
        Asked(new CodeEditor("x", "csharp") { Autofocus = true, OnGutterPressed = _ => { } }).Should().Equal(
            ["textarea"], "a line number that takes a press is a stop before the code");
        Asked(new CodeEditor("x", "csharp")).Should().BeEmpty();
    }

    [Fact]
    public void OfTwoFields_TheFirstIsAskedFor() =>
        Asking(Both(Field(obscure: true), Field())).Should().Equal("input password");

    [Fact]
    public void AFieldAfterAButton_IsNotTheOneThatAsks() =>
        Asking(Both(new Pressable(Marker(), () => { }) { Label = "Back" }, Field())).Should().BeEmpty(
            "the first stop is the button, which the client focuses");

    [Fact]
    public void ASlider_IsNotAskedFor() =>
        Asking(new Adjustable(Marker(), _ => { }, new RangeValue(5, 0, 10), label: "Volume")).Should().BeEmpty(
            "it is a stop nobody types into, which the client focuses");

    [Fact]
    public void ADisabledField_IsPassedOver_ForTheNextOne() =>
        Asking(Both(Field(disabled: true), Field(obscure: true))).Should().Equal("input password");

    [Fact]
    public void AFieldThatMayNotTakeTheFocus_IsNotAskedFor()
    {
        Asking(Field(), canRequestFocus: false).Should().BeEmpty("the Focus around it says so");
        Asking(Field(), new FocusNode { CanRequestFocus = false }).Should().BeEmpty("and so does the node it is given");
    }
}
