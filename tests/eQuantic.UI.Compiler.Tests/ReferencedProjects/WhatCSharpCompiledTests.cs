using FluentAssertions;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// eqc compiles what the C# compiler compiled: each project's Compile items, the symbols its
/// <c>DefineConstants</c> defined and the nullable context it sets, the app's and each referenced project's
/// alike (#828, #1003, #3321). It walked a
/// project's directory and parsed with no symbol: <c>#if DEBUG</c> took the branch neither configuration
/// builds, a file the project removes became a module, a file it links from outside was never read, and a
/// Release build after a Debug one read both configurations' generated usings.
/// </summary>
public sealed class WhatCSharpCompiledTests
{
    private const string Flags =
        """
        namespace App;

        public static class Flags
        {
            public static string Read()
            {
        #if DEBUG
                return "debug";
        #elif NET10_0_OR_GREATER
                return "net10";
        #else
                return "neither";
        #endif
            }
        }
        """;

    private static string Page(string call) =>
        $$"""
        using eQuantic.UI.Primitives;

        namespace App;

        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text({{call}}, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }
        """;

    private static Solution App(params (string Path, string Text)[] files) =>
        new Solution()
            .Library("Common", files: [("Nothing.cs", "namespace Common;\n\npublic static class Nothing\n{\n}\n")])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: files);

    [Theory]
    [InlineData("DEBUG;TRACE;NET10_0_OR_GREATER", "'debug'")]
    [InlineData("RELEASE;TRACE;NET10_0_OR_GREATER", "'net10'")]
    public void TheAppsSymbols_PickTheBranchItsBuildCompiled(string symbols, string branch)
    {
        using var solution = App(("Model/Flags.cs", Flags), ("Screens/Home.cs", Page("Flags.Read()"))).Defines("App", symbols);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Flags$read").Should().Contain($"return {branch};").And.NotContain("'neither'");
    }

    [Fact]
    public void AReferencedProjectsSymbols_AreItsOwn()
    {
        using var solution = new Solution()
            .Library("Common", globalUsings: SharedLibrary.Factories, files:
                [("Edition.cs", "namespace Common;\n\npublic static class Edition\n{\n#if PRO\n    public static string Name() => \"pro\";\n#else\n    public static string Name() => \"free\";\n#endif\n}\n")])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files:
                [("Screens/Home.cs", Page("Common.Edition.Name()").Replace("namespace App;", "namespace App;\n"))])
            .Defines("Common", "PRO;TRACE")
            .Defines("App", "DEBUG;TRACE");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Edition$name").Should().Contain("'pro'", "the library defines PRO, which the app does not")
            .And.NotContain("'free'");
    }

    /// <summary>Each project is compiled in its own nullable context, C#'s default, off, where its file sets none.</summary>
    [Theory]
    [InlineData("", "enable", NullableContextOptions.Disable, NullableContextOptions.Enable)]
    [InlineData("enable", "", NullableContextOptions.Enable, NullableContextOptions.Disable)]
    [InlineData("Annotations", "warnings", NullableContextOptions.Annotations, NullableContextOptions.Warnings)]
    [InlineData("disable", "disable", NullableContextOptions.Disable, NullableContextOptions.Disable)]
    public void EachProjectsNullable_IsItsOwn(string app, string library, NullableContextOptions apps, NullableContextOptions librarys)
    {
        using var solution = App(("Screens/Home.cs", Page("\"a\""))).SetsNullable("App", app).SetsNullable("Common", library);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Compilation.Options.NullableContextOptions.Should().Be(apps);
        built.CompilationOf("Common").Options.NullableContextOptions.Should().Be(librarys);
    }

    /// <summary>
    /// Beside a project that leaves annotations off, a text that may have come from it is asked whether it is there, and one the code
    /// itself put together is not: the guard is written where a null can reach (#3321).
    /// </summary>
    [Theory]
    [InlineData("disable", "of", true)]
    [InlineData("enable", "of", false)]
    [InlineData("disable", "joined", false)]
    public void AGuard_StandsWhereANullCanReach(string library, string method, bool guarded)
    {
        const string texts = """
            namespace App;

            public static class Texts
            {
                public static string Of(string name) => "(" + name + ")";

                public static string Joined()
                {
                    var text = "[";
                    text += "a".Trim();
                    text += string.Join(",", new[] { 1, 2 });
                    return text + "]" + $"{text}";
                }
            }
            """;
        using var solution = App(("Model/Texts.cs", texts), ("Screens/Home.cs", Page("Texts.Of(\"a\") + Texts.Joined()")))
            .SetsNullable("App", "enable").SetsNullable("Common", library);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        var module = built.Module("Texts$" + method);
        module.Should().NotBeNull();
        module!.Contains("?? ''").Should().Be(guarded, module);
    }

    /// <summary>
    /// One file that turns annotations off has every text of the build asked, since what it hands on reads as a text elsewhere. A file
    /// that turns the warnings alone off keeps its marks, a generated one's members are asked one by one, and a migration hands nothing on.
    /// </summary>
    [Theory]
    [InlineData("Model/Other.cs", "#nullable disable\nnamespace App;\n\npublic static class Other { public static string Text() => null; }", true)]
    [InlineData("Model/Other.cs", "#nullable disable warnings\nnamespace App;\n\npublic static class Other { public static string Text() => \"a\"; }", false)]
    [InlineData("Model/Other.g.cs", "// <auto-generated/>\n#nullable disable\nnamespace App;\n\npublic static class Other { public static string Text() => null; }", false)]
    [InlineData("Migrations/First.cs", "#nullable disable\nnamespace App.Migrations;\n\npublic partial class First : Microsoft.EntityFrameworkCore.Migrations.Migration { protected override void Up() { } }", false)]
    public void OneFileThatTurnsAnnotationsOff_HasEveryTextAsked(string path, string text, bool guarded)
    {
        using var solution = new Solution()
            .Package("Microsoft.EntityFrameworkCore.Relational", ("Migration.cs",
                "namespace Microsoft.EntityFrameworkCore.Migrations;\n\npublic abstract class Migration\n{\n    protected abstract void Up();\n}\n"))
            .App("App", references: ["Microsoft.EntityFrameworkCore.Relational"], globalUsings: SharedLibrary.Factories, files:
            [
                ("Model/Texts.cs", "namespace App;\n\npublic static class Texts\n{\n    public static string Of(string name) => \"(\" + name + \")\";\n}\n"),
                (path, text),
                ("Screens/Home.cs", Page("Texts.Of(\"a\")")),
            ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        var module = built.Module("Texts$of");
        module.Should().NotBeNull();
        module!.Contains("?? ''").Should().Be(guarded, module);
    }

    /// <summary>
    /// A package compiled with annotations off is no project of the build, so what the app's own code says stands, and each member of the
    /// package's that says nothing of a null is asked: what a page reads of its types came from the server.
    /// </summary>
    [Fact]
    public void AMemberOfAPackageThatSaysNothing_IsAsked()
    {
        using var solution = new Solution()
            .Package("Shop", ("Order.cs", """
                using System.Collections.Generic;

                namespace Shop;

                public sealed class Order
                {
                    public string Name { get; set; }
                    public List<string> Tags { get; set; } = new();
                }
                """))
            .App("App", references: ["Shop"], globalUsings: SharedLibrary.Factories, files:
            [
                ("Screens/Row.cs", """
                    using System.Collections.Generic;
                    using eQuantic.UI.Primitives;
                    using Shop;

                    namespace App;

                    public sealed class Row(Order order) : StatelessComponent
                    {
                        private string Named() => "[" + order.Name + "]";

                        private string Tagged()
                        {
                            var text = "";
                            foreach (var tag in order.Tags) text += tag + ";";
                            return text;
                        }

                        private static string Own(string name) => "(" + name + ")";

                        public override VisualNode Build(ComponentContext context) =>
                            Text(Named() + Tagged() + Own("a"), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                    }
                    """),
            ])
            .SetsNullable("Shop", "");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        var row = built.Module("Row")!;
        row.Should().Contain("name ?? '')").And.Contain("tag ?? '')").And.Contain("'(' + name + ')'");
    }

    /// <summary>A host with no MSBuild behind it hands no list, and what it compiles is read with annotations on, as a template's
    /// project has them.</summary>
    [Fact]
    public void WithNoListHanded_AnnotationsAreOn()
    {
        using var solution = App(("Screens/Home.cs", Page("\"a\""))).SetsNullable("App", "disable");
        var built = solution.Build(handSources: false);

        built.Failed.Should().BeFalse(built.Errors);
        built.Compilation.Options.NullableContextOptions.Should().Be(NullableContextOptions.Enable);
    }

    [Fact]
    public void AFileTheProjectRemoves_IsNoModule_AndAFileItLinks_IsOne()
    {
        using var solution = App(
                ("Screens/Home.cs", Page("Linked.Hi()")),
                ("Old/Retired.cs", "namespace App;\n\npublic static class Retired\n{\n    public static string Was() => \"was\";\n}\n"))
            .Removes("App", "Old/Retired.cs")
            .Links("App", "Shared/Linked.cs", "namespace App;\n\npublic static class Linked\n{\n    public static string Hi() => \"hi\";\n}\n");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Retired$was").Should().BeNull("the project removes the file, so csc never compiled it");
        built.Module("Linked$hi").Should().NotBeNull("the project links the file, and the page calls it");
        built.SiblingImportsOf("Home").Should().Contain("Linked$hi");
    }

    [Fact]
    public void TheGeneratedUsings_AreTheConfigurationsBeingBuilt_Alone()
    {
        // A Release build after a Debug one: both configurations' generated usings are under obj, and the
        // Release compile holds its own alone (#1003).
        using var solution = App(("Screens/Home.cs", Page("Flags.Read()")), ("Model/Flags.cs", Flags))
            .Write("App", Path.Combine("obj", "Release", "net10.0", "App.GlobalUsings.g.cs"),
                "global using System;\nglobal using static eQuantic.UI.Components.UI;\n")
            .Removes("App", Path.Combine("obj", "Debug", "net10.0", "App.GlobalUsings.g.cs"));
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Output.Should().NotContain("generated global-usings file", "the build reads the usings the compile holds");
        built.Output.Should().Contain("Reading the");
    }

    [Fact]
    public void WithNoListHanded_TheBuildWalksAsBefore()
    {
        // A host with no MSBuild behind it hands no list, and the directory is read as it always was.
        using var solution = App(("Model/Flags.cs", Flags), ("Screens/Home.cs", Page("Flags.Read()"))).Defines("App", "DEBUG");
        var built = solution.Build(handSources: false);

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Flags$read").Should().Contain("return 'neither';");
    }

    [Fact]
    public void AFileTheBuildGeneratedUnderObj_IsCompiled_AndIsNoModule()
    {
        // What a package or a build step writes under obj (a version class, a polyfill) is compiled, so a page
        // may read it, and it is never a module of the app's: the walk never entered obj (found in review of
        // #828). One a browser cannot run would fail the build as a module.
        using var solution = App(("Screens/Home.cs", Page("ThisAssembly.Version")))
            .Write("App", Path.Combine("obj", "Debug", "net10.0", "App.Version.cs"),
                "namespace App;\n\ninternal static class ThisAssembly\n{\n    public const string Version = \"1.2.3\";\n"
                + "    public static string Stamp() => System.IO.File.ReadAllText(\"stamp.txt\");\n}\n");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("ThisAssembly").Should().BeNull("a file the build generated is no module of the app's");
        built.Module("Home").Should().Contain("'1.2.3'", "a constant of it is read as its value");
    }

    [Fact]
    public void AFileTheCompileListsUnderTheGeneratedFolder_IsCompiledOnce()
    {
        // A build step that writes C# under obj's generated folder and adds it to Compile (the vector
        // catalog's Vectors.g.cs) reached the compilation twice, from the list and from the generated
        // folder eqc also reads, so its class was declared twice and nothing that named it bound: the
        // dashboard sample stopped on EQ2006 for every `Vectors.` it read.
        using var solution = App(("Screens/Home.cs", Page("Catalog.Name")))
            .Write("App", Path.Combine("obj", "Debug", "net10.0", "generated", "Probe", "Catalog.g.cs"),
                "namespace App;\n\ninternal static class Catalog\n{\n    public const string Name = \"catalog\";\n}\n");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain("'catalog'", "a constant of the generated class is read as its value");
    }
}
