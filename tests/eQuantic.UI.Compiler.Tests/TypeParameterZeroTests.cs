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

    [Theory]
    [InlineData("public class Kit<T> { public string Read() => $\"{Tally<T>.Last}\"; } public class Ints2 : Kit<int> { }", "6: EQ2024 'NS.Tally<T>.Last' starts from")]
    [InlineData("public class Own<T> { static T Last = default!; public string Read() => $\"{Last}\"; } public class Ints2 : Own<int> { }", "6: EQ2024 'NS.Own<T>.Last' starts from")]
    [InlineData("public class Kit<T> { public string Read() => $\"{Tally<T>.Last}\"; } public class Texts : Kit<string> { }", null)]
    [InlineData("public abstract class Reads { public abstract string Read<T>(); } public class Kit : Reads { public override string Read<T>() => $\"{Tally<T>.Last}\"; }\npublic class Asks { public string Of(Reads from) => from.Read<int>(); public string Text(Reads from) => from.Read<string>(); }", "7: EQ2024 'NS.Tally<T>.Last' starts from")]
    [InlineData("public interface IReads { string Read<T>(); } public class Kit : IReads { public string Read<T>() => $\"{Tally<T>.Last}\"; }\npublic class Asks { public string Of(IReads from) => from.Read<int>(); public string Text(IReads from) => from.Read<string>(); }", "7: EQ2024 'NS.Tally<T>.Last' starts from")]
    [InlineData("public class Kept<T> { public static List<T> All; static Kept() { All = new List<T> { default! }; } }\npublic class Asks { public int Of() => Kept<int>.All.Count; public int Text() => Kept<string>.All.Count; }", "7: EQ2024 The static constructor of 'NS.Kept<T>' asks for the default")]
    [InlineData("public struct Slot<T> { public static Slot<T> At; public List<T>? Values; public int Count; }\npublic class Asks { public int Of() => Slot<int>.At.Count; }", null)]
    [InlineData("public struct Slot<T> { public static Slot<T> At; public T Value; public int Count; }\npublic class Asks { public int Of() => Slot<int>.At.Count; }", "7: EQ2024 'NS.Slot<T>.At' starts from")]
    [InlineData("public struct Pair<T> { public T One; } public struct Slot<T> { public static Slot<T> At; public Pair<T> Value; public int Count; }\npublic class Asks { public int Of() => Slot<int>.At.Count; }", "7: EQ2024 'NS.Slot<T>.At' starts from")]
    [InlineData("public struct Slot<T> { public static Slot<T> At; public int Count; public T? First() => default; }\npublic class Asks { public bool Of() => Slot<int>.At.First() == 0; }", "7: EQ2024 'NS.Slot<T>.At' starts from")]
    [InlineData("public static class Some { public static T Of<T>(T given) => given; }\npublic struct Slot<T> { public T Value = Some.Of<T>((T)(object)\"a\"); public Slot() { } }\npublic class Kept<T> { public static Slot<T> At; }\npublic class Asks { public int Of() => Kept<int>.At.Value; }", "9: EQ2024 'NS.Kept<T>.At' starts from")]
    [InlineData("public struct Slot<T>(T value) { public T Get() => value; }\npublic class Kept<T> { public static Slot<T> At; }\npublic class Asks { public int Of() => Kept<int>.At.Get(); }", "8: EQ2024 'NS.Kept<T>.At' starts from")]
    [InlineData("public interface IMake { U Make<U>(); } public class Makes : IMake { public U Make<U>() => default!; }\npublic class Kept<T> { static IMake By = new Makes(); public static T Last = By.Make<T>(); }\npublic class Asks { public int Of() => Kept<int>.Last; }", "8: EQ2024 'NS.Kept<T>.Last' starts from")]
    [InlineData("public class Kept<T> { static readonly T[] None = new T[0]; public int Count => None.Length; }\npublic class Asks { public int Of() => new Kept<int>().Count; }", null)]
    public void AStaticThatStartsFromTheZero_IsRefusedWhereverAValueReachesIt(string types, string? refused)
    {
        // Through a base closed over the value, a method that answers for the one that is called, and what a static constructor gives.
        var errors = Errors(Tally + types + "\n");

        if (refused is null) errors.Should().BeEmpty();
        else errors.Should().ContainSingle().Which.Should().StartWith(refused);
    }

    [Fact]
    public void ATypeParametersZero_IsNamedApartFromAnothersOfItsName()
    {
        const string source = """
            public class Kit<T>
            {
                public static string One() => $"{default(T)}";
                public static string Two<T>() => $"{default(T)} {One()}";
                public struct Small<T> { public T Of; }
                public object Read() => Kit<int>.Two<bool>();
            }
            """;

        Module(source, "Kit").Should().Contain("one($zeroOfKit$T: () => any)").And.Contain("two<T>($zeroOfKit$T: () => any, $zeroOfT: () => any)").And.Contain("Kit.two(() => 0, () => false)");
        Module(source, "Kit$Small").Should().Contain("static $zero($zKit$T: any = null, $zT: any = null)").And.Contain("$self.of = $zT;");
        Errors(source).Should().BeEmpty();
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

    [Theory]
    [InlineData("public sealed class Both : IGive, IAlso { public T Give<T>(T one) => one; }", true)]
    [InlineData("public sealed class Both : IGive { public T Give<T>(T one) => one; }", false)]
    [InlineData("public class Base : IGive { public virtual T Give<T>(T one) => one; }\npublic sealed class Both : Base { public override T Give<T>(T one) => one; }", false)]
    public void AMethodThatAnswersForAnotherAssemblyToo_IsCalledAsItIsWritten(string both, bool refused)
    {
        // The Package's calls hand no zero, and those through the app's own interface hand one: one method takes the one or the other.
        using var solution = Of("public interface IGive { T Give<T>(T one); }",
            "public interface IAlso { T Give<T>(T one); }\npublic sealed class Kit { public string Read() => $\"{new Both().Give(5)}\"; }\n" + both, isAPackage: true);
        var built = solution.Build();

        if (refused) built.Errors.Should().Contain("EQ2024").And.Contain("'Both' implements 'App.Screens.IAlso.Give<T>(T)' with 'App.Screens.Both.Give<T>(T)', which answers for a method of a referenced assembly too");
        else
        {
            built.Errors.Should().NotContain("error EQ");
            built.Module("Both").Should().Contain("give<T>(one: T)");
            built.Module("Kit").Should().Contain("new Both().give(5)");
        }
    }

    [Fact]
    public void ALibrarysGenericType_IsMadeWithTheZeroByTheAppThatClosesIt()
    {
        using var solution = Of("public class Slot<T> { public T Held = default!; public static T[] Row(int n) => new T[n]; }\npublic static class Slots { extension<T>(Slot<T> of) { public T First() => default!; } }",
            "public sealed class Kit { public string Read() => $\"{new Slot<int>().Held} {Slot<int>.Row(2)[1]} {Slots.First(new Slot<int>())}\"; }");
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Kit").Should().Contain("$eq.closed(Slot, 'int', { $zeroOfSlotT: () => 0 })").And.Contain("Slot.row(() => 0, 2)").And.Contain("(() => 0, $eq.closing(new ");
        built.Module("Slot").Should().Contain("static row($zeroOfSlot$T: () => any, n: number)");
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
