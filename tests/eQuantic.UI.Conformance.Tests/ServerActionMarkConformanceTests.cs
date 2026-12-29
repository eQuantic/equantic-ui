using System.Runtime.Loader;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The build and the server read one <c>[ServerAction]</c> (#2817). Each case marks a method called <c>Of</c>, and is
/// asked of both: of the server's own registry, over the assembly .NET compiles, and of eqc, over the same source. What the
/// registry holds has a stub that calls it by its id, and what it does not hold fails the build. C# takes the mark on any
/// method, so the two could disagree in silence: a body in the browser, or a call no action answers.
/// </summary>
public class ServerActionMarkConformanceTests
{
    private const string Build = "public override VisualNode Build(ComponentContext context) => new Text(\"s\", TypeRole.BodyM);";

    public static TheoryData<string, string> Marks()
    {
        var marks = new TheoryData<string, string>();
        void Case(string name, string source) => marks.Add(name, source);
        void Component(string name, string members) => Case(name, $"public class Store : StatelessComponent {{ {members} {Build} }}");

        Component("a component's public method", "[ServerAction] public string Of(int n) => \"a\";");
        Component("one marked through an alias", "[Rpc] public string Of(int n) => \"a\";");
        Component("one named by a constant", "private const string Kept = \"Stored\"; [ServerAction(Name = Kept)] public string Of(int n) => \"a\";");
        Component("one named by nameof", "[ServerAction(Name = nameof(Build))] public string Of(int n) => \"a\";");
        Component("one named by a verbatim text", "[ServerAction(Name = @\"a\"\"b\")] public string Of(int n) => \"a\";");
        Component("one named by a text to escape", "[ServerAction(Name = \"it's\\na \\\\ name\")] public string Of(int n) => \"a\";");
        Component("one named null", "[ServerAction(Name = null)] public string Of(int n) => \"a\";");
        foreach (var access in new[] { "private", "protected", "internal", "protected internal", "private protected", "" })
            Component($"a component's {(access.Length == 0 ? "bare" : access)} method", $"[ServerAction] {access} string Of(int n) => \"a\";");
        Component("a component's static method", "[ServerAction] public static string Of(int n) => \"a\";");
        Component("a component's method with a special name", "[ServerAction, System.Runtime.CompilerServices.SpecialName] public string Of(int n) => \"a\";");
        Component("a component's operator", "[ServerAction] public static string operator +(Store s, int n) => \"a\";");
        Component("a component's conversion", "[ServerAction] public static implicit operator string(Store s) => \"a\";");
        Component("a component's local function", "public string Go() { [ServerAction] string Of(int n) => \"a\"; return Of(1); }");
        Component("a component's lambda", "public string Go() { var of = [ServerAction] (int n) => \"a\"; return of(1); }");
        Component("a class in a component", "public class T { [ServerAction] public string Of(int n) => \"a\"; }");
        Component("a component in a component", $"public class T : StatelessComponent {{ [ServerAction] public string Of(int n) => \"a\"; {Build} }}");
        Case("a component nobody else sees", $"internal class Store : StatelessComponent {{ [ServerAction] public string Of(int n) => \"a\"; {Build} }}");
        Case("an explicit implementation", $"public interface IStore {{ string Of(int n); }} public class Store : StatelessComponent, IStore {{ [ServerAction] string IStore.Of(int n) => \"a\"; {Build} }}");
        Case("an interface's method a component implements", $"public interface IStore {{ [ServerAction] string Of(int n); }} public class Store : StatelessComponent, IStore {{ public string Of(int n) => \"a\"; {Build} }}");
        Case("an interface's default a component takes", $"public interface IStore {{ [ServerAction] string Of(int n) => \"a\"; }} public class Store : StatelessComponent, IStore {{ {Build} }}");

        string Over(string above, string below) =>
            $"public class Shelf : StatefulComponent {{ {above} public override VisualNode Build(ComponentContext context) => new Text(\"s\", TypeRole.BodyM); }} public class Store : Shelf {{ {below} }}";
        Case("an override of a marked method", Over("[ServerAction] public virtual string Of(int n) => \"a\";", "public override string Of(int n) => \"b\";"));
        Case("an override of one named apart", Over("[ServerAction(Name = \"Kept\", TimeoutSeconds = 40)] public virtual string Of(int n) => \"a\";", "public override string Of(int n) => \"b\";"));
        Case("a marked override of a method that is not", Over("public virtual Task<string> Of(int n) => null!;", "[ServerAction] public override Task<string> Of(int n) => null!;"));
        Case("an override in a file's own component", Over("[ServerAction] public virtual string Of(int n) => \"a\";", "public override string Of(int n) => \"b\";")
            .Replace("public class Store", "file class Store"));
        Case("a method that hides a marked one", Over("[ServerAction] public string Of(int n) => \"a\";", "public new string Of(int n) => \"b\";"));

        Case("a marked method that hides a marked one", Over("[ServerAction] public string Of(int n) => \"a\";", "[ServerAction] public new string Of(int n) => \"b\";"));
        Case("one that hides a marked one under a name of its own", Over("[ServerAction] public string Of(int n) => \"a\";", "[ServerAction(Name = \"Mine\")] public new string Of(int n) => \"b\";"));
        Case("one that hides a method that is not marked", Over("public string Of(int n) => \"a\";", "[ServerAction] public new string Of(int n) => \"b\";"));
        Case("one under a name its base has", Over("[ServerAction] public string Of(int n) => \"a\";", "[ServerAction(Name = \"Of\")] public string By(int n) => \"b\";"));
        Component("two under one name", "[ServerAction(Name = \"Of\")] public string By(int n) => \"a\"; [ServerAction] public string Of(int n) => \"a\";");

        Component("a generic method", "[ServerAction] public Task<T> Of<T>(T n) => null!;");
        Case("a generic component's method", $"public class Store<T> : StatelessComponent {{ [ServerAction] public string Of(int n) => \"a\"; {Build} }}");
        Case("a component's in a generic one", $"public class Shelf<T> : StatelessComponent {{ public class Store : StatelessComponent {{ [ServerAction] public string Of(int n) => \"a\"; {Build} }} {Build} }}");
        Case("a method no heir of a generic component overrides", Over("[ServerAction] public virtual string Of(int n) => \"a\";", "public sealed override string Of(int n) => \"b\";").Replace("class Store", "class Store<T>"));

        Case("a class", "public class T { [ServerAction] public string Of(int n) => \"a\"; }");
        Case("a record", "public record T(int N) { [ServerAction] public string Of(int n) => \"a\"; }");
        Case("a struct", "public struct T { public int N; [ServerAction] public string Of(int n) => \"a\"; }");
        Case("a static class", "public static class T { [ServerAction] public static string Of(int n) => \"a\"; }");
        Case("an extension", "public static class T { [ServerAction] public static string Of(this int n) => \"a\"; }");
        Case("an extension block", "public static class T { extension(int n) { [ServerAction] public string Of() => \"a\"; } }");
        Case("an interface's static method", "public interface T { [ServerAction] public static string Of(int n) => \"a\"; }");
        return marks;
    }

    [Theory]
    [MemberData(nameof(Marks))]
    public void AMark_IsAnActionOfTheServer_OrFailsTheBuild(string name, string source)
    {
        var app = $"""
            using System;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;
            using Rpc = eQuantic.UI.Primitives.ServerActionAttribute;

            namespace App;

            {source}
            """;
        List<string>? actions;
        // What the server refuses to start with is an action nobody calls (#3279).
        try { actions = Registered(app); }
        catch (InvalidOperationException) { actions = null; }

        var built = new ComponentCompiler().CompileSource(app, "Store.cs").ToList();

        var refused = built.SelectMany(result => result.Errors).ToList();
        // A file's own type is known there by the name C# writes for it, which no stub can say.
        if (actions is null or [] || actions.Any(id => id.Contains('<')))
        {
            // One mark, told of each type that takes the interface it stands in.
            refused.Select(error => (error.Code, error.Line, error.Column)).Distinct()
                .Should().ContainSingle($"the server has no action of {name}").Which.Code.Should().Be("EQ2025");
            return;
        }
        refused.Should().BeEmpty($"the server registers {name}");
        var stubs = built.SelectMany(result => Regex.Matches(result.TypeScript ?? "", @"\.invoke\('((?:[^'\\]|\\.)*)'").Select(call => call.Groups[1].Value)).ToList();
        stubs.Select(Regex.Unescape).Should().BeEquivalentTo(actions, $"each action of {name} has its stub, an override's under its own type");
    }

    /// <summary>The server finds an attribute derived from the mark, whose constructor may give a name or a wait no reader of
    /// the source can know, so none derives from it.</summary>
    [Fact]
    public void TheMark_IsTheOneAttribute() => typeof(ServerActionAttribute).IsSealed.Should().BeTrue();

    /// <summary>The ids the server's registry gives the assembly .NET compiles from <paramref name="source"/>, each type's
    /// own: a method it inherits as it is runs under its base's stub.</summary>
    private static List<string> Registered(string source)
    {
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path).StartsWith("System.", StringComparison.Ordinal) || Path.GetFileName(path) == "netstandard.dll");
        var compilation = CSharpCompilation.Create("Marks" + Guid.NewGuid().ToString("N"),
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            [.. platform.Select(TestReferences.Of), TestReferences.Of(typeof(ServerActionAttribute))],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        using var image = new MemoryStream();
        var emitted = compilation.Emit(image);
        emitted.Diagnostics.Where(said => said.Severity == DiagnosticSeverity.Error).Should().BeEmpty("the case is C# that compiles");
        image.Position = 0;
        var context = new AssemblyLoadContext(compilation.AssemblyName, isCollectible: true);
        try
        {
            var registry = new ServerActionRegistry();
            registry.ScanAssembly(context.LoadFromStream(image));
            return registry.GetAllActions().Where(action => action.Method.DeclaringType == action.ComponentType).Select(action => action.ActionId).ToList();
        }
        finally
        {
            context.Unload();
        }
    }
}
