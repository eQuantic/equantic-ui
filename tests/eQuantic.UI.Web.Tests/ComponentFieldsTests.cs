using System.Reflection;
using System.Runtime.Loader;
using eQuantic.UI.Generators;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Which fields of a component a test counts as crossing, where the SDK's generator read the component's assembly and
/// where it did not (#2726): an app of its own, compiled over a library, as two projects of a solution are.
/// </summary>
public class ComponentFieldsTests
{
    private const string Library = """
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using eQuantic.UI.Primitives;

        namespace Library;

        public abstract class Loads : StatelessComponent, IServerPrefetch
        {
            private string _data = "none";
            protected string Data => _data;

            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                _data = "loaded";
                return Task.CompletedTask;
            }
        }
        """;

    private const string App = """
        using eQuantic.UI.Primitives;

        namespace App;

        public sealed class Bare : Library.Loads
        {
            public override VisualNode Build(ComponentContext context) => new Text(Data);
        }

        public sealed class Dressed : Library.Loads
        {
            private readonly string _own = "own";
            public override VisualNode Build(ComponentContext context) => new Text(_own + Data);
        }
        """;

    private static IEnumerable<string> Crossing(string component, bool isRead, string app = App)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .Append(TestReferences.Of(typeof(VisualNode).Assembly.Location))
            .ToList();
        var context = new AssemblyLoadContext(null);
        var library = Compiled("Library", Library, references);
        Load(library);
        Compilation read = Compiled("App", app, [.. references, library.ToMetadataReference()]);
        if (isRead) CSharpGeneratorDriver.Create(new HydrationManifestGenerator()).RunGeneratorsAndUpdateCompilation(read, out read, out _);

        return ComponentFields.Of(Load(read).GetType(component, throwOnError: true)!).Crossing.Select(field => field.Name);

        Assembly Load(Compilation compilation)
        {
            using var image = new MemoryStream();
            compilation.Emit(image).Diagnostics.Where(said => said.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
            image.Position = 0;
            return context.LoadFromStream(image);
        }
    }

    private static CSharpCompilation Compiled(string name, string code, IEnumerable<MetadataReference> references) => CSharpCompilation.Create(
        name, [CSharpSyntaxTree.ParseText(code)], references,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    [Fact]
    public void AComponentTheGeneratorRead_AndNamedNothingOf_HasNothingThatCrosses()
    {
        Crossing("App.Bare", isRead: true).Should().BeEmpty("the base is another project's, which this manifest says nothing of");
        Crossing("App.Dressed", isRead: true).Should().Equal("_own");
    }

    [Fact]
    public void AnAppWhoseOneLoaderHasNoMemberOfItsOwn_IsReadToo()
    {
        var app = App[..App.IndexOf("public sealed class Dressed", StringComparison.Ordinal)];

        Crossing("App.Bare", isRead: true, app).Should().BeEmpty();
    }

    [Fact]
    public void AComponentNoGeneratorRead_CarriesAllItHolds()
    {
        Crossing("App.Bare", isRead: false).Should().Contain("_data");
        Crossing("App.Dressed", isRead: false).Should().Contain(["_own", "_data"]);
    }
}
