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
/// EVERY contract assembly is read (<see cref="ContractAssemblies"/>), never only the ones this run happens to
/// reference.
/// </para>
/// </summary>
public class ContractSurfaceLanguageTests
{
    [Fact]
    public void NoTypeAnAppSeesInTheContract_IsAUnionOrAClosedType()
    {
        var contract = ContractAssemblies.Read();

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
        var read = (IAssemblySymbol)ContractAssemblies.Compilation([reference], []).GetAssemblyOrModuleSymbol(reference)!;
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
            .SelectMany(ContractAssemblies.TypesAnAppSees)
            .Where(type => type.IsUnion || type.IsClosed)
            .Select(type => $"{type.ContainingAssembly.Name}: {type.ToDisplayString()} is {(type.IsUnion ? "a union" : "a closed type")}")
            .OrderBy(line => line, StringComparer.Ordinal)
            .ToList();
#pragma warning restore RSEXPERIMENTAL006
}
