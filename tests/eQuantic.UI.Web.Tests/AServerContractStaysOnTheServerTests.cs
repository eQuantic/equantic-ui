using System.Reflection;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A page fulfils a contract the SERVER calls, its metadata, its assets or its data, with no attribute of its own, and
/// nothing of it reaches the browser: the interface's method is <c>[ServerOnly]</c>, and so is whoever implements it
/// (#2552). Each crossed with everything its body named, code no browser calls, and once the build asked the builders for
/// a twin the runtime does not have, every page that states its title was refused. Compiled over the contract assemblies
/// themselves, so an interface that loses its mark fails here.
/// </summary>
public class AServerContractStaysOnTheServerTests
{
    private const string Head = """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Server.Assets;
        using eQuantic.UI.Server.Metadata;
        using eQuantic.UI.Web;
        using System.Linq;

        namespace App;


        """;

    private const string Built = " public override VisualNode Build(ComponentContext context) => new Text(\"p\", TypeRole.BodyM); }";

    [Theory]
    [InlineData("public class Page : StatelessComponent, IHandleMetadata { public void ConfigureMetadata(SeoBuilder seo) { seo.Title(\"kept\").Description(\"kept\"); }", "IHandleMetadata's, as the wiki writes it")]
    [InlineData("public class Page : StatelessComponent, IHandleMetadata { public void ConfigureMetadata(SeoBuilder seo) => seo.Title(\"kept\");", "an expression body")]
    [InlineData("public class Page : StatelessComponent, IHandleMetadata { void IHandleMetadata.ConfigureMetadata(SeoBuilder seo) => seo.Title(\"kept\");", "an explicit implementation")]
    [InlineData("public class Page : StatelessComponent, IRequireAssets { public void ConfigureAssets(AssetBuilder assets) { assets.AddStylesheet(\"kept\"); assets.AddScript(\"kept\"); }", "IRequireAssets'")]
    [InlineData("public class Page : StatefulComponent, IServerPrefetch { public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken cancellationToken) { System.IO.File.ReadAllText(\"kept\"); return System.Threading.Tasks.Task.CompletedTask; }", "IServerPrefetch's")]
    [InlineData("public abstract class Described : StatelessComponent, IHandleMetadata { public abstract void ConfigureMetadata(SeoBuilder seo); } public class Page : Described { public override void ConfigureMetadata(SeoBuilder seo) => seo.Title(\"kept\");", "an override of a base page's")]
    [InlineData("public abstract class Described : StatelessComponent { public void ConfigureMetadata(SeoBuilder seo) => seo.Title(\"kept\"); } public class Page : Described, IHandleMetadata {", "a base's that does not name the contract")]
    [InlineData("public abstract class Described : StatelessComponent { public virtual void ConfigureMetadata(SeoBuilder seo) => seo.Title(\"kept\"); } public class Page : Described, IHandleMetadata { public override void ConfigureMetadata(SeoBuilder seo) { base.ConfigureMetadata(seo); seo.Description(\"kept\"); }", "a base's that every page overrides")]
    [InlineData("public partial class Page : StatelessComponent, IHandleMetadata { public partial void ConfigureMetadata(SeoBuilder seo); } public partial class Page { public partial void ConfigureMetadata(SeoBuilder seo) => seo.Title(\"kept\");", "a partial method in two halves")]
    [InlineData("public interface IDescribed : IHandleMetadata { string Title { get; } void IHandleMetadata.ConfigureMetadata(SeoBuilder seo) => seo.Title(Title + \"kept\"); } public class Page : StatelessComponent, IDescribed { public string Title => \"x\";", "an interface's default")]
    public void WhatFulfilsIt_IsLeftOutOfTheTwin(string page, string what)
    {
        var (errors, modules) = Compile(Head + page + Built);

        errors.Should().BeEmpty(what);
        string.Concat(modules.Values).Should().NotContain("kept", what).And.NotContainAny("configureMetadata", "configureAssets", "prefetchAsync");
    }

    /// <summary>The class that writes the method names no base at all, and one that derives from it names the contract. A
    /// page reads what else the class has.</summary>
    [Fact]
    public void APlainClassThatNamesNothing_KeepsWhatItsDerivedOneFulfils()
    {
        var (errors, modules) = Compile(Head + "public class SeoText { public string Label => \"l\"; public void ConfigureMetadata(SeoBuilder seo) => seo.Title(\"kept\"); } "
            + "public class PageSeo : SeoText, IHandleMetadata { } "
            + "public class Page : StatelessComponent { private string Of() => new PageSeo().Label;"
            + Built.Replace("\"p\"", "Of()"));

        errors.Should().BeEmpty();
        modules["SeoText"].Should().Contain("label").And.NotContain("kept").And.NotContain("configureMetadata");
    }

