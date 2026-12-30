using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// What the emitted TypeScript SAYS a value is, against what the runtime actually hands over.
/// <para>
/// An annotation is not decoration here: the transpiled modules are typechecked by the runtime's
/// own build, and an app's editor reads the generated factory surface. A wrong one is a lie the
/// rest of the file then typechecks against — the `number` these cases pin used to sit over a
/// `bigint` and over a class with methods on it, so `unit.mul(...)` was reachable on a "number".
/// </para>
/// </summary>
public class EmittedTypeSurfaceTests
{
    [Fact]
    public void ALongIsABigint_NotANumber()
    {
        var ts = TestHelper.ConvertClass("""
            public long Ticks { get; init; }
            public long Doubled(long n) => n * 2;
            """);

        // The literal the constructor starts the property with IS a bigint, and `n * 2` emits `n * 2n`.
        ts.Should().Contain("ticks!: bigint;").And.Contain("this.ticks = $eq.num.long(0);");
        ts.Should().Contain("doubled(n: bigint)");
        ts.Should().NotContain(": number = $eq.num.long");
    }

    [Fact]
    public void AnArrayOfAVocabularyEnum_IsTypedByItsUnion_AndArrivesImported()
    {
        // Untyped, the literal was a string[] to TypeScript, and an element handed on to a parameter
        // of the enum's type failed the runtime's typecheck: the table's scroll model met it first.
        var ts = TestHelper.ConvertClass("""
            public int Count(Func<eQuantic.UI.Primitives.ScrollAxis, bool> keep)
            {
                var count = 0;
                foreach (var axis in new[] { eQuantic.UI.Primitives.ScrollAxis.Vertical, eQuantic.UI.Primitives.ScrollAxis.Horizontal })
                    if (keep(axis)) count++;
                return count;
            }
            """);

        ts.Should().Contain("(['vertical', 'horizontal'] as $ScrollAxisValue[])");
        ts.Should().MatchRegex(@"import (type )?\{[^}]*\$ScrollAxisValue[^}]*\} from ""@equantic/runtime""");
    }

    /// <summary>
    /// A twin names only the unions the runtime writes (#2203). A private enum nested in a sheet's class has none, since
    /// the runtime writes the unions of top-level enums alone, and its field was annotated and imported as a
    /// <c>$KindValue</c> nothing declares, which the runtime's type check refused. It crosses as its member string, and
    /// so does a <c>file</c> enum, whose name is no TypeScript name. A top-level one has its union, an internal one
    /// included, and an array of one is annotated with it and imports it: the same cases
    /// <c>EnumUnionsTsGeneratorTests.AnInternalEnumHasAUnion_ANestedOneDoesNot</c> holds the runtime's unions to.
    /// </summary>
    [Fact]
    public void ANestedEnumOfTheVocabulary_CrossesAsAString_AndAnArrayOfATopLevelOne_ByItsUnion()
    {
        var results = ProjectProbe.Compile("""
            namespace eQuantic.UI.Sheet.Probe;

            public enum ProbeError { Div0, Value }

            internal enum Held { One, Two }

            file enum Local { One, Two }

            public sealed class Series
            {
                private enum Kind { Copy, Numbers }

                private Kind _kind = Kind.Copy;
                private Held _held = Held.One;
                private Local _local = Local.One;

                public string Name() => _kind == Kind.Copy && _held == Held.One && _local == Local.One ? "copy" : "numbers";
            }

            public static class Errors
            {
                private static readonly ProbeError[] All = [ProbeError.Div0, ProbeError.Value];

                public static int Count() => All.Length;
            }
            """);

        var series = results.Single(result => result.ComponentName == "Series").TypeScript;
        series.Should().Contain("_kind!: string;", "a nested enum has no union, and crosses as its member string")
            .And.NotContain("$KindValue", "no module declares a union for a nested enum");
        series.Should().Contain("_held!: $HeldValue;", "an internal top-level enum has its union");
        series.Should().Contain("_local!: string;", "a file enum's name is no TypeScript name");
        var errors = results.Single(result => result.ComponentName == "Errors").TypeScript;
        errors.Should().Contain("static get all(): $ProbeErrorValue[]")
            .And.MatchRegex(@"import (type )?\{[^}]*\$ProbeErrorValue[^}]*\} from ""@equantic/runtime""");
    }

