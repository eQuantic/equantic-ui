using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>What accepting writes, in the editor's own session: a list opened by typing, an entry selected, and Enter.</summary>
public sealed class CSharpAcceptedTests : IDisposable
{
    private readonly TestUiThread _ui = new();
    private readonly CSharpFile _file = new CSharpProject().File("Program.cs");

    public void Dispose() => _ui.Dispose();

    /// <summary>An editor of <paramref name="marked"/>, whose caret is its <c>|</c>, once <paramref name="typed"/> is typed and the
    /// list it opened shows <paramref name="label"/>, selected and resolved: with what <paramref name="resolved"/> asks for, its
    /// signature when nothing else is said.</summary>
    private CodeEditorController Offered(string marked, string typed, string label, Func<CodeCompletionItem, bool>? resolved = null)
    {
        var (document, caret) = Asked.At(marked);
        var editor = new CodeEditorController(document.Text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(_file);
        editor.Selection = new CodeRange(caret);
        foreach (var character in typed) editor.HandleText(character.ToString());
        _ui.Until(() => editor.Completion.Items.Any(match => match.Item.Label == label), $"a list with {label}");
        while (editor.Completion.Items[editor.Completion.Selected].Item.Label != label) editor.HandleKey("ArrowDown", KeyModifiers.None, KeyboardConvention.Standard, null);
        _ui.Until(() => (resolved ?? (item => item.Detail is not null))(editor.Completion.Items[editor.Completion.Selected].Item), $"what {label} is");
        return editor;
    }

    [Fact]
    public void AMember_IsWrittenAfterItsDot()
    {
        var editor = Offered("class P { void M(string s) { s|; } }", ".Subs", "Substring");

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Text.Should().Be("class P { void M(string s) { s.Substring; } }");
    }

    /// <summary>The list a character opens selects its first entry, which nobody asked for unless the place expects it: a second
    /// dot is a range, and a dot after a value of an enum expected takes the enum.</summary>
    [Theory]
    [InlineData("class P { void M(int[] a, int s) { a = a[s|]; } }", ".", "class P { void M(int[] a, int s) { a = a[s..]; } }")]
    [InlineData("class P { DayOfWeek Day =|; }", " ", "class P { DayOfWeek Day = DayOfWeek.; }")]
    public void ADotOverNoWord_TakesWhatIsExpected_AndNothingElse(string marked, string opening, string written)
    {
        var (document, caret) = Asked.At(marked);
        var editor = new CodeEditorController(document.Text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(_file);
        editor.Selection = new CodeRange(caret);
        editor.HandleText(opening);
        _ui.Until(() => editor.Completion.IsOpen, "a list");

        editor.HandleText(".");

        editor.Document.Text.Should().Be(written);
    }

    /// <summary>An enum expected is taken by the dot of its value, and by nothing else: closing the call leaves it empty.</summary>
    [Fact]
    public void ACharacterTheEntryDoesNotTake_IsTypedAlone()
    {
        var (document, caret) = Asked.At("class P { void M(DayOfWeek day) { M|; } }");
        var editor = new CodeEditorController(document.Text, CodeLanguages.CSharp);
        editor.Completion.Providers.Add(_file);
        editor.Selection = new CodeRange(caret);
        editor.HandleText("(");
        _ui.Until(() => editor.Completion.IsOpen, "a list");
        editor.Completion.Items[editor.Completion.Selected].Item.Should().Match<CodeCompletionItem>(item => item.Label == "DayOfWeek" && item.Preselect);

        editor.HandleText(")");

        editor.Document.Text.Should().Be("class P { void M(DayOfWeek day) { M(); } }");
    }

    /// <summary>The keyword typed is part of what is written, the body goes under the class it is in, and the caret goes in the
    /// body.</summary>
    [Fact]
    public void AnOverride_IsWrittenWhole()
    {
        var editor = Offered("class Outer\n{\n    class P\n    {\n        |\n    }\n}", "override ToS", "ToString()");

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Text.Should().Be("class Outer\n{\n    class P\n    {\n        public override string ToString()\n        {\n            return base.ToString();\n        }\n    }\n}");
        editor.Caret.Should().Be(new CodePosition(6, 35));
        editor.Undo();
        editor.Document.Text.Should().Contain("        override ToS\n");
    }

    [Fact]
    public void AnElementOfADocumentationComment_PutsTheCaretInIt()
    {
        // An element of a comment has no signature to say.
        var editor = Offered("/// <summary>|</summary>\nclass P { }", "<", "see", item => item.Snippet is not null);

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);
        editor.HandleText("P");

        editor.Document.Text.Should().StartWith("/// <summary><see cref=\"P\"/></summary>");
    }

    /// <summary>A dollar and a brace are a snippet's syntax, and a default the code was written with is not.</summary>
    [Fact]
    public void WhatAnEntryWrites_IsWrittenAsItIs()
    {
        var editor = Offered("class A { public virtual void M(string s = \"$1 } \\\\ ${2}\") { } }\nclass B : A\n{\n    |\n}", "override M", "M(string s = \"$1 } \\\\ ${2}\")");

        editor.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);

        editor.Document.Text.Should().Contain("    public override void M(string s = \"$1 } \\\\ ${2}\")\n    {\n        base.M(s);\n    }\n");
    }
}