    /// <summary>An abstract method has no body to keep, so the overrides of the classes that name no contract cross as they
    /// did, beside the one that fulfils it.</summary>
    [Fact]
    public void AnOverrideBesideTheOneThatFulfilsIt_Crosses()
    {
        var (errors, modules) = Compile(Head + "public interface IReport { [ServerOnly] string Text(); } "
            + "public abstract class Line { public abstract string Text(); } "
            + "public class Plain : Line { public override string Text() => \"crossed\"; } "
            + "public class Report : Line, IReport { public override string Text() => \"kept\"; } "
            + "public class Page : StatelessComponent { private string Of() => new Plain().Text();"
            + Built.Replace("\"p\"", "Of()"));

        errors.Should().BeEmpty();
        modules["Plain"].Should().Contain("crossed");
        string.Concat(modules.Values).Should().NotContain("kept");
    }

    /// <summary>
    /// What a build reads of the app to answer the question is read once, whatever file asks: eqc makes a compilation for
    /// each file it converts, and each read every type of the app again. A compilation of the same source answers from the
    /// build's, and one whose file says something else answers for itself.
    /// </summary>
    [Fact]
    public void TheAppIsReadOnceForABuild()
    {
        const string Source = "using eQuantic.UI.Primitives; namespace App; public interface IReport { [ServerOnly] string Text(); } "
            + "public class Line { public string Text() => \"t\"; } public class Report : Line, IReport { }";
        var build = ContractAssemblies.Referenced([CSharpSyntaxTree.ParseText(Source, path: "Line.cs")]);
        var models = new SemanticModelProvider();
        models.SetProjectCompilation(build);

        var again = CSharpSyntaxTree.ParseText(Source, path: "Line.cs");
        ReadFor(models.GetSemanticModel(again).Compilation).Should().BeSameAs(build);

        var edited = CSharpSyntaxTree.ParseText(Source.Replace(", IReport", ""), path: "Line.cs");
        var other = models.GetSemanticModel(edited).Compilation;
        ReadFor(other).Should().BeSameAs(other);
    }

    /// <summary>A method of the app's own that takes a builder is told what keeps it on the server, and kept there it
    /// builds.</summary>
    [Fact]
    public void AMethodThatTakesABuilder_IsRefusedUnlessItIsServerOnly()
    {
        const string Page = "public class Page : StatelessComponent, IHandleMetadata { public void ConfigureMetadata(SeoBuilder seo) => Social(seo); "
            + "@private static void Social(SeoBuilder seo) { seo.Title(\"kept\"); }";

        Compile(Head + Page.Replace("@", "") + Built).Errors.Should().NotBeEmpty().And.OnlyContain(error => error.Contains("EQ2010") && error.Contains("[ServerOnly]"));
        var kept = Compile(Head + Page.Replace("@", "[ServerOnly] ") + Built);
        kept.Errors.Should().BeEmpty();
        kept.Modules["Page"].Should().NotContain("kept");
    }

    /// <summary>A method that says <c>[ServerAction]</c> is one, whatever the contract it fulfils says: the page calls it,
    /// and the server answers.</summary>
    [Fact]
    public void AServerActionThatFulfilsOne_IsAnAction()
    {
        var (errors, modules) = Compile(Head + "public interface ILoads { [ServerOnly] System.Threading.Tasks.Task<int> Load(); } "
            + "public class Page : StatefulComponent, ILoads { private int _at; [ServerAction] public async System.Threading.Tasks.Task<int> Load() { "
            + "await System.Threading.Tasks.Task.Yield(); return \"kept\".Length; } "
            + "private async System.Threading.Tasks.Task Take() { _at = await Load(); } protected override void OnMount() => _ = Take();" + Built);

        errors.Should().BeEmpty();
        modules["Page"].Should().Contain("invoke(").And.NotContain("kept");
    }

    /// <summary>The element contract is the runtime's: an element of the app's that renders its children reads each
    /// through it.</summary>
    [Fact]
    public void AnElementThatRendersItsChildren_Builds()
    {
        var (errors, modules) = Compile(Head + """
            public sealed class Frame : HtmlElement
            {
                public override HtmlNode Render()
                {
                    return new HtmlNode { Tag = "section", Children = Children.Select(child => child.Render()).ToList() };
                }
            }
            """);

        errors.Should().BeEmpty();
        modules["Frame"].Should().Contain(".render()");
    }

    /// <summary>The compilation the rule reads to answer for one, asked of the compiler's own copy of it: the rule is
    /// shared source, internal to each assembly that compiles it.</summary>
    private static object? ReadFor(Compilation compilation) =>
        typeof(ComponentCompiler).Assembly.GetType("eQuantic.UI.ServerContract", throwOnError: true)!
            .GetMethod("ReadFor", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [compilation]);

    private static (IReadOnlyList<string> Errors, IReadOnlyDictionary<string, string> Modules) Compile(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, path: "Page.cs");
        var compilation = ContractAssemblies.Referenced([tree, CSharpSyntaxTree.ParseText("global using System; global using System.Collections.Generic;")]);
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error)
            .Select(diagnostic => diagnostic.ToString()).Should().BeEmpty("the page is C# that compiles");
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        var results = compiler.CompileSource(source, "Page.cs").ToList();
        return (results.SelectMany(result => result.Errors).Select(error => $"{error.Code}: {error.Message}").Distinct().ToList(),
            results.GroupBy(result => result.ComponentName)
                .ToDictionary(group => group.Key, group => group.First().TypeScript ?? ""));
    }
}
