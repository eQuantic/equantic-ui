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
        }

        public sealed class CasesShown : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(
                {{string.Join(" + ", CaseNames.Select(name => $"Cases.{name}()"))}}, TypeRole.BodyM);
        }
        """;

    private static string Library(string mark) =>
        $$"""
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
        }
        """;

    private static readonly string[] CaseNames =
        ["Joined", "Interpolated", "Appended", "AppendedToNothing", "ANullClass", "AHandler", "OfTheLibrary", "AMemberOfTheLibrary", "AVariable", "Elements"];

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

    private static void AnswerAlike(string app, string appsMark, string library, string librarysMark)
    {
        var bun = JsExecutor.RequireBun();
        using var solution = new Solution()
            .Library("Common", files: [("Names.cs", Library(librarysMark))])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Cases.cs", Cases(appsMark))])
            .SetsNullable("Common", library)
            .SetsNullable("App", app);
        var built = solution.Build(bun: bun);
        built.Failed.Should().BeFalse($"the solution builds and bundles:\n{built.Errors}");

        CasesOfASolution.AssertSameAsDotNet(bun, solution, built, CaseNames, "Common");
    }
}
