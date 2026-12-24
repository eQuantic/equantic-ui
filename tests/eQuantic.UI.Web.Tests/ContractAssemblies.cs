using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every contract assembly, read from where it was built, for a guard over what an app compiles against.
/// <para>
/// None is taken from the ones a run happens to reference: each project of <c>src/</c> that declares a public API is
/// built before this suite (its project file references them all, derived from the tree), and its own assembly is read
/// from its <c>bin/</c>. Which of them are the contract is what each assembly says of itself (<c>eQuantic.Surface</c>,
/// read from its metadata), and one that is not there fails by name: a guard that silently read fewer assemblies would
/// pass over the one it missed. The native track is experimental by the build's own rule
/// (<see cref="SurfaceClass.ForProject"/>), its shells need workloads a host may not have, and it is not read.
/// </para>
/// </summary>
internal static class ContractAssemblies
{
    /// <summary>The contract assemblies, which have to be all there.</summary>
    public static IReadOnlyList<IAssemblySymbol> Read()
    {
        var (built, missing) = BuiltApiAssemblies();
        string.Join(", ", missing).Should().BeEmpty(
            "every project of src/ that declares a public API is built before this suite, and an assembly the guard "
            + "cannot read is a contract it would pass over without a word: build the solution, or the project named");

        var references = built.Select(path => TestReferences.Of(path)).ToList();
        var compilation = Compilation(references, built);
        var contract = references
            .Select(compilation.GetAssemblyOrModuleSymbol)
            .OfType<IAssemblySymbol>()
            .Where(assembly => SurfaceOf(assembly) == SurfaceClass.Contract)
            .ToList();
        contract.Select(assembly => assembly.Name).Should().Contain(
            SurfaceClass.ContractProjects().Select(AssemblyNameOf),
            "every project the build makes the contract says so in its assembly, and is read");
        return contract;
    }

    /// <summary>A compilation of <paramref name="sources"/> over every assembly <see cref="Read"/> answers, each from
    /// where it was built.</summary>
    public static CSharpCompilation Referenced(IEnumerable<SyntaxTree> sources)
    {
        var (built, _) = BuiltApiAssemblies();
        return Compilation(built.Select(path => TestReferences.Of(path)), built).AddSyntaxTrees(sources);
    }

    /// <summary>Every type of <paramref name="assembly"/> an app can see.</summary>
    public static IEnumerable<INamedTypeSymbol> TypesAnAppSees(IAssemblySymbol assembly) =>
        TypesOf(assembly.GlobalNamespace).Where(SeenByAnApp);

    /// <summary>
    /// The assembly of every project of <c>src/</c> that declares a public API, as this configuration built it into
    /// the project's <c>bin/</c>, and the ones that are not there. The experimental native track is left out.
    /// </summary>
    private static (List<string> Built, List<string> Missing) BuiltApiAssemblies()
    {
        var configuration = typeof(ContractAssemblies).Assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyConfigurationAttribute), false)
            .OfType<System.Reflection.AssemblyConfigurationAttribute>().Single().Configuration;
        var built = new List<string>();
        var missing = new List<string>();
        foreach (var directory in Directory.GetDirectories(Path.Combine(SdkProbe.RepoRoot(), "src"))
                     .Where(directory => File.Exists(Path.Combine(directory, "PublicAPI.Shipped.txt")))
                     .Where(directory => SurfaceClass.ForProject(directory) != SurfaceClass.Experimental)
                     .OrderBy(directory => directory, StringComparer.Ordinal))
        {
            var name = AssemblyNameOf(directory);
            var output = Path.Combine(directory, "bin", configuration);
            var found = Directory.Exists(output)
                ? Directory.GetDirectories(output).Select(framework => Path.Combine(framework, name + ".dll")).Where(File.Exists).ToList()
                : [];
            if (found.Count == 0) missing.Add($"{name} (no {name}.dll under {Path.GetRelativePath(SdkProbe.RepoRoot(), output)})");
            built.AddRange(found);
        }
        return (built, missing);
    }

    /// <summary>The assembly a project of <c>src/</c> builds: its project file's name, which none of them overrides.</summary>
    private static string AssemblyNameOf(string directory) =>
        Path.GetFileNameWithoutExtension(Directory.GetFiles(directory, "*.csproj").Single());

    /// <summary>The surface class <paramref name="assembly"/> says it has, from its <c>AssemblyMetadata</c>.</summary>
    private static string? SurfaceOf(IAssemblySymbol assembly) =>
        assembly.GetAttributes()
            .Where(attribute => attribute.AttributeClass?.ToDisplayString() == typeof(System.Reflection.AssemblyMetadataAttribute).FullName)
            .Select(attribute => attribute.ConstructorArguments)
            .Where(arguments => arguments.Length == 2 && arguments[0].Value as string == SurfaceClass.Key)
            .Select(arguments => arguments[1].Value as string)
            .FirstOrDefault();

    /// <summary>A compilation that reads <paramref name="assemblies"/> over what this run executes on, without the
    /// run's own copies of the assemblies at <paramref name="paths"/>: each is read once, from where it was built.</summary>
    public static CSharpCompilation Compilation(IEnumerable<MetadataReference> assemblies, IReadOnlyCollection<string> paths) =>
        CSharpCompilation.Create("eq-contract-surface", references: Framework(paths).Concat(assemblies),
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    private static IEnumerable<INamedTypeSymbol> TypesOf(INamespaceSymbol space) =>
        space.GetTypeMembers().SelectMany(Nested).Concat(space.GetNamespaceMembers().SelectMany(TypesOf));

    private static IEnumerable<INamedTypeSymbol> Nested(INamedTypeSymbol type) =>
        type.GetTypeMembers().SelectMany(Nested).Prepend(type);

    /// <summary>Whether an app sees <paramref name="type"/>: it is public, or protected and so seen by a class
    /// that derives from the one holding it, and so is every type around it.</summary>
    private static bool SeenByAnApp(INamedTypeSymbol type) =>
        type.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal
        && (type.ContainingType is null || SeenByAnApp(type.ContainingType));

    /// <summary>What this run executes on, the framework and the packages, which a contract assembly's own types
    /// are built over, but for the run's copy of an assembly <paramref name="paths"/> holds, by its identity's
    /// name: the same assembly twice is two candidates for one name.</summary>
    public static IEnumerable<MetadataReference> Framework(IReadOnlyCollection<string> paths)
    {
        var read = paths.Select(path => System.Reflection.AssemblyName.GetAssemblyName(path).Name).ToHashSet(StringComparer.Ordinal);
        return ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => !read.Contains(System.Reflection.AssemblyName.GetAssemblyName(path).Name!))
            .Select(path => TestReferences.Of(path));
    }
}
