using eQuantic.UI.Compiler.CodeGen;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A vocabulary value crosses into the browser as eqc describes it from the REFERENCE assembly, the one MSBuild
/// resolves for an app's build (<c>obj/ref</c>), and that description is the one the implementation gives (#2073).
/// A reference assembly keeps what another assembly may reach and nothing else, so a <c>private protected</c>
/// constructor is not in it. <c>OpacityGradient.Stops</c> is data because that constructor is handed the stops: read
/// from the reference assembly, a mask's stops were left out of its hydration spec, crossed as the doubles of the
/// wire's text, and the dashboard's kept mask read "Changed on the way" where C# reads "Kept as built". The tests
/// compiled against the implementation assembly, where the constructor is, and never met it.
/// <para>
/// Every concrete public type of the vocabulary is described here from both images, and the two must agree.
/// </para>
/// </summary>
public class AValueCrossesAsItsReferenceAssemblyDescribesItTests
{
    [Fact]
    public void EveryVocabularyValue_IsDescribedAlike_FromItsReferenceAssemblyAndItsImplementation()
    {
        var implementation = typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location;
        var fromImplementation = Concrete(implementation);
        var fromReference = Concrete(ReferenceAssembly());

        Assert.True(fromImplementation.Count > 100, $"the vocabulary was read: {fromImplementation.Count} concrete types");
        Assert.Equal(fromImplementation.Keys.Order(), fromReference.Keys.Order());
        var differ = fromImplementation
            .Where(type => HydrationSpec.Of(type.Value, new HashSet<string>(), new HashSet<string>())
                != HydrationSpec.Of(fromReference[type.Key], new HashSet<string>(), new HashSet<string>()))
            .Select(type => type.Key)
            .Order()
            .ToList();
        Assert.True(differ.Count == 0,
            "described otherwise from the reference assembly an app's build reads: " + string.Join(", ", differ));
    }

    /// <summary>The kept mask's own case: a radial mask's stops are data, each offset a single.</summary>
    [Fact]
    public void AMasksStops_ReadFromTheReferenceAssembly_CrossAsSingles()
    {
        var radial = Concrete(ReferenceAssembly())["eQuantic.UI.Primitives.RadialOpacityGradient"];
        var spec = HydrationSpec.Of(radial, new HashSet<string>(), new HashSet<string>());
        Assert.Contains("stops: [{ of: OpacityStop, members: { offset: $eq$hydrate$single, opacity: $eq$hydrate$single } }]", spec);
    }

    /// <summary>The vocabulary's concrete public types, compiled against <paramref name="primitives"/>, by name.</summary>
    private static Dictionary<string, INamedTypeSymbol> Concrete(string primitives)
    {
        var vocabulary = TestReferences.Of(primitives);
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                && !Path.GetFileName(path).StartsWith("eQuantic.", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path));
        var compilation = CSharpCompilation.Create("probe", [], platform.Append(vocabulary),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var assembly = (IAssemblySymbol)compilation.GetAssemblyOrModuleSymbol(vocabulary)!;
        return Types(assembly.GlobalNamespace)
            .Where(type => type is { DeclaredAccessibility: Accessibility.Public, IsAbstract: false, IsStatic: false, IsGenericType: false }
                && type.TypeKind is TypeKind.Class or TypeKind.Struct)
            .ToDictionary(type => type.ToDisplayString());
    }

    private static IEnumerable<INamedTypeSymbol> Types(INamespaceSymbol space) =>
        space.GetTypeMembers().SelectMany(Nested).Concat(space.GetNamespaceMembers().SelectMany(Types));

    private static IEnumerable<INamedTypeSymbol> Nested(INamedTypeSymbol type) =>
        type.GetTypeMembers().SelectMany(Nested).Prepend(type);

    /// <summary>
    /// The reference assembly the build of <c>eQuantic.UI.Primitives</c> wrote for this test's configuration and
    /// framework, the file an app's build hands eqc. Its absence fails the test: a build that writes none is not the
    /// build an app takes.
    /// </summary>
    private static string ReferenceAssembly()
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var (framework, configuration) = (output.Name, output.Parent!.Name);
        var root = output;
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "eQuantic.UI.sln"))) root = root.Parent;
        Assert.NotNull(root);
        var path = Path.Combine(root!.FullName, "src", "eQuantic.UI.Primitives", "obj", configuration, framework, "ref",
            "eQuantic.UI.Primitives.dll");
        Assert.True(File.Exists(path), $"no reference assembly at {path}");
        return path;
    }
}