    /// <summary>
    /// A record's member reads the same rule a class's does (#2937): a list of an enum was declared with the enum's C# name, which no
    /// module exports, and a list of an interface with the interface's.
    /// </summary>
    [Fact]
    public void AListInARecord_HoldsWhatItsItemsCrossAs()
    {
        var results = ProjectProbe.Compile("""
            using System;
            using System.Collections.Generic;

            namespace eQuantic.UI.Sheet;

            public enum ProbeAsk { Hover, List }

            [Flags]
            public enum ProbeRights { None = 0, Read = 1, Write = 2 }

            public interface IProbe { }

            public sealed record Serves(IReadOnlyList<ProbeAsk> Asks, ProbeAsk[] Known, IReadOnlyDictionary<string, ProbeAsk> ByName,
                List<ProbeRights> Rights, IReadOnlyList<IProbe> Probes, IReadOnlyList<Func<int, string>> Names);
            """);

        var serves = results.Single(result => result.ComponentName == "Serves").TypeScript;
        serves.Should().Contain("declare asks: $ProbeAskValue[];")
            .And.Contain("declare known: $ProbeAskValue[];")
            .And.Contain("declare rights: number[];")
            .And.Contain("declare probes: any[];")
            .And.Contain("declare names: ((value: number) => string)[];")
            .And.NotMatchRegex(@"declare byName: [^;]*\bProbeAsk\b")
            .And.MatchRegex(@"import (type )?\{[^}]*\$ProbeAskValue[^}]*\} from ""@equantic/runtime""");
    }

    /// <summary>A gate is an object with nothing in it (#2937). Declared by its C# name, the browser's own <c>Lock</c> was named, the one
    /// the Web Locks API hands out, and the runtime's type check refused the object.</summary>
    [Fact]
    public void ALock_IsDeclaredAsTheObjectItIsWrittenAs()
    {
        var results = ProjectProbe.Compile("""
            using System.Collections.Generic;
            using System.Threading;

            namespace eQuantic.UI.Sheet;

            public sealed class Gated
            {
                private readonly Lock _gate = new();
                private readonly List<Lock> _others = [];
                private int _count;

                public int Next()
                {
                    lock (_gate) return ++_count + _others.Count;
                }
            }
            """);

        var gated = results.Single(result => result.ComponentName == "Gated").TypeScript;
        gated.Should().Contain("_gate!: object;").And.Contain("this._gate = {};").And.Contain("_others!: object[];");
    }

    /// <summary>The runtime's class for a match is named by no C#, so a record that keeps one annotated a name its module never
    /// imported.</summary>
    [Theory]
    [InlineData("Match Found", "found: RegexMatch;", "RegexMatch")]
    [InlineData("IReadOnlyList<Match> Found", "found: RegexMatch[];", "RegexMatch")]
    [InlineData("Group[] Found", "found: RegexGroup[];", "RegexGroup")]
    public void ARecordThatKeepsAMatch_ImportsItsClass(string member, string declared, string imported)
    {
        var results = ProjectProbe.Compile($$"""
            using System.Collections.Generic;
            using System.Text.RegularExpressions;

            namespace eQuantic.UI.Sheet;

            public sealed record Search({{member}});
            """);

        results.Single(result => result.ComponentName == "Search").TypeScript.Should().Contain(declared)
            .And.MatchRegex($$"""import \{[^}]*\b{{imported}}\b[^}]*\} from "@equantic/runtime";""");
    }

    [Fact]
    public void AnArrayOfAFlagsEnum_StaysANumberArray()
    {
        var ts = TestHelper.ConvertClass("""
            public int Count() => new[] { eQuantic.UI.Primitives.KeyModifiers.Shift, eQuantic.UI.Primitives.KeyModifiers.Alt }.Length;
            """);

        ts.Should().NotContain("as KeyModifiersValue[]");
    }

    [Fact]
    public void AClassOverAHandWrittenVocabularyBase_ImportsItFromTheRuntime()
    {
        // The base is a twin the runtime writes by hand: imported from beside (`./TableSpans`), it named
        // a module nobody writes, and the runtime failed to build.
        var ts = TestHelper.ConvertClass("""
            public override int Count => 3;
            public override double Total => 30;
            public override double ExtentOf(int index) => 10;
            public override double OffsetOf(int index) => index * 10;
            public override int IndexAt(double offset) => (int)(offset / 10);
            """, baseList: "eQuantic.UI.Primitives.TableSpans");

        ts.Should().Contain("extends TableSpans");
        ts.Should().MatchRegex(@"import \{[^}]*\bTableSpans\b[^}]*\} from ""@equantic/runtime""");
        ts.Should().NotContain("\"./TableSpans\"");
    }

