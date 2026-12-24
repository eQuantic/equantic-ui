using System.Runtime.CompilerServices;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Spreadsheets;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// EVERY READY-MADE FIELD TAKES THE NODE THAT HOLDS ITS FOCUS (#1900). A <see cref="TextEntry"/> is given its focus by
/// the <see cref="Focus"/> around it, which a component that draws one keeps to itself: an app that writes a
/// <see cref="TextInput"/> can only ask for the keyboard through what the component takes, a <c>focusNode</c> and an
/// <c>autofocus</c>.
/// <para>
/// READ FROM THE LIBRARY'S SOURCES, so a field added tomorrow is asked too: a component that writes a
/// <see cref="TextEntry"/>, or writes a component that does, is a field. One whose entry is not the component's own
/// value (a tree's rename, a code editor's find bar) is named below with what gives it the keyboard.
/// </para>
/// </summary>
public class EveryFieldTakesItsFocusNodeTests
{
    /// <summary>What draws an entry and is no field, and what gives that entry the keyboard.</summary>
    private static readonly Dictionary<string, string> NoFieldOfItsOwn = new()
    {
        [nameof(CodeEditor)] = "the find bar takes it as it opens; the editor's focus is its controller's FocusNode",
        [nameof(TreeView)] = "a rename takes it as it opens, and the tree takes it back as the rename closes",
    };

    private static readonly System.Reflection.Assembly[] Library = [typeof(TextInput).Assembly, typeof(Spreadsheet).Assembly];

    [Fact]
    public void EveryComponentThatDrawsAnEntry_TakesItsFocusNode_AndItsAutofocus()
    {
        var fields = Fields();

        fields.Should().Contain([nameof(TextInput), nameof(FormInput), nameof(NumberInput), nameof(MoneyInput), nameof(DatePicker),
            nameof(DateTimePicker), nameof(SearchField)], "a reader that finds no field proves nothing of any");

        var without = fields.Where(name => !NoFieldOfItsOwn.ContainsKey(name))
            .Where(name => !Takes(name, "focusNode", typeof(FocusNode)) || !Takes(name, "autofocus", typeof(bool)))
            .ToList();
        without.Should().BeEmpty(
            "an app asks for the keyboard with a FocusNode it holds, and a field that takes none cannot be asked: hand the "
            + "component's `focusNode` and `autofocus` to the Focus around its entry, or to the field it draws");
    }

    [Fact]
    public void WhatIsNamedAsNoField_StillDrawsAnEntry() =>
        Fields().Should().Contain(NoFieldOfItsOwn.Keys, "a name that draws no entry any more leaves the list");

    /// <summary>The components that write an entry, or write a component that does, to any depth.</summary>
    private static IReadOnlyCollection<string> Fields()
    {
        var writes = Sources().SelectMany(Components).GroupBy(component => component.Name)
            .ToDictionary(group => group.Key, group => group.SelectMany(component => component.Writes).ToHashSet());
        var fields = new HashSet<string> { nameof(TextEntry) };
        while (writes.Any(component => !fields.Contains(component.Key) && component.Value.Overlaps(Reaching(fields))
            && fields.Add(component.Key)))
        {
        }
        fields.Remove(nameof(TextEntry));
        return fields;
    }

    // What reaches an entry through one that is no field of its own is no field either: a diff draws a code editor's
    // surface, and its find bar with it.
    private static IEnumerable<string> Reaching(HashSet<string> fields) => fields.Where(name => !NoFieldOfItsOwn.ContainsKey(name));

    private static IEnumerable<(string Name, IEnumerable<string> Writes)> Components(string path) =>
        CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Where(type => typeof(UiComponent).IsAssignableFrom(TypeOf(type.Identifier.Text)))
            .Select(type => (type.Identifier.Text, type.DescendantNodes().OfType<ObjectCreationExpressionSyntax>()
                .Select(creation => creation.Type).OfType<SimpleNameSyntax>().Select(name => name.Identifier.Text)));

    private static bool Takes(string component, string parameter, Type type) =>
        TypeOf(component)!.GetConstructors().Any(constructor => constructor.GetParameters()
            .Any(given => given.Name == parameter && given.ParameterType == type));

    private static Type? TypeOf(string name) =>
        Library.SelectMany(assembly => assembly.GetTypes()).FirstOrDefault(type => type.Name == name && !type.IsNested);

    private static IEnumerable<string> Sources([CallerFilePath] string here = "")
    {
        var src = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src"));
        return new[] { "eQuantic.UI.Components", "eQuantic.UI.Spreadsheets" }
            .SelectMany(project => Directory.EnumerateFiles(Path.Combine(src, project), "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"));
    }
}
