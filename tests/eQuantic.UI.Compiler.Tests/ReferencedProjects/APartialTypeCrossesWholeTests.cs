using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A <c>partial</c> type's module holds what every one of its declarations says (#3287), whichever file each is in, and what
/// the build says of it is said at the file and the line it is about. eqc wrote a module for each declaration and kept the
/// first: a page whose <c>Build</c> stood in a second file drew nothing, and <c>new T().B()</c> threw in the browser.
/// </summary>
public class APartialTypeCrossesWholeTests
{
    private const string Uses = "using App.Model;\nusing eQuantic.UI.Primitives;\n\nnamespace App.Screens;\n\n";

    private static string Page(string shown, string members = "") => Uses + $$"""
        public sealed partial class Home : StatelessComponent
        {
            {{members}}
            public override VisualNode Build(ComponentContext context) =>
                Text("" + {{shown}}, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }

        """;

    private static Built Build(params (string Path, string Text)[] files) => Build(out _, files);

    private static Built Build(out Solution solution, params (string Path, string Text)[] files)
    {
        // A namespace every page may name, whatever the case declares in it.
        solution = new Solution().App("App", globalUsings: SharedLibrary.Factories,
            files: [.. files, ("Model/Unread.cs", Model("internal static class Unread { }"))]);
        return solution.Build();
    }

    private static string Model(string declaration, string uses = "") => $"{uses}namespace App.Model;\n\n{declaration}\n";

    [Theory]
    [InlineData("Screens/Home.cs", "Screens/Home.View.cs")]
    [InlineData("Screens/Home.View.cs", "Screens/Home.cs")]
    [InlineData("Screens/A.cs", "Other/B.cs")]
    public void APageWhoseBuildIsInAnotherFile_IsOneModuleWithIt(string state, string view)
    {
        var built = Build(
            (state, Uses + "public sealed partial class Home : StatefulComponent\n{\n    private int _taps = 3;\n    private string Told() => \"taps \" + _taps;\n}\n"),
            (view, Uses + """
                public sealed partial class Home
                {
                    public override VisualNode Build(ComponentContext context) =>
                        Button(Told(), onPressed: () => SetState(() => _taps++));
                }
                """));

        built.Failed.Should().BeFalse(built.Errors);
        built.Errors.Should().BeEmpty();
        built.Module("Home").Should().Contain("extends StatefulComponent").And.Contain("build(").And.Contain("told(").And.MatchRegex(@"_taps\b[^;\n]*= 3");
    }

    /// <summary>A page is one by the half that says its route and an entry of the bundle with it, whichever file that is and wherever it stands.</summary>
    [Theory]
    [InlineData("Screens/Home.cs", "Screens/Home.Route.cs")]
    [InlineData("Shown/Z.cs", "Other/A.cs")]
    [InlineData("Shown/A.cs", "Other/Z.cs")]
    public void APageWhoseRouteIsInAnotherFile_IsAnEntryOfTheBundle(string view, string route)
    {
        var built = Build((view, Page("1")), (route, Uses + "[Page(\"/there\")]\npublic sealed partial class Home;\n"));

        built.Errors.Split('\n').Where(line => line.Length > 0).Should().ContainSingle()
            .Which.Should().Contain("Embedded Bun not found", "only a build with an entry asks for the bundler, and this harness hands none");
        built.Module("Home").Should().Contain("extends StatelessComponent").And.Contain("build(");
    }

    /// <summary>Two halves that say nothing are a type still, and a page that makes one gets its module.</summary>
    [Theory]
    [InlineData("public partial class T;", "public partial class T;")]
    [InlineData("public partial class T { }", "public partial class T;")]
    [InlineData("public partial record T;", "public partial record T { }")]
    public void ATypeWhoseHalvesAreBothEmpty_IsAModule(string first, string second)
    {
        var built = Build(("Model/T.cs", Model(first)), ("Model/T.More.cs", Model(second)), ("Screens/Home.cs", Page("(new T() is T)")));

        built.Failed.Should().BeFalse(built.Errors);
        built.Errors.Should().BeEmpty();
        built.Module("T").Should().Contain("class T");
    }

