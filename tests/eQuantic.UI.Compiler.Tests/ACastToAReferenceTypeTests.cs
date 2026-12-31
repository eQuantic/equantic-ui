using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// What a cast to a reference type is written as (#3050): a check where the browser can ask, and the value alone where C#
/// proves it, where nothing the browser holds says, and in the twins the runtime carries. What each answers is
/// <c>ReferenceCastConformanceTests</c>', which runs both sides.
/// </summary>
public class ACastToAReferenceTypeTests
{
    private const string Types = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        namespace App;
        public interface IBark { }
        public class Animal { }
        public class Dog : Animal, IBark { }
        """;

    /// <summary>The body of <c>Casts.Of</c>, a method of the app's that returns <paramref name="cast"/>.</summary>
    private static string Of(string parameters, string cast) =>
        Compile(Types + $"public class Casts {{ public object? Of({parameters}) => {cast}; }}", "Casts");

    [Theory]
    [InlineData("Animal a", "(Dog)a", "$eq.castTo(a, ($x) => $x instanceof Dog, 'App.Dog')")]
    [InlineData("object o", "(IBark)o", "$eq.castTo(o, ($x) => $eq.types.implements($x, 'App.IBark'), 'App.IBark')")]
    [InlineData("object o", "(string)o", "$eq.unbox(o, 'System.String', true)")]
    [InlineData("object o", "(List<int>)o", "$eq.castTo(o, ($x) => Array.isArray($x), 'System.Collections.Generic.List`1[System.Int32]')")]
    [InlineData("List<Animal> all", "all.Cast<Dog>()", "$eq.query.select(all, ($x) => $eq.castTo($x, ($x) => $x instanceof Dog, 'App.Dog'))")]
    public void ADowncast_AsksWhatATypeTestAsks(string parameters, string cast, string written) =>
        Of(parameters, cast).Should().Contain(written);

    [Theory]
    [InlineData("Dog d", "(Animal)d", "an upcast is C#'s to prove")]
    [InlineData("Dog d", "(Dog)d", "it is one already")]
    [InlineData("Dog d", "(object)d", "everything is an object")]
    [InlineData("object o", "(IEnumerable<int>)o", "no value says it implements an interface with type arguments")]
    [InlineData("object o", "(IComparable)o", "no value says it implements an interface of .NET's")]
    [InlineData("List<Dog> all", "all.Cast<Animal>()", "each is one already")]
    public void WhereThereIsNothingToAsk_TheValueIsWrittenAlone(string parameters, string cast, string because) =>
        Of(parameters, cast).Should().NotContain("castTo", because).And.NotContain("unbox", because);

    [Fact]
    public void ACastToATypeParameter_WritesTheValueAlone() =>
        Compile(Types + "public class Casts { public T Of<T>(object o) where T : class => (T)o; }", "Casts")
            .Should().NotContain("castTo", "the browser carries no type arguments to ask by");

    /// <summary>A loop that names the type of its items makes the same conversion of each.</summary>
    [Fact]
    public void ALoopThatNamesItsItemsType_ChecksEachItem() =>
        Compile(Types + "public class Casts { public int Of(List<Animal> all) { var n = 0; foreach (Dog dog in all) n++; return n; } }", "Casts")
            .Should().Contain("$eq.castTo($dog, ($x) => $x instanceof Dog, 'App.Dog')");

    /// <summary>The runtime's own twins write no check: theirs are proved under .NET, and one there would name every class of the
    /// vocabulary from the core, which every page downloads.</summary>
    [Fact]
    public void ATwinTheRuntimeCarries_WritesTheValueAlone() =>
        Compile("""
            namespace eQuantic.UI.Components
            {
                public class Animal { }
                public class Dog : Animal { }
                public class Casts { public Dog Of(Animal a) => (Dog)a; }
            }
            """, "Casts").Should().NotContain("castTo");

    private static string Compile(string source, string type)
    {
        var path = type + ".cs";
        var tree = CSharpSyntaxTree.ParseText(source, ParseDefaults.Options, path: path);
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(file => file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(file => (MetadataReference)TestReferences.Of(file));
        var compiler = new ComponentCompiler { TypeAnnotations = false };
        compiler.SetProjectCompilation(CSharpCompilation.Create(type, [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)));
        var module = compiler.CompileSource(source, path).Single(result => result.ComponentName == type);
        module.Success.Should().BeTrue(string.Join("; ", module.Errors.Select(error => error.Message)));
        return module.TypeScript;
    }
}
