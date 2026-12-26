using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A type parameter is no type of a module (#2661). The emitter collects what a component imports from the names its
/// declarations state, and a parameter was one of them: <c>List&lt;T&gt; next</c> made the module import <c>T</c>, from
/// the runtime or from <c>./T</c>, which the runtime's own build refuses, and a parameter that has the name of a type of
/// the app's brought that type's module in. Each place a component states a type has a row of its own, since each was
/// read alone.
/// </summary>
public sealed class ATypeParameterIsNoTypeToImportTests
{
    /// <summary>A member of a component that states its type parameter, <c>Item</c>, in one place, and no other type.</summary>
    public static TheoryData<string, string> Stated() => new()
    {
        { "a local", "static int Go<Item>(Item one) { Item kept = one; return kept == null ? 0 : 1; }" },
        { "a local's type argument", "static int Go<Item>(Item one) { List<Item> all = [one]; return all.Count; }" },
        { "a local's array", "static int Go<Item>(Item one) { Item[] all = [one]; return all.Length; }" },
        { "a local's nullable", "static int Go<Item>(Item? one) where Item : struct { Item? kept = one; return kept == null ? 0 : 1; }" },
        { "a local's tuple", "static int Go<Item>(Item one) { (Item Kept, int N) held = (one, 1); return held.N; }" },
        { "a foreach", "static int Go<Item>(List<Item> all) { var n = 0; foreach (Item one in all) n++; return n; }" },
        { "a parameter and the return", "static Item Go<Item>(Item one) => one;" },
        { "a lambda's parameter", "static int Go<Item>(Item one) { Func<Item, int> read = (Item each) => 1; return read(one); }" },
        { "a local function's own", "static int Go(int n) { Item Same<Item>(Item one) { Item kept = one; return kept; } return Same(n); }" },
        { "a type argument written", "static int Go<Item>(Item one) => Other<Item>(one); static int Other<U>(U one) => 1;" },
    };

    [Theory]
    [MemberData(nameof(Stated))]
    public void AComponentsGenericMethod_DoesNotBringInTheTypeOfItsParametersName(string what, string member)
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Item.cs", "namespace App.Model;\n\npublic class Item\n{\n    public string Name = \"item\";\n}\n"),
            ("Screens/Home.cs", Component("Home", member)),
            ("Screens/Other.cs", "using App.Model;\nusing eQuantic.UI.Primitives;\n\nnamespace App.Screens;\n\npublic sealed class Other : StatelessComponent\n{\n"
                + "    public override VisualNode Build(ComponentContext context)\n    {\n        Item one = new();\n"
                + "        return Text(one.Name, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);\n    }\n}\n"),
        ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Imported(built.Module("Other")!).Should().Contain("Item", "the app has a type of that name, which a module that means it imports");
        Imported(built.Module("Home")!).Should().NotContain("Item", $"{what} states the method's own parameter:\n{built.Module("Home")}");
    }

    /// <summary>What decides is the symbol a name binds, not the name: beside a method whose parameter is called so, a
    /// method that means the app's type imports it.</summary>
    [Fact]
    public void AMethodThatMeansTheType_ImportsIt_BesideOneWhoseParameterHasItsName()
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Item.cs", "namespace App.Model;\n\npublic class Item\n{\n    public string Name = \"item\";\n}\n"),
            ("Screens/Home.cs", Component("Home", "static int Go<Item>(Item one) { Item kept = one; return kept == null ? 0 : 1; } static string Made() { Item one = new(); return one.Name; }")),
        ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Imported(built.Module("Home")!).Should().Contain("Item", $"Made() makes one:\n{built.Module("Home")}");
    }

    /// <summary>A component's own parameters are the same, and a property states them where no other member does.</summary>
    [Fact]
    public void AGenericComponent_DoesNotBringInTheTypeOfItsParametersName()
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Item.cs", "namespace App.Model;\n\npublic class Item\n{\n    public string Name = \"item\";\n}\n"),
            ("Screens/Listing.cs", "using System.Collections.Generic;\nusing App.Model;\nusing eQuantic.UI.Primitives;\n\nnamespace App.Screens;\n\n"
                + "public sealed class Listing<Item> : StatelessComponent\n{\n    public Item? Chosen { get; init; }\n    public List<Item> Rows { get; init; } = [];\n"
                + "    private Item? _last;\n    public override VisualNode Build(ComponentContext context) =>\n"
                + "        Text(\"\" + Chosen + _last + Rows.Count, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);\n}\n"),
        ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Imported(built.Module("Listing")!).Should().NotContain("Item", $"it is the component's own parameter:\n{built.Module("Listing")}");
    }

    /// <summary>The playground compiles a file alone and knows no module of the app, so what it cannot place it reads as
    /// the runtime's: every parameter was imported from there.</summary>
    [Theory]
    [MemberData(nameof(Stated))]
    public void AFileCompiledAlone_ImportsNoParameterFromTheRuntime(string what, string member)
    {
        foreach (var annotations in new[] { true, false })
        {
            var written = new ComponentCompiler { TypeAnnotations = annotations }
                .CompileSource(Component("Home", member), "Home.cs").Single(result => result.ComponentName == "Home");

            written.Success.Should().BeTrue(string.Join("; ", written.Errors.Select(error => error.Message)));
            Imported(written.TypeScript).Should().NotContain("Item", $"{what}, with annotations {annotations}:\n{written.TypeScript}");
        }
    }

    /// <summary>A type of another file binds no symbol there, and beside a parameter of its name it is still what a
    /// method that means it names.</summary>
    [Fact]
    public void AFileCompiledAlone_StillImportsATypeOfAnotherFile_BesideAParameterOfItsName()
    {
        var written = new ComponentCompiler { TypeAnnotations = false, SymbolsAreAuthoritative = false }.CompileSource(Component("Home",
            "static int Go<Item>(Item one) { Item kept = one; return kept == null ? 0 : 1; } static string Made() { Item one = new Item(); return one.Name; }"),
            "Home.cs").Single(result => result.ComponentName == "Home");

        written.Success.Should().BeTrue(string.Join("; ", written.Errors.Select(error => error.Message)));
        Imported(written.TypeScript).Should().Contain("Item", $"Made() makes one:\n{written.TypeScript}");
    }

    /// <summary>Plain JavaScript has no type parameters, and TypeScript keeps them (#1845 for a class's own).</summary>
    [Theory]
    [InlineData(true, "static go<Item>(")]
    [InlineData(false, "static go(")]
    public void AComponentsGenericMethod_DeclaresItsParametersInTypeScriptAlone(bool annotations, string signature)
    {
        var module = new ComponentCompiler { TypeAnnotations = annotations }
            .CompileSource(Component("Home", "static Item Go<Item>(Item one) => one;"), "Home.cs").Single().TypeScript;

        module.Should().Contain(signature);
    }

    private static string Component(string name, string member) =>
        "using System;\nusing System.Collections.Generic;\nusing App.Model;\nusing eQuantic.UI.Primitives;\n\nnamespace App.Screens;\n\n"
        + $"public sealed class {name} : StatelessComponent\n{{\n    public {member.Replace("; static ", ";\n    public static ").Replace("} static ", "}\n    public static ")}\n\n"
        + "    public override VisualNode Build(ComponentContext context) => new Text(\"home\", TypeRole.BodyM);\n}\n";

    private static IReadOnlyList<string> Imported(string module) =>
        Regex.Matches(module, @"import \{([^}]*)\} from").SelectMany(match => match.Groups[1].Value.Split(',')).Select(name => name.Trim()).ToList();
}