    [Theory]
    [InlineData("public partial class T { public string A() => \"a\"; }", "public partial class T { public string B() => \"b\"; }", "new T().A() + new T().B()")]
    [InlineData("public partial record T { public string A() => \"a\"; }", "public partial record T { public string B() => \"b\"; }", "new T().A() + new T().B()")]
    [InlineData("public partial struct T { public string A() => \"a\"; }", "public partial struct T { public string B() => \"b\"; }", "new T().A() + new T().B()")]
    [InlineData("public static partial class T { public static string S = \"a\"; public static string A() => S; }", "public static partial class T { public static string B() => S; }", "T.A() + T.B()")]
    public void ATypeOverTwoFiles_IsOneModuleWithTheMembersOfBoth(string first, string second, string shown)
    {
        var built = Build(("Model/T.cs", Model(first)), ("Model/T.More.cs", Model(second)), ("Screens/Home.cs", Page(shown)));

        built.Failed.Should().BeFalse(built.Errors);
        built.Errors.Should().BeEmpty();
        built.Modules.Where(name => name.StartsWith('T')).Should().Equal("T");
        built.Module("T").Should().Contain(" a(").And.Contain(" b(");
    }

    [Fact]
    public void AReferencedProjectsTypeOverTwoFiles_IsOneModuleWithTheMembersOfBoth()
    {
        using var solution = new Solution()
            .Library("Common", files:
            [
                ("T.cs", "namespace Common;\n\npublic partial class T { public string A() => \"a\"; }\n"),
                ("T.More.cs", "namespace Common;\n\npublic partial class T { public string B() => Names.Of(this); }\n"),
                ("Names.cs", "namespace Common;\n\npublic static class Names { public static string Of(T t) => t.A(); }\n"),
            ])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files:
                [("Screens/Home.cs", Page("new Common.T().A() + new Common.T().B()").Replace("using App.Model;\n", ""))]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Errors.Should().BeEmpty();
        built.Module("T").Should().Contain(" a(").And.Contain(" b(");
        built.SiblingImportsOf("T").Should().Contain(name => name.StartsWith("Names"), "what the second file names is imported too");
    }

    /// <summary>What a half in another file names is imported by its own file's usings, an alias included.</summary>
    [Fact]
    public void AHalfReadsItsOwnFilesUsings()
    {
        var built = Build(
            ("Model/Coin.cs", "namespace App.Money;\n\npublic sealed record Coin(int Value);\n"),
            ("Model/T.cs", Model("public partial class T { public int A() => 1; }")),
            ("Model/T.More.cs", Model("public partial class T { public int B() => new Cash(4).Value; }", "using Cash = App.Money.Coin;\n\n")),
            ("Screens/Home.cs", Page("new T().A() + new T().B()")));

        built.Failed.Should().BeFalse(built.Errors);
        built.Errors.Should().BeEmpty();
        built.SiblingImportsOf("T").Should().Contain("Coin");
        built.Module("T").Should().Contain("new Coin(4)");
    }

    [Theory]
    [InlineData("T.A(1)")]
    [InlineData("T.A(\"x\")")]
    [InlineData("T.C()")]
    public void TwoOverloadsOfAStaticClassInTwoFiles_AreRefused_WhicheverIsCalled(string called)
    {
        var built = Build(out var solution,
            ("Model/T.cs", Model("public static partial class T { public static string A(int n) => \"int\"; public static string C() => \"c\"; }")),
            ("Model/T.More.cs", Model("\npublic static partial class T { public static string A(string s) => \"text\"; }")),
            ("Screens/Home.cs", Page(called)));

        built.Failed.Should().BeTrue();
        built.Errors.Split('\n').Where(line => line.Contains("error EQ1007")).Should().ContainSingle()
            .Which.Should().StartWith(solution.FileOf("App", "Model/T.cs") + "(3,").And.Contain("T.More.cs line 4");
    }

