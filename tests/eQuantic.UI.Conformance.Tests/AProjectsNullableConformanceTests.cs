using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What is null prints as .NET prints it, whatever <c>Nullable</c> the project it is written in sets (#3321). eqc bound every project
/// with annotations on, so a <c>string</c> of a project that leaves them off, which is C#'s own default, read as one that is never
/// null, and a page showed <c>null</c> where .NET shows nothing.
/// </summary>
public class AProjectsNullableConformanceTests
{
    /// <summary>The cases, with <paramref name="mark"/> after each type that may be null, where the project writes one.</summary>
    private static string Cases(string mark) =>
        $$"""
        using Common;
        using eQuantic.UI.Primitives;

        namespace App;

        public sealed class Thing
        {
            public int Count { get; set; }
        }

        public static class Cases
        {
            private static string{{mark}} NoText() => null;

            private static Thing{{mark}} NoThing() => null;

            public static string Joined()
            {
                string{{mark}} name = NoText();
                return "[" + name + "]";
            }

            public static string Interpolated()
            {
                string{{mark}} name = NoText();
                return $"[{name}]";
            }

            public static string Appended()
            {
                var text = "[";
                text += NoText();
                return text + "]";
            }

            public static string AppendedToNothing()
            {
                var text = NoText();
                text += "a";
                return text;
            }

            public static string ANullClass() => "[" + NoThing() + $"{NoThing()}" + "]";

            // A delegate marked as one that may be null is still the delegate, wherever the mark means nothing.
            public static string AHandler()
            {
                Action{{mark}} none = null;
                Action some = () => { };
                return (none == null) + "|" + (some == null);
            }

            public static string OfTheLibrary() => "[" + Names.Nobody() + $"{Names.Nobody()}" + "]" + Names.Told();

            // What a member of the library hands on, by each way the app takes it.
            public static string AMemberOfTheLibrary() => "[" + Names.Kept + new Names.Holder().Name + "]";

            public static string AVariable()
            {
                var held = Names.Nobody();
                Names.Gives(out var given);
                var (first, _) = Names.Pair();
                return "[" + held + given + first + Names.Pair().First + "]";
            }

            public static string Elements()
            {
                var text = "[";
                foreach (var name in Names.All) text += name + ";";
                return text + Names.All[1] + string.Concat(Names.All.Select(name => "<" + name + ">")) + "]";
            }

            public static string AVariableGivenAgain()
            {
                string{{mark}} given = "x";
                Names.Gives(out given);
                return "[" + given + "]";
            }

            public static string TakenApart()
            {
                var (name, _) = Names.Someone();
                var ((first, _), _) = Names.Nested();
                return "[" + name + first + "]";
            }

            public static string EachTakenApart()
            {
                var text = "[";
                foreach (var (key, name) in Names.Map) text += key + name + ";";
                return text + "]";
            }

            public static string InAPattern() =>
                (Names.Someone() is { Name: var name } ? "[" + name + "]" : "")
                + (Names.Pair() switch { (var first, _) => "[" + first + "]" })
                + (Names.All is [_, var second] ? "[" + second + "]" : "");

            // The type of each is inferred, from a value C# takes for one that is there.
            public static string OfAnInferredType()
            {
                var text = "[" + Names.People.Select(one => one.Name).First();
                foreach (var name in Names.People.Select(one => one.Name)) text += name + ";";
                var named = new { Name = Names.Nobody() };
                var pair = (Names.Nobody(), 1);
                return text + named.Name + pair.Item1 + "]";
            }

            public static string AnOperators() => "[" + (new Tag(1) + 2) + "]";

            // Each says it answers a text: an operator that adds, a conversion and a cast that finds none.
            public static string AddedByAnOperator()
            {
                var text = "a";
                text += new Money();
                return "[" + text + "]";
            }

            public static string AConversion() => "[" + new Wrapped() + $"{(string{{mark}})new Wrapped()}" + "]";

            public static string ACast()
            {
                object held = 1;
                return "[" + (held as string) + (held as string)! + "]";
            }

            public static string ANamedElement() => "[" + (Name: Names.Nobody(), Age: 1).Name + Names.Pair().First + "]";

            // Written in one of .NET's namespaces, and no member of .NET's.
            public static string AnExtensionInSystem() => "[" + "a".OrNothing() + "]";

            // Handed on through a member of the app's own, which says it holds a text.
            public static string HandedOn() => "[" + new Holding(Names.Nobody()).Name + $"{new Holding(Names.Nobody()).Name}" + "]";
        }

        public sealed record Holding(string{{mark}} Name);

        public sealed class CasesShown : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(
                {{string.Join(" + ", CaseNames.Select(name => $"Cases.{name}()"))}}, TypeRole.BodyM);
        }
        """;

    private static string Library(string mark, string first = "") =>
        $$"""
        {{first}}
        namespace Common;

        public static class Names
        {
            public static string{{mark}} Nobody() => null;

            public static string Told() => "(" + Nobody() + $"{Nobody()}" + ")";

            public static readonly string{{mark}} Kept = null;

            public static readonly List<string{{mark}}> All = ["a", null];

            public static void Gives(out string{{mark}} name) => name = null;

            public static (string{{mark}} First, int Second) Pair() => (null, 2);

            public sealed class Holder { public string{{mark}} Name { get; } = null; }

            public static Person Someone() => new(null, 3);

            public static ((string{{mark}} First, int Second) Inner, int Third) Nested() => ((null, 2), 3);

            public static readonly Dictionary<string, string{{mark}}> Map = new() { ["k"] = null };

            public static readonly List<Person> People = [new(null, 1), new("b", 2)];
        }

        public sealed record Person(string{{mark}} Name, int Age);

        public readonly record struct Tag(int Id)
        {
            public static string{{mark}} operator +(Tag tag, int more) => null;
        }

        public sealed class Money
        {
            public static string{{mark}} operator +(string{{mark}} text, Money money) => null;
        }

        public sealed class Wrapped
        {
            public static implicit operator string{{mark}}(Wrapped wrapped) => null;
        }
        """;

    private static string InSystem(string mark, string first) =>
        $$"""
        {{first}}
        namespace System;

        public static class NothingExtensions
        {
            public static string{{mark}} OrNothing(this string text) => null;
        }
        """;

    private static readonly string[] CaseNames =
        ["Joined", "Interpolated", "Appended", "AppendedToNothing", "ANullClass", "AHandler", "OfTheLibrary", "AMemberOfTheLibrary", "AVariable", "Elements",
            "AVariableGivenAgain", "TakenApart", "EachTakenApart", "InAPattern", "OfAnInferredType", "AnOperators", "AddedByAnOperator", "AConversion", "ACast",
            "ANamedElement", "AnExtensionInSystem", "HandedOn"];

    /// <summary>The rows with a <c>?</c> are controls: there the type says it may be null, and each printed as .NET prints it before.</summary>
    [SkippableTheory]
    [InlineData("", "")]
    [InlineData("disable", "")]
    [InlineData("disable", "?")]
    [InlineData("warnings", "")]
    [InlineData("annotations", "?")]
    [InlineData("enable", "?")]
    public void WhatIsNull_PrintsAsDotNetPrintsIt(string nullable, string mark) => AnswerAlike(nullable, mark, nullable, mark);

    /// <summary>The app and a project it references each keep their own setting.</summary>
    [SkippableTheory]
    [InlineData("enable", "?", "", "")]
    [InlineData("", "", "enable", "?")]
    public void AProjectOfAnotherSetting_KeepsItsOwn(string app, string appsMark, string library, string librarysMark) =>
        AnswerAlike(app, appsMark, library, librarysMark);

    /// <summary>One file of a project that has them on turns them off for itself, and warns of nothing it hands on either.</summary>
    [SkippableFact]
    public void AFileThatTurnsThemOff_IsReadAsOne() => AnswerAlike("enable", "?", "enable", "", "#nullable disable");

    /// <summary>A file a tool generated has annotations off whatever its project sets, and says nothing of what each member hands on, by
    /// any way the page takes it. A type C# infers from one says the text is there, in the page's own words, and is believed.</summary>
    [SkippableFact]
    public void AFileAToolGenerated_IsAskedMemberByMember() =>
        AnswerAlike("enable", "?", "enable", "", "// <auto-generated/>", CaseNames.Except(["OfAnInferredType", "ANamedElement"]).ToArray());

    private static void AnswerAlike(
        string app, string appsMark, string library, string librarysMark, string first = "", string[]? names = null)
    {
        var bun = JsExecutor.RequireBun();
        using var solution = new Solution()
            .Library("Common", files: [("Names.cs", Library(librarysMark, first)), ("InSystem.cs", InSystem(librarysMark, first))])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Cases.cs", Cases(appsMark))])
            .SetsNullable("Common", library)
            .SetsNullable("App", app);
        var built = solution.Build(bun: bun);
        built.Failed.Should().BeFalse($"the solution builds and bundles:\n{built.Errors}");

        CasesOfASolution.AssertSameAsDotNet(bun, solution, built, names ?? CaseNames, "Common");
    }
}
