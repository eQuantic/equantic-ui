using System.Reflection;
using eQuantic.UI.Native.Generators;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The assembly the native SDK hands an app's compiler writes what an app's own types get on every target (#2744):
/// a factory for each of its components and the form of each of its <c>[FormModel]</c> classes. Both lived in the web SDK's
/// assembly alone, so a screen and a form written once compiled in the web app and not in the Photon one. What only a
/// page served to a browser needs, the values it hydrates and the content policy, is not here.
/// </summary>
public class WhatThePhotonGeneratorWritesTests
{
    private const string App = """
        using System.ComponentModel.DataAnnotations;
        using eQuantic.UI.Native.Hosting;
        using eQuantic.UI.Primitives;
        using Shop;

        public partial class Program
        {
            public static PhotonApplication CreateApp(string[] args) =>
                PhotonApplication.CreateBuilder(args).Build().UseRoot<Checkout>();
        }

        namespace Shop
        {
            [FormModel]
            public sealed class Order
            {
                [Required] public string Name { get; set; } = "";
            }

            public sealed class Checkout : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => Place(OrderForm.Create().Fields[0].Name);
            }

            public sealed class Place(string label, ILocation? location = null) : StatelessComponent
            {
                public string Label { get; } = label;
                public bool Known { get; } = location is not null;
                public override VisualNode Build(ComponentContext context) => new Text(Label);
            }
        }
        """;

    private static IReadOnlyList<IIncrementalGenerator> Shipped() => typeof(PhotonProgramGenerator).Assembly.GetTypes()
        .Where(type => type.GetCustomAttribute<GeneratorAttribute>() is not null)
        .Select(type => (IIncrementalGenerator)Activator.CreateInstance(type)!)
        .ToList();

    [Fact]
    public void ThePhotonAssembly_HoldsTheProgram_TheFactories_AndTheForms()
    {
        Shipped().Select(generator => generator.GetType().Name).Should().BeEquivalentTo(
            ["PhotonProgramGenerator", "AppFactorySurfaceGenerator", "FormModelGenerator"]);
    }

    /// <summary>An app's whole source, with everything the assembly writes for it, compiled as a program: the factory of a
    /// component of its own, the capability that component asks for filled from the scope, and the form of its model.</summary>
    [Fact]
    public void AnAppThatComposesItsOwnComponent_CompilesWithWhatTheAssemblyWrites()
    {
        var compilation = CSharpCompilation.Create("Shop", [CSharpSyntaxTree.ParseText(App, path: "Program.cs")],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Select(path => (MetadataReference)TestReferences.Of(path)),
            // The track is experimental, and the SDK that chose it says the app means to use it.
            new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable,
                specificDiagnosticOptions: [new("EQX0001", ReportDiagnostic.Suppress)]));

        var driver = CSharpGeneratorDriver.Create(Shipped().Select(generator => generator.AsSourceGenerator()))
            .RunGeneratorsAndUpdateCompilation(compilation, out var app, out var reported);

        reported.Should().BeEmpty();
        app.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        driver.GetRunResult().GeneratedTrees.Select(tree => Path.GetFileName(tree.FilePath)).Should().BeEquivalentTo(
            ["PhotonProgram.g.cs", "PhotonEntryPoint.g.cs", "AppUI.g.cs", "OrderForm.g.cs"]);
        driver.GetRunResult().GeneratedTrees.Single(tree => tree.FilePath.EndsWith("AppUI.g.cs", StringComparison.Ordinal)).ToString()
            .Should().Contain("public static global::Shop.Place Place(string label, string? key = null)")
            .And.Contain("CapabilityScope.Resolve<global::eQuantic.UI.Primitives.ILocation>()");
    }
}
