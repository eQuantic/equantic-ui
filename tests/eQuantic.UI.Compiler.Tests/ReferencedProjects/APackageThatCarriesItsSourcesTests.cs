using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A package of write-once C# reaches the browser as a project the app references does (#2207): it packs its
/// sources with a marker, <c>EqSourceLibrary.marker</c>, and the app's build compiles what its pages reach of
/// them, in the package's own scope and with the compile items and constants its own compiler used. Built as the
/// SDK builds a solution that references one (<see cref="Solution.SourcePackage"/>): the package's assembly is in
/// the reference list, its marker stands in the list of projects for the project file it has none of, and the
/// restore graph names it a package.
/// <para>
/// And a type is the runtime's by the assembly that declares it, never by its namespace alone: the formula
/// engine's package is declared in <c>eQuantic.UI.Sheet.Formulas</c>, which starts like the spreadsheet engine's
/// namespace, and every question the compiler asked of a namespace answered that the runtime carried it.
/// </para>
/// </summary>
public class APackageThatCarriesItsSourcesTests
{
    private const string Tax =
        """
        namespace Vendor;

        public static class Tax
        {
            public static int Of(int amount) => amount / 5;
        }
        """;

    /// <summary>Server code beside the types a page uses: it reads a file, and no page names it.</summary>
    private const string Archive =
        """
        namespace Vendor;

        public sealed class Archive(string root)
        {
            public bool Holds(string name) => File.Exists(Path.Combine(root, name));
        }
        """;

    private static string Home(string space) =>
        $$"""
        using eQuantic.UI.Primitives;
        using {{space}};

        namespace App.Screens;

        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text(Tax.Of(100).ToString(), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }
        """;

    private static string Declares(string space) =>
        $$"""
        namespace {{space}};

        public static class Tax
        {
            public static int Of(int amount) => amount / 5;
        }
        """;

    private static void ItIsNotImportedFromTheRuntime(Built built, string because) =>
        built.Module("Home").Should().NotMatchRegex(@"import\s*\{[^}]*(?<![\w$])Tax(\$\w+)?(?![\w$])[^}]*\}\s*from\s*""@equantic/runtime""", because);

