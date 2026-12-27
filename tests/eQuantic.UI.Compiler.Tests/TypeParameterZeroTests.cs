using System.Runtime.CompilerServices;
using FluentAssertions;
using Xunit;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// The zero of a type parameter is its argument's (#2961), handed by the code that knows the argument, and refused with the line
/// (EQ2024) where nothing does. What it answers is <c>TypeParameterZeroConformanceTests</c> and <c>GenericTypeZeroConformanceTests</c>.
/// </summary>
public class TypeParameterZeroTests
{
    private const string Usings = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nnamespace NS;\n";

    private static IReadOnlyList<CompilationResult> Compile(string source) =>
        [.. new ComponentCompiler().CompileSource(Usings + source, "Probe.cs")];

    private static string Module(string source, string name) => Compile(source).Single(result => result.ComponentName == name).TypeScript;

    private static IEnumerable<string> Errors(string source) =>
        Compile(source).SelectMany(result => result.Errors).Select(error => $"{error.Line}: {error.Code} {error.Message}").Distinct();

    [Fact]
    public void AFunctionThatAsksForTheZeroTakesIt_AndOneThatDoesNotTakesNothing()
    {
        // A local declared with no value is assigned before anything reads it, so it asks for nothing.
        const string source = """
            public sealed class Kit
            {
                public T[] Row<T>(int n) => new T[n];
                public T Same<T>(T one) => one;
                public T Known<T>() where T : class => default!;
                public T Later<T>(T one) { T kept; kept = one; return kept; }
                public T InASwitch<T>(int n, T one) { switch (n) { case 1: T kept; kept = one; return kept; case 2: kept = one; return kept; default: return one; } }
                public string All() => Row<int>(2).Length + Row<string>(1).Length + Same(1) + Known<string>();
            }
            """;
        Errors(source).Should().BeEmpty();
        Module(source, "Kit").Should().Contain("row<T>($zeroOfT: () => any, n: number)").And.Contain("same<T>(one: T)").And.Contain("known<T>()")
            .And.Contain("later<T>(one: T)").And.Contain("inASwitch<T>(n: number, one: T)")
            .And.Contain("this.row(() => 0, 2)").And.Contain("this.row(() => null, 1)").And.Contain("this.same(1)").And.Contain("this.known()");
    }

    [Fact]
    public void EachSlotOfAnArrayHasItsOwnZero_WhichMayBeAnObject()
    {
        Module("public static class Kit { public static T[] Row<T>(int n) => new T[n]; }", "Kit")
            .Should().Contain("Array.from({ length: n }, () => $zeroOfT())");
    }

    [Fact]
    public void AClassThatAsksForTheZeroIsMadeOfItsClosedType_AndOneThatDoesNotIsTheTwin()
    {
        const string source = """
            public sealed class Slot<T> { public T Held = default!; }
            public sealed class Bag<T> { public List<T> All = new(); }
            public sealed class Kit
            {
                public object One() => new Slot<int>();
                public object Two() => new Slot<string>();
                public object Three() => new Bag<int>();
            }
            """;
        Module(source, "Kit").Should().Contain("new ($eq.closed(Slot, 'int', { $zeroOfSlotT: () => 0 }))()")
            .And.Contain("new Slot()", "a reference type's zero is the null the twin answers").And.Contain("new Bag()");
        Module(source, "Slot").Should().Contain("$zeroOfSlotT()").And.Contain("return null;");
        Module(source, "Bag").Should().NotContain("$zeroOf");
    }

    private const string Tally = "public class Tally<T> { public static T Last = default!; public static List<T> All = new(); } public class Ints : Tally<int> { }\n";

    [Theory]
    [InlineData("public string Read() => $\"{Tally<int>.Last}\";", true)]
    [InlineData("public void Write() => Tally<bool>.Last = true;", true)]
    [InlineData("public string Read() => $\"{Ints.Last}\";", true)]
    [InlineData("public string Read() => $\"{Tally<string>.Last}\";", false)]
    [InlineData("public string Read() => $\"{Tally<int?>.Last}\";", false)]
    [InlineData("public int Read() => Tally<int>.All.Count;", false)]
    public void AStaticOfAGenericClassThatStartsFromTheZero_IsRefusedThroughAValue(string member, bool refused)
    {
        var errors = Errors(Tally + "public sealed class Kit\n{\n    " + member + "\n}\n");

        if (!refused) errors.Should().BeEmpty();
        else errors.Should().ContainSingle().Which.Should().StartWith("8: EQ2024 'NS.Tally<T>.Last' starts from the default of its type parameter");
    }

    [Fact]
    public void AStaticThatStartsFromTheZero_IsRefusedThroughAGenericFunctionToo_WhereTheValueIsNamed()
    {
        var errors = Errors(Tally + "public sealed class Kit\n{\n    private T Of<T>() => Tally<T>.Last;\n    public int Read() => Of<int>();\n    public string Text() => Of<string>();\n}\n");

        errors.Should().ContainSingle().Which.Should().StartWith("9: EQ2024");
    }

    private const string Home = """
        using eQuantic.UI.Primitives;
        using Common;
        namespace App.Screens;
        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => Text($"{new Kit().Read()}", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }

        """;