    [Fact]
    public void ADecimalIsTheRuntimeClass_AndArrivesImported()
    {
        var ts = TestHelper.ConvertClass("""
            public decimal Price { get; init; }
            public decimal Total(decimal unit, int count) => unit * count;
            """);

        ts.Should().Contain("price!: Decimal;").And.Contain("this.price = $eq.num.dec(0);");
        ts.Should().Contain("total(unit: Decimal, count: number)");
        // The name the TRANSLATION invents — no syntax walk can see it, so the import is the half
        // of this fix that a mapping change alone would have missed.
        ts.Should().Contain("import { $eq, Decimal } from \"@equantic/runtime\"");
    }

    /// <summary>A StringBuilder a field or a parameter holds is the runtime's builder, imported where a member
    /// names it (#1013): the annotation named a type no module imported, and the runtime's build refused it.</summary>
    [Fact]
    public void AStringBuilderNamedByAMember_ArrivesImported()
    {
        var ts = TestHelper.ConvertClass("""
            private readonly System.Text.StringBuilder _text = new System.Text.StringBuilder();
            public void Into(System.Text.StringBuilder target) => target.Append(_text.ToString());
            """);

        ts.Should().Contain("target: StringBuilder");
        ts.Should().MatchRegex(@"import \{[^}]*\bStringBuilder\b[^}]*\} from ""@equantic/runtime""");
    }

    /// <summary>A StringBuilder inside an array or a list is imported as a bare one is (Copilot on #1079): only the
    /// outer type was asked, so `StringBuilder[]` named a type its module never imported.</summary>
    [Theory]
    [InlineData("public void Into(System.Text.StringBuilder[] targets) { }", "targets: StringBuilder[]")]
    [InlineData("public void Into(List<System.Text.StringBuilder> targets) { }", "targets: StringBuilder[]")]
    public void AStringBuilderInsideAnArrayOrAList_ArrivesImported(string member, string annotation)
    {
        var ts = TestHelper.ConvertClass(member);

        ts.Should().Contain(annotation);
        ts.Should().MatchRegex(@"import \{[^}]*\bStringBuilder\b[^}]*\} from ""@equantic/runtime""");
    }

    /// <summary>A function whose result may be null is no member that may be null (#1013): its zero is the null
    /// TypeScript is told to take, as any member's, where the <c>| null</c> after its arrow was read as the
    /// member's own and the zero was a bare <c>null</c> the type check refused. A function that may be null keeps
    /// its bare one.</summary>
    [Fact]
    public void AFunctionWhoseResultMayBeNull_StartsAsTheNullAMemberTakes()
    {
        var ts = TestHelper.ConvertClass("""
            private readonly Func<string, string?> _lookup;
            private readonly Func<string>? _maybe;
            public Sample(Func<string, string?> lookup) { _lookup = lookup; }
            """);

        ts.Should().Contain("_lookup: (value: string) => string | null = null!;").And.Contain("_maybe: (() => string) | null = null;");
    }

    /// <summary>A member of a vocabulary struct whose twin builds no zero of its own (one not marked
    /// <c>[ZeroConstructs]</c>) starts as <c>undefined</c>, which the twin reads as its own default, and TypeScript is
    /// told to take it as it is told to take a reference's null (#1169): the bare <c>undefined</c> was refused by the
    /// runtime's strict build at the code editor's note builder, whose <c>TypeStyle</c> properties start so. One that
    /// may be null keeps its bare null.</summary>
    [Fact]
    public void AStructWithNoZeroOfItsOwn_StartsAsTheUndefinedAMemberTakes()
    {
        var ts = TestHelper.ConvertClass("""
            public eQuantic.UI.Primitives.TypeStyle Code { get; }
            public eQuantic.UI.Primitives.TypeStyle? Maybe { get; }
            public Sample(eQuantic.UI.Primitives.TypeStyle code) { Code = code; }
            """);

        ts.Should().Contain("this.code = undefined!;").And.Contain("maybe: TypeStyle | null = null;");
    }

    [Fact]
    public void ADateTimeIsTheRuntimeTicks_NotTheBrowsersDate()
    {
        var ts = TestHelper.ConvertClass("""
            public DateTime When { get; init; }
            public DateTime Later(DateTime from) => from.AddDays(1);
            """);

        ts.Should().Contain("later(from: DateTime)");
        // `Date` on its own, which is a DIFFERENT class — the negative has to stop short of the
        // name it is a prefix of, or it passes on the very output it is meant to reject.
        Regex.IsMatch(ts, @":\s*Date(?![A-Za-z])").Should().BeFalse("the JS Date is not this type");
    }

