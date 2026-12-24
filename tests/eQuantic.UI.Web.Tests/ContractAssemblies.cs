using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The assemblies an app compiles against, each read from the <c>bin/</c> of the project that builds it: what a guard
/// over the whole contract reads, where the ones beside this suite are only the ones it happens to reference.
/// </summary>
internal static class ContractAssemblies
{
    /// <summary>
    /// The assembly of every project of <c>src/</c> that declares a public API, as this configuration built it into
    /// the project's <c>bin/</c>, and the ones that are not there. The experimental native track is left out.
    /// </summary>
    public static (List<string> Built, List<string> Missing) Built()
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
            var name = NameOf(directory);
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
    public static string NameOf(string directory) =>
        Path.GetFileNameWithoutExtension(Directory.GetFiles(directory, "*.csproj").Single());

    /// <summary>The surface class <paramref name="assembly"/> says it has, from its <c>AssemblyMetadata</c>.</summary>
    public static string? SurfaceOf(IAssemblySymbol assembly) =>
        assembly.GetAttributes()
            .Where(attribute => attribute.AttributeClass?.ToDisplayString() == typeof(System.Reflection.AssemblyMetadataAttribute).FullName)
            .Select(attribute => attribute.ConstructorArguments)
            .Where(arguments => arguments.Length == 2 && arguments[0].Value as string == SurfaceClass.Key)
            .Select(arguments => arguments[1].Value as string)
            .FirstOrDefault();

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