    /// <summary>What a half that stays on the server says is said at that half, and it silences the whole type when it is
    /// marked, on whichever of its declarations.</summary>
    [Fact]
    public void ServerCodeInTheSecondHalf_IsRefusedInItsOwnFile()
    {
        var built = Build(out var solution,
            ("Model/T.cs", Model("public partial class T { public int A() => 1; }")),
            ("Model/T.Files.cs", Model("\npublic partial class T { public bool Has(string path) => System.IO.File.Exists(path); }")),
            ("Screens/Home.cs", Page("new T().A()")));

        built.Failed.Should().BeTrue();
        built.Errors.Split('\n').Where(line => line.Contains(": error EQ")).Should().ContainSingle()
            .Which.Should().StartWith(solution.FileOf("App", "Model/T.Files.cs") + "(4,").And.Contain("EQ2112");
    }

    /// <summary>In a project the app references as in the app.</summary>
    [Fact]
    public void ServerCodeInTheSecondHalfOfAReferencedProjectsType_IsRefusedInItsOwnFile()
    {
        using var solution = new Solution()
            .Library("Common", files:
            [
                ("T.cs", "namespace Common;\n\npublic partial class T { public int A() => 1; }\n"),
                ("T.Files.cs", "namespace Common;\n\n\n\npublic partial class T { public bool Has(string path) => System.IO.File.Exists(path); }\n"),
            ])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files:
                [("Screens/Home.cs", Page("new Common.T().A()").Replace("using App.Model;\n", ""))]);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Split('\n').Where(line => line.Contains(": error EQ")).Should().ContainSingle()
            .Which.Should().StartWith(solution.FileOf("Common", "T.Files.cs") + "(5,").And.Contain("EQ2112");
    }

    [Theory]
    [InlineData("[ServerOnly] ", "")]
    [InlineData("", "[ServerOnly] ")]
    public void AServerOnlyType_SaysNothing_WhicheverHalfIsMarked(string first, string second)
    {
        const string Vocabulary = "using eQuantic.UI.Primitives;\n\n";
        var built = Build(
            ("Model/T.cs", Model(first + "public partial class T { public int A() => 1; }", Vocabulary)),
            ("Model/T.Files.cs", Model(second + "public partial class T { public bool Has(string path) => System.IO.File.Exists(path); }", Vocabulary)),
            ("Screens/Home.cs", Page("1", "[ServerAction] public async Task<int> Read() => new T().Has(\"x\") ? new T().A() : 0;")));

        built.Failed.Should().BeFalse(built.Errors);
        built.Errors.Should().BeEmpty();
        built.Module("T").Should().BeNull();
    }

    /// <summary>A Server Action in a half, and the mark on a member of another: each is read where it stands.</summary>
    [Fact]
    public void APagesActionInTheOtherHalf_IsAStub()
    {
        var built = Build(
            ("Screens/Home.cs", Page("1")),
            ("Screens/Home.Data.cs", Uses + """
                public sealed partial class Home
                {
                    [ServerAction] public async Task<bool> Has(string path) => System.IO.File.Exists(path);
                    [ServerOnly] private bool Kept(string path) => System.IO.File.Exists(path);
                }
                """));

        built.Failed.Should().BeFalse(built.Errors);
        built.Errors.Should().BeEmpty();
        built.Module("Home").Should().Contain("App.Screens.Home/Has").And.NotContain("kept(").And.NotContain("exists");
    }

    /// <summary>The half the regex generator writes, as it writes it: a matcher the browser has nothing of.</summary>
    private const string Generated = """
        namespace App.Screens
        {
            partial class Home
            {
                [global::System.CodeDom.Compiler.GeneratedCodeAttribute("System.Text.RegularExpressions.Generator", "10.0.0")]
                private static partial global::System.Text.RegularExpressions.Regex Digits() => global::System.Text.RegularExpressions.Generated.Digits_0.Instance;
            }
        }

        namespace System.Text.RegularExpressions.Generated
        {
            file sealed class Digits_0 : global::System.Text.RegularExpressions.Regex
            {
                internal static readonly Digits_0 Instance = new Digits_0();
                private readonly string _kept = global::System.IO.File.ReadAllText("x");
            }
        }
        """;

    private const string Pattern = "[System.Text.RegularExpressions.GeneratedRegex(@\"\\d+\")] private static partial System.Text.RegularExpressions.Regex Digits();";

    [Fact]
    public void AGeneratedRegexAServerActionReads_StaysOnTheServer_AndSaysNothing()
    {
        var built = Build(
            ("Screens/Home.cs", Page("1", Pattern + "\n    [ServerAction] public async Task<bool> Has(string text) => Digits().IsMatch(text);")),
            ("obj/Debug/generated/Regex/RegexGenerator.g.cs", Generated));

        built.Failed.Should().BeFalse(built.Errors);
        built.Errors.Should().BeEmpty();
        built.Module("Home").Should().NotContain("digits").And.NotContain("Digits_0");
        built.Module("Digits_0").Should().BeNull();
    }

    [Fact]
    public void AGeneratedRegexThePageReads_IsRefusedAtTheCall()
    {
        var built = Build(out var solution,
            ("Screens/Home.cs", Page("Digits().IsMatch(\"7\")", Pattern)),
            ("obj/Debug/generated/Regex/RegexGenerator.g.cs", Generated));

        built.Failed.Should().BeTrue();
        built.Errors.Split('\n').Where(line => line.Contains(": error EQ")).Should().ContainSingle()
            .Which.Should().StartWith(solution.FileOf("App", "Screens/Home.cs") + "(10,").And.Contain("EQ2010").And.Contain("[GeneratedRegex]");
    }

    /// <summary>What each of .NET's generators writes, called by a Server Action and then by what the page shows.</summary>
    [Theory]
    [InlineData("[System.Text.RegularExpressions.GeneratedRegex(@\"\\d+\")] private static partial System.Text.RegularExpressions.Regex Digits { get; }",
        "private static partial System.Text.RegularExpressions.Regex Digits => new System.Text.RegularExpressions.Regex(System.IO.File.ReadAllText(\"x\"));", "Digits.IsMatch(\"7\")", "[GeneratedRegex]")]
    [InlineData("[System.Runtime.InteropServices.LibraryImport(\"libc\")] private static partial int getpid();",
        "private static partial int getpid() => System.IO.File.ReadAllText(\"x\").Length;", "getpid()", "[LibraryImport]")]
    public void WhatDotNetsGeneratorsWrite_StaysOnTheServer(string declared, string generated, string called, string said)
    {
        var half = ("obj/Debug/generated/Home.g.cs", $"namespace App.Screens\n{{\n    partial class Home\n    {{\n        {generated}\n    }}\n}}\n");

        var served = Build(("Screens/Home.cs", Page("1", declared + $"\n    [ServerAction] public async Task<string> Read() => \"\" + {called};")), half);
        served.Failed.Should().BeFalse(served.Errors);
        served.Errors.Should().BeEmpty();
        served.Module("Home").Should().NotContain("ReadAllText").And.NotContain("getpid").And.NotContain("digits");

        var shown = Build(("Screens/Home.cs", Page(called, declared)), half);
        shown.Failed.Should().BeTrue();
        shown.Errors.Split('\n').Where(line => line.Contains(": error EQ")).Should().ContainSingle().Which.Should().Contain("EQ2010").And.Contain(said);
    }

    /// <summary>A save that changes a body in one half writes the module again, as a cold build does.</summary>
    [Fact]
    public void ASaveOfTheSecondHalf_WritesTheModuleAgain()
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/T.cs", Model("public partial class T { public string A() => \"a\"; }")),
            ("Model/T.More.cs", Model("public partial class T { public string B() => \"before\"; }")),
            ("Screens/Home.cs", Page("new T().A() + new T().B()")),
        ]);
        var cold = solution.Build();
        solution.Write("App", "Model/T.More.cs", Model("public partial class T { public string B() => \"after\"; }"));

        var (saved, warm) = solution.Rebuild(cold);

        warm.Should().BeTrue();
        saved.Failed.Should().BeFalse(saved.Errors);
        saved.Module("T").Should().Contain("after").And.NotContain("before").And.Contain(" a(");
    }
}
