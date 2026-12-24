using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The SDK's own code is written in C# 15, and its public surface stays in C# 14's shapes (#2018).
/// <para>
/// Inside the SDK a union or a closed hierarchy is a tool like any other. On the contract, what an app
/// compiles against, it would be a shape an app on the .NET 10 SDK's C# 14 cannot read: a union is a
/// struct whose cases its compiler does not convert to, and a closed class has constructors its compiler
/// refuses to call. So no type an app can see in a contract assembly is either, and this reads the built
/// assemblies to say so, through the compiler that knows both (Roslyn 5.9, the one eqc carries), by the
/// symbol's own <c>IsUnion</c> and <c>IsClosed</c>.
/// </para>
/// <para>
/// EVERY contract assembly is read, never only the ones this run happens to reference: each project of
/// <c>src/</c> that declares a public API is built before this suite (its project file references them all,
/// derived from the tree), and its own assembly is read from its <c>bin/</c>. Which of them are the contract
/// is what each assembly says of itself (<c>eQuantic.Surface</c>, read from its metadata), and one that is not
/// there fails the guard by name: a guard that silently read fewer assemblies would pass over the one it missed.
/// The native track is experimental by the build's own rule (<see cref="SurfaceClass.ForProject"/>), its shells
/// need workloads a host may not have, and it is not read.
/// </para>
/// </summary>
public class ContractSurfaceLanguageTests
{
    [Fact]
    public void NoTypeAnAppSeesInTheContract_IsAUnionOrAClosedType()
    {
        var (built, missing) = ContractAssemblies.Built();
        string.Join(", ", missing).Should().BeEmpty(
            "every project of src/ that declares a public API is built before this suite, and an assembly the guard "
            + "cannot read is a contract it would pass over without a word: build the solution, or the project named");

        var references = built.Select(path => TestReferences.Of(path)).ToList();
        var compilation = Compilation(references, built);
        var contract = references
            .Select(compilation.GetAssemblyOrModuleSymbol)
            .OfType<IAssemblySymbol>()
            .Where(assembly => ContractAssemblies.SurfaceOf(assembly) == SurfaceClass.Contract)
            .ToList();
        contract.Select(assembly => assembly.Name).Should().Contain(
            SurfaceClass.ContractProjects().Select(ContractAssemblies.NameOf),
            "every project the build makes the contract says so in its assembly, and is read");

        var shapes = CSharp15Shapes(contract);

        string.Join(Environment.NewLine, shapes).Should().BeEmpty(
            "the contract is what an app on C# 14 compiles against: a union or a closed type belongs inside the "
            + "SDK, internal, and the public shape stays one C# 14 reads (a class with a private protected "
            + "constructor and a visitor, as Pattern is)");
    }

    /// <summary>
    /// The instrument, in the condition it exists for: an assembly compiled as the SDK compiles one, with the
    /// SDK's own copy of the types C# 15 asks of the runtime, holding a public union, a public closed record,
    /// a union a derived class can see, and the same shapes kept internal or private. The guard names the
    /// three an app sees and none of the others.
    /// </summary>
    [Fact]
    public void TheGuardNamesEveryUnionAndClosedTypeAnAppSees_AndNoneItDoesNot()
    {
        const string source = """
            namespace Scratch
            {
                public sealed record Cat(string Name);
                public sealed record Dog(string Name);

                public union Pet(Cat, Dog);

                public closed record Shape;
                public sealed record Circle(float Radius) : Shape;

                public class Holder
                {
                    protected union Seen(Cat, Dog);
                    private union Unseen(Cat, Dog);
                }

                internal union Kept(Cat, Dog);
                internal closed record Quiet;
                internal sealed record Loud : Quiet;
            }
            """;
        var runtimeTypes = Directory.GetFiles(Path.Combine(SdkProbe.RepoRoot(), "src", "Shared", "CSharp15"), "*.cs")
            .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), Preview, path));
        var scratch = CSharpCompilation.Create("eQuantic.UI.Scratch",
            [CSharpSyntaxTree.ParseText(source, Preview), .. runtimeTypes],
            ContractAssemblies.Framework([]),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        using var image = new MemoryStream();
        var emitted = scratch.Emit(image);
        emitted.Success.Should().BeTrue(string.Join(Environment.NewLine, emitted.Diagnostics));

        var reference = MetadataReference.CreateFromImage(image.ToArray());
        var read = (IAssemblySymbol)Compilation([reference], []).GetAssemblyOrModuleSymbol(reference)!;
        CSharp15Shapes([read]).Should().Equal(
            "eQuantic.UI.Scratch: Scratch.Holder.Seen is a union",
            "eQuantic.UI.Scratch: Scratch.Pet is a union",
            "eQuantic.UI.Scratch: Scratch.Shape is a closed type");
    }

    private static readonly CSharpParseOptions Preview = new(LanguageVersion.Preview);

    /// <summary>Every type an app can see in <paramref name="assemblies"/> that is a union or a closed type,
    /// as its assembly, its name and which of the two it is, in order. <c>IsUnion</c> and <c>IsClosed</c> are
    /// Roslyn 5.9's preview API (RSEXPERIMENTAL006), acknowledged here as eqc acknowledges it: reading C# 15
    /// is what this guard is for, and the compiler's own answer beats any reading of its marks by name.</summary>
#pragma warning disable RSEXPERIMENTAL006
    private static List<string> CSharp15Shapes(IEnumerable<IAssemblySymbol> assemblies) =>
        assemblies
            .SelectMany(assembly => TypesOf(assembly.GlobalNamespace))
            .Where(SeenByAnApp)
            .Where(type => type.IsUnion || type.IsClosed)
            .Select(type => $"{type.ContainingAssembly.Name}: {type.ToDisplayString()} is {(type.IsUnion ? "a union" : "a closed type")}")
            .OrderBy(line => line, StringComparer.Ordinal)
            .ToList();
#pragma warning restore RSEXPERIMENTAL006

    /// <summary>A compilation that reads <paramref name="assemblies"/> over what this run executes on, without the
    /// run's own copies of the assemblies at <paramref name="paths"/>: each is read once, from where it was built.</summary>
    private static CSharpCompilation Compilation(IEnumerable<MetadataReference> assemblies, IReadOnlyCollection<string> paths) =>
        CSharpCompilation.Create("eq-contract-surface", references: ContractAssemblies.Framework(paths).Concat(assemblies),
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
}