    /// <summary>
    /// An element that is a union or a function is parenthesized before its array: TypeScript binds
    /// `[]` tighter than `|` and `=>`, so `string | null[]` is a string OR an array of nulls, and
    /// `() => void[]` a function returning an array. The code engine's row map keeps a
    /// <c>List&lt;string?&gt;</c>, and its twin failed the runtime's own build at the first `push`.
    /// </summary>
    [Fact]
    public void AUnionOrAFunctionElement_IsParenthesizedBeforeItsArray()
    {
        var ts = TestHelper.ConvertClass("""
            private readonly List<string?> _labels = new();
            public string?[] Names { get; init; } = [];
            public IReadOnlyList<int?> Counts { get; init; } = [];
            public List<Action> Callbacks { get; init; } = new();
            public List<Action?> Handlers { get; init; } = new();
            public string?[][] Grid { get; init; } = [];
            public List<string> Plain { get; init; } = new();
            """);

        ts.Should().Contain("_labels!: (string | null)[]");
        ts.Should().Contain("names!: (string | null)[]");
        ts.Should().Contain("counts!: (number | null)[]");
        ts.Should().Contain("callbacks!: (() => void)[]");
        ts.Should().Contain("handlers!: ((() => void) | null)[]");
        ts.Should().Contain("grid!: (string | null)[][]");
        ts.Should().Contain("plain!: string[]", "an element that is a plain name needs nothing");
        ts.Should().NotContain("| null[]");
    }

    /// <summary>
    /// An ordering's key selector stands where the runtime's own signature types it, by the element of the
    /// source: alone in a <c>const</c> nothing gave the lambda a type, and the runtime's build refused the
    /// implicit <c>any</c> (the code engine's row map sorts its fillers).
    /// </summary>
    [Fact]
    public void AnOrderingsKeySelector_IsTypedByTheElementItCompares()
    {
        var ts = TestHelper.ConvertClass("""
            public List<string> Sorted(List<string> items) => items.OrderBy(item => item.Length).ThenBy(item => item).ToList();
            """);

        ts.Should().MatchRegex(@"\$eq\.query\.thenBy\(\$eq\.query\.orderBy\(items, \(item(: string)?\) => item\.length, ")
            .And.NotContain("const $k");
    }

    /// <summary>
    /// A tuple crosses as an array literal, which TypeScript reads as an array of the union of its
    /// elements: destructured into two lists of different things, each came out a list of either,
    /// and the runtime's own build refused every use of them (the diff layout's runs and folds). A
    /// method returning one says which, on a class and on a record alike, and a nullable one that it
    /// may be null. Any other return is left to inference, which reads it right.
    /// </summary>
    [Fact]
    public void AMethodReturningATuple_SaysWhichTuple()
    {
        var ts = TestHelper.ConvertClass("""
            public (List<int> Runs, List<string> Names) Parts(int n) => (new List<int> { n }, new List<string> { "x" });
            public (int Line, int Count)? Range(string text) => text.Length > 0 ? (1, 2) : null;
            public int Plain() => 1;
            """);

        ts.Should().Contain("parts(n: number): [number[], string[]]");
        ts.Should().Contain("range(text: string): [number, number] | null");
        ts.Should().Contain("plain() {");

        var record = new ComponentCompiler().CompileSource("""
            using System.Collections.Generic;

            public sealed record Layout(int Rows)
            {
                public static (List<int> Runs, List<string> Names) Parts(int n) => (new List<int> { n }, new List<string>());
            }
            """).Single(result => result.ComponentName == "Layout").TypeScript;
        record.Should().Contain("static parts(n: number): [number[], string[]]");
    }

    /// <summary>
    /// A tuple's element is annotated as it crosses, on a class and on a record alike: an enum is the
    /// member string it is at runtime (its vocabulary union, for one of the vocabulary's), and never
    /// its C# name, which TypeScript has no type for. The tuple's annotation read the C# spelling of
    /// every element, so <c>(Side Side, int Line)</c> said <c>[Side, number]</c>.
    /// </summary>
    [Fact]
    public void ATuplesEnumElement_IsAnnotatedAsItCrosses()
    {
        var ts = TestHelper.ConvertClass("""
            public enum Side { Left, Right }
            public (Side Side, int Line) Where() => (Side.Left, 1);
            """);

        ts.Should().Contain("where(): [string, number]");

        var record = new ComponentCompiler().CompileSource("""
            public enum Side { Left, Right }

            public sealed record Layout(int Rows)
            {
                public static (Side Side, int Line) Where() => (Side.Left, 1);
            }
            """).Single(result => result.ComponentName == "Layout").TypeScript;
        record.Should().Contain("static where(): [string, number]");
    }