    private static Solution Of(string package, string home, params (string Path, string Text)[] files) =>
        new Solution()
            .SourcePackage(package, files: files)
            .App("App", references: [package], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", home)]);

    /// <summary>A package written by someone else: its static class is a module of the bundle, the page imports it,
    /// and the page computes in the browser what it computes on the server.</summary>
    [Fact]
    public void ATypeOfAPackageThatCarriesItsSources_IsAModuleThePageImports()
    {
        using var solution = Of("Vendor", Home("Vendor"), ("Tax.cs", Tax), ("Archive.cs", Archive));
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Errors.Should().BeEmpty();
        built.Module("Tax$of").Should().Contain("export function Tax$of(amount");
        built.SiblingImportsOf("Home").Should().Contain("Tax$of");
        built.Output.Should().Contain("Compiling 1 referenced project(s) from source: Vendor");
    }

    /// <summary>A type no written module names is never compiled, whatever else the package holds, and the global
    /// usings its build generated are compiled and no module.</summary>
    [Fact]
    public void ATypeNoPageReaches_IsNeverCompiled_AndTheGeneratedFilesAreNoModule()
    {
        using var solution = Of("Vendor", Home("Vendor"), ("Tax.cs", Tax), ("Archive.cs", Archive));
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().BeEquivalentTo(["Home", "Tax$of"],
            "the build writes the app's own type and what it reaches, and the package's Archive reads a file nobody names");
        File.ReadAllText(solution.MarkerOf("Vendor")).Should().Contain("compiled: obj/Debug/net10.0/Vendor.GlobalUsings.g.cs",
            "the marker keeps apart what the package's build generated, as the sources list does for a project");
    }

    /// <summary>
    /// The case that decided the route: the formula engine's package is declared in a namespace that starts like the
    /// spreadsheet engine's, and by any other root the runtime carries. The compiler answered from the namespace, so
    /// the page imported the type from <c>@equantic/runtime</c>, which exports no such class.
    /// </summary>
    [Theory]
    [InlineData("eQuantic.UI.Sheet.Formulas")]
    [InlineData("eQuantic.UI.Sheet")]
    [InlineData("eQuantic.UI.Primitives.Extras")]
    [InlineData("eQuantic.UI.Components.Extras")]
    [InlineData("eQuantic.UI.Code.Extras")]
    [InlineData("eQuantic.UI.Spreadsheets.Extras")]
    public void ATypeInANamespaceTheRuntimeCarries_IsAModuleWhenAnotherAssemblyDeclaresIt(string space)
    {
        using var solution = Of("Vendor", Home(space), ("Tax.cs", Declares(space)));
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Tax$of").Should().Contain("export function Tax$of");
        built.SiblingImportsOf("Home").Should().Contain("Tax$of", "the package's module is a sibling of the page's");
        ItIsNotImportedFromTheRuntime(built, "the runtime exports no Tax: the package's assembly is not one it carries");
    }

    /// <summary>The same assembly rule for a project the app references: it too is compiled from its source, and its
    /// namespaces say nothing of what the runtime carries.</summary>
    [Fact]
    public void ATypeOfAProjectInTheEnginesNamespace_IsAModuleToo()
    {
        const string space = "eQuantic.UI.Sheet.Formulas";
        using var solution = new Solution()
            .Library("Vendor", files: [("Tax.cs", Declares(space))])
            .App("App", references: ["Vendor"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", Home(space))]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.SiblingImportsOf("Home").Should().Contain("Tax$of");
        ItIsNotImportedFromTheRuntime(built, "the runtime exports no Tax");
    }

    /// <summary>A package with no marker has no source for the build to read, and no type of it a twin: the namespace
    /// does not make it the runtime's, so the page that names it is refused as any package's is (EQ2004), where it was
    /// written as an import of a name the runtime does not export.</summary>
    [Fact]
    public void ATypeOfAPackageWithNoMarker_IsRefused_WhateverItsNamespaceSays()
    {
        const string space = "eQuantic.UI.Sheet.Formulas";
        using var solution = new Solution()
            .Package("Vendor", ("Tax.cs", Declares(space)))
            .App("App", references: ["Vendor"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", Home(space))]);
        var built = solution.Build();

        built.Failed.Should().BeTrue("the browser has no name for a package's type");
        built.ErrorsIn("App").Should().ContainSingle().Which.Should().Contain("error EQ2004").And.Contain("'Vendor'");
    }

    /// <summary>The package is compiled with the constants its own compiler used, which the marker holds: the branch a
    /// build of its own chose is the one a page reads.</summary>
    [Fact]
    public void ThePackageIsCompiledWithTheConstantsItsMarkerHolds()
    {
        const string source =
            """
            namespace Vendor;

            public static class Tax
            {
                public static int Of(int amount) =>
            #if QUARTER
                    amount / 4;
            #else
                    amount / 5;
            #endif
            }
            """;
        using var solution = Of("Vendor", Home("Vendor"), ("Tax.cs", source)).Defines("Vendor", "QUARTER");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        File.ReadAllText(solution.MarkerOf("Vendor")).Should().StartWith("symbols: QUARTER");
        built.Module("Tax$of").Should().Contain("/ 4").And.NotContain("/ 5");
    }

    /// <summary>A package that references another that carries its sources: the restore graph lists each as a package,
    /// and the second is compiled first and referenced by the first, so a type of it named in a signature resolves.</summary>
    [Fact]
    public void APackageThatReferencesAnotherPackageOfSources_IsCompiledAfterIt()
    {
        const string inner =
            """
            namespace Inner;

            public sealed record Rate(int Divisor);
            """;
        const string outer =
            """
            using Inner;

            namespace Vendor;

            public static class Tax
            {
                public static Rate Standard => new(5);
                public static int Of(int amount, Rate rate) => amount / rate.Divisor;
            }
            """;
        const string home =
            """
            using eQuantic.UI.Primitives;
            using Vendor;

            namespace App.Screens;

            public sealed class Home : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) =>
                    Text(Tax.Of(100, Tax.Standard).ToString(), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
            }
            """;
        using var solution = new Solution()
            .SourcePackage("Inner", files: [("Rate.cs", inner)])
            .SourcePackage("Vendor", references: ["Inner"], files: [("Tax.cs", outer)])
            .App("App", references: ["Vendor"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", home)]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Output.Should().Contain("Compiling 2 referenced project(s) from source: Inner, Vendor");
        built.SiblingImportsOf("Tax").Should().Contain("Rate");
        built.Module("Rate").Should().Contain("export class Rate");
    }

    /// <summary>A marker that names a file the package does not carry stops the build, saying so: read as fewer files,
    /// the package would be compiled from less than it was written in, and fail on a name nothing declares.</summary>
    [Fact]
    public void AMarkerThatNamesAFileThePackageDoesNotCarry_StopsTheBuild()
    {
        using var solution = Of("Vendor", Home("Vendor"), ("Tax.cs", Tax));
        solution.Write("Vendor", "EqSourceLibrary.marker", "symbols: \nnullable: enable\nTax.cs\nMissing.cs\n");
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain("error EQ0001").And.Contain("names a file the package does not carry: 'Missing.cs'");
    }

    /// <summary>A marker is the package's own: a path that leaves its directory is a marker written to read a file of
    /// the machine, and is refused.</summary>
    [Fact]
    public void AMarkerThatNamesAFileOutsideThePackage_StopsTheBuild()
    {
        using var solution = Of("Vendor", Home("Vendor"), ("Tax.cs", Tax));
        solution.Write("Vendor", "EqSourceLibrary.marker", "symbols: \nnullable: enable\nTax.cs\n../../../../../../etc/hosts\n");
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain("error EQ0001").And.Contain("names a file outside its package");
    }

    /// <summary>A marker that does not say the package's nullable context stops the build (#3321): read as a package that
    /// leaves annotations off, or as one that turns them on, it would be compiled as its compiler did not.</summary>
    [Theory]
    [InlineData("symbols: \nTax.cs\n")]
    [InlineData("symbols: \nnullable: sometimes\nTax.cs\n")]
    public void AMarkerWithNoNullableContext_StopsTheBuild(string marker)
    {
        using var solution = Of("Vendor", Home("Vendor"), ("Tax.cs", Tax));
        solution.Write("Vendor", "EqSourceLibrary.marker", marker);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain("error EQ0001").And.Contain("does not say the package's nullable context");
    }

    /// <summary>A marker that does not start with the package's symbols is no marker.</summary>
    [Fact]
    public void AMarkerWithNoSymbols_StopsTheBuild()
    {
        using var solution = Of("Vendor", Home("Vendor"), ("Tax.cs", Tax));
        solution.Write("Vendor", "EqSourceLibrary.marker", "Tax.cs\n");
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain("error EQ0001").And.Contain("does not start with the package's symbols");
    }
}