    private static Solution Of(string common, string kit, bool isAPackage = false)
    {
        var file = ("Common.cs", "namespace Common;\n" + common);
        return (isAPackage ? new Solution().Package("Common", file) : new Solution().Library("Common", files: [file]))
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", Home + kit)]);
    }

    [Theory]
    [InlineData("public sealed class Kit : IGive { public T Give<T>() => default!; public int Read() => ((IGive)this).Give<int>(); }", true)]
    [InlineData("public sealed class Kit : IGive { public T Give<T>() => default!; public int Read() => ((IGive)this).Give<int>(); }", false)]
    [InlineData("public sealed class Kit : Giver { public override T Give<T>() => default!; public int Read() => ((Giver)this).Give<int>(); }", false)]
    public void AMethodThatAnswersForOneOfAnotherAssembly_AsksForTheZeroWhereThatAssemblysSourceIsBuiltToo(string kit, bool isAPackage)
    {
        // The Package's calls were compiled elsewhere, and hand no zero: the method takes none, and asking for one is refused.
        using var solution = Of("public interface IGive { T Give<T>(); }\npublic abstract class Giver { public abstract T Give<T>(); }", kit, isAPackage);
        var built = solution.Build();

        if (isAPackage) built.Errors.Should().Contain("Home.cs(8").And.Contain("EQ2024").And.Contain("which answers for a method of a referenced assembly");
        else
        {
            built.Errors.Should().NotContain("error EQ");
            built.Module("Kit").Should().Contain("give<T>($zeroOfT: () => any)").And.Contain("give(() => 0)");
        }
    }

    [Theory]
    [InlineData("public T Give<T>(T one) => one;", true)]
    [InlineData("public T Give<T>(T one) => one is null ? default! : one;", false)]
    [InlineData("public T Give<T>(T one) where T : class => one;", false)]
    public void AMethodAnotherProjectWroteWithoutTheZero_DoesNotImplementAnInterfaceThatHandsIt(string give, bool refused)
    {
        // The project of the method knows nothing of the interface, so it writes the method as its body asks.
        var where = give.Contains("where", StringComparison.Ordinal) ? " where T : class" : "";
        using var solution = Of("public class Giver { " + give + " }",
            "public interface IGive { T Give<T>(T one)" + where + "; }\n"
            + "public sealed class Kit : Giver, IGive { public string Read() => ((IGive)this).Give(\"a\") + Give(\"b\"); }");
        var built = solution.Build();

        if (refused) built.Errors.Should().Contain("Home.cs(9").And.Contain("EQ2024").And.Contain("'Kit' implements 'App.Screens.IGive.Give<T>(T)' with 'Common.Giver.Give<T>(T)'");
        else built.Errors.Should().NotContain("error EQ");
    }

    [Fact]
    public void ALibrarysGenericType_IsMadeWithTheZeroByTheAppThatClosesIt()
    {
        using var solution = Of("public class Slot<T> { public T Held = default!; public static T[] Row(int n) => new T[n]; }",
            "public sealed class Kit { public string Read() => $\"{new Slot<int>().Held} {Slot<int>.Row(2)[1]}\"; }");
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Kit").Should().Contain("$eq.closed(Slot, 'int', { $zeroOfSlotT: () => 0 })").And.Contain("Slot.row(() => 0, 2)");
        built.Module("Slot").Should().Contain("static row($zeroOfT: () => any, n: number)");
    }

    [Fact]
    public void AValueThatCrosses_SaysTheZerosOfItsClosedType()
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", """
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;
            namespace App.Screens;
            public sealed class Slot<T> { public T Held { get; set; } = default!; public T Zero() => default!; }
            public sealed class Home : StatefulComponent
            {
                private Slot<int>? _slot;
                [ServerAction] public Task<Slot<int>> Load() => Task.FromResult(new Slot<int> { Held = 3 });
                private async Task Fill() { var slot = await Load(); SetState(() => _slot = slot); }
                public override VisualNode Build(ComponentContext context) =>
                    Column(children: [Button("Load", onPressed: () => _ = Fill()), Text($"{_slot?.Zero()}", TypeRole.BodyM, null, maxLines: 1)]);
            }
            """)]);
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Home").Should().Contain("closed: 'int', zeros: { $zeroOfSlotT: () => 0 }");
    }

    /// <summary>The SDK's own twins are called by an app that has the SDK's assemblies and not its source, which hands them no zero. The
    /// fixtures are the tests' own source.</summary>
    [Fact]
    public void NoTwinOfTheSdksOwnTakesTheZeroOfATypeParameter()
    {
        var shared = Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", "src", "eQuantic.UI.Runtime", "src", "shared");
        var twins = Directory.EnumerateFiles(shared, "*.ts", SearchOption.AllDirectories).Where(file => !file.EndsWith(".spec.ts", StringComparison.Ordinal) && !file.Contains("__fixtures__", StringComparison.Ordinal)).ToList();

        twins.Should().HaveCountGreaterThan(100);
        twins.Where(file => File.ReadAllText(file).Contains("$zeroOf", StringComparison.Ordinal)).Should().BeEmpty();

        static string Here([CallerFilePath] string path = "") => path;
    }
}