    /// <summary>
    /// A record says the same about a value as a class does. Its mapper wrote its own nullable union,
    /// so a <c>Func&lt;int, string&gt;?</c> parameter came out <c>(value: number) =&gt; string | null</c>,
    /// a function that returns null where C# declares a function that may be missing (the diff
    /// layout's fold label), and a member or a tuple return typed decimal named <c>Decimal</c> in a
    /// module that never imported it, which the runtime's own build refuses.
    /// </summary>
    [Fact]
    public void ARecordsNullableDelegate_IsANullableFunction_AndItsDecimalArrivesImported()
    {
        var record = new ComponentCompiler().CompileSource("""
            using System;

            public sealed record Invoice(decimal Amount)
            {
                public (decimal Net, decimal Tax) Split() => (Amount * 0.8m, Amount * 0.2m);
                public static string Label(int count, Func<int, string>? label = null) => label?.Invoke(count) ?? "";
            }
            """).Single(result => result.ComponentName == "Invoice").TypeScript;

        record.Should().Contain("label: ((value: number) => string) | null");
        record.Should().Contain("split(): [Decimal, Decimal]");
        record.Should().Contain("import { $eq, Decimal } from \"@equantic/runtime\"");
    }

    /// <summary>
    /// A component's function-typed parameter keeps its type, so a lambda passed to it is typed by
    /// it. The resolvability check read the parameter's NAME inside the function type (`value` in
    /// `(value: string) => string | null`) as a type it could not resolve, degraded the whole
    /// parameter to `any`, and the code block's gutter handed every caller's lambda an implicit any.
    /// </summary>
    [Fact]
    public void AComponentsFunctionParameter_KeepsItsType()
    {
        var ts = new ComponentCompiler().CompileSource("""
            using eQuantic.UI.Primitives;

            public sealed class Grid : StatelessComponent
            {
                public string Label(System.Func<string, string?> numberOf) => numberOf("a") ?? "";
                public override VisualNode Build(ComponentContext context) => new Text(Label(text => text), TypeRole.BodyM);
            }
            """, "Grid.cs").Single(result => result.ComponentName == "Grid").TypeScript;

        ts.Should().Contain("label(numberOf: (value: string) => string | null)");
    }

    /// <summary>
    /// A delegate member invoked where C# proved it not null keeps that proof in the twin. C#'s flow
    /// analysis reads a lambda with the state where the lambda is written, and TypeScript does not
    /// carry a property's narrowing into a closure, so <c>OnSelect is null ? null : () => OnSelect(i)</c>
    /// was a possibly-null call in eleven twins the moment their delegates were typed. A member C#
    /// did not prove is left as it is.
    /// </summary>
    [Fact]
    public void ADelegateMemberCSharpProvedNotNull_KeepsThatProofInTheTwin()
    {
        var source = """
            using System;
            using eQuantic.UI.Primitives;

            public sealed class Tabs : StatelessComponent
            {
                public Action<int>? OnSelect { get; init; }
                public Action? OnClose { get; init; }

                public override VisualNode Build(ComponentContext context)
                {
                    Action? press = OnSelect is null ? null : () => OnSelect(1);
                    OnClose?.Invoke();
                    return new Text("x", TypeRole.BodyM);
                }
            }
            """;
        var tree = CSharpSyntaxTree.ParseText(source, path: "Tabs.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location));
        var compilation = CSharpCompilation.Create("Probe", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);

        var ts = compiler.CompileSource(source, "Tabs.cs").Single(result => result.ComponentName == "Tabs").TypeScript;

        ts.Should().Contain("() => this.onSelect!(1)", "C# proved OnSelect not null where the lambda is written");
        ts.Should().NotContain("onClose!", "a conditional call proves nothing, and needs nothing");
    }

    [Fact]
    public void TheWrappingSurvivesTheMapping()
    {
        // The name arrives inside arrays and sequences too, and the import has to follow it there.
        var ts = TestHelper.ConvertClass("""
            public decimal[] Prices { get; init; } = [];
            public long[] Stamps { get; init; } = [];
            """);

        ts.Should().Contain("prices!: Decimal[]");
        ts.Should().Contain("stamps!: bigint[]");
        ts.Should().Contain("Decimal } from \"@equantic/runtime\"");
    }
}
