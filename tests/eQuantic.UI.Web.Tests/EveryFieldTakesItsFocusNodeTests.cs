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
/// <see cref="TextEntry"/>, or writes a component that does, is a field, and what a method of a static class writes is
/// written by the component that calls it. One whose entry is not the component's own value (a tree's rename, a code
/// editor's find bar) is named below with what gives it the keyboard.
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

    /// <summary>The components that write an entry, or write a component that does, to any depth, by a static class's
    /// method or in their own source.</summary>
    private static IReadOnlyCollection<string> Fields()
    {
        var writes = Sources().SelectMany(Writers).GroupBy(writer => writer.Name)
            .ToDictionary(group => group.Key, group => group.SelectMany(writer => writer.Writes).ToHashSet());
        var fields = new HashSet<string> { nameof(TextEntry) };
        while (writes.Any(writer => !fields.Contains(writer.Key) && writer.Value.Overlaps(Reaching(fields))
            && fields.Add(writer.Key)))
        {
        }
        return fields.Where(IsComponent).ToHashSet();
    }

    // What reaches an entry through one that is no field of its own is no field either: a diff draws a code editor's
    // surface, and its find bar with it.
    private static IEnumerable<string> Reaching(HashSet<string> fields) => fields.Where(name => !NoFieldOfItsOwn.ContainsKey(name));

    // A component by its name, and each method of a static class by its class's and its own.
    private static IEnumerable<(string Name, IEnumerable<string> Writes)> Writers(string path)
    {
        foreach (var type in CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
        {
            var name = type.Identifier.Text;
            if (IsComponent(name)) yield return (name, Written(type, name));
            if (!type.Modifiers.Any(SyntaxKind.StaticKeyword)) continue;
            foreach (var method in type.Members.OfType<MethodDeclarationSyntax>())
                yield return ($"{name}.{method.Identifier.Text}", Written(method, name));
        }
    }

    // What the code of a class creates, and the methods it calls, one of its own by the class's name.
    private static IEnumerable<string> Written(SyntaxNode code, string type) => code.DescendantNodes().Select(node => node switch
    {
        ObjectCreationExpressionSyntax { Type: SimpleNameSyntax created } => created.Identifier.Text,
        InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax owner } called } =>
            $"{owner.Identifier.Text}.{called.Name.Identifier.Text}",
        InvocationExpressionSyntax { Expression: IdentifierNameSyntax own } => $"{type}.{own.Identifier.Text}",
        _ => null,
    }).OfType<string>();

    private static bool IsComponent(string name) => typeof(UiComponent).IsAssignableFrom(TypeOf(name));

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
