using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// What a twin says so that the runtime's strict <c>tsc</c> reads it. A function that reaches itself crossed with no
/// return, which TypeScript cannot infer, and was refused (TS7023, TS7022, #1991). A lambda, an anonymous method and a
/// local function kept a parameter their body never reads, which <c>noUnusedParameters</c> refused (TS6133, #1992),
/// where a method's already took an underscore. The shape the runtime's <c>tsc</c> reads is <c>EmittedWalk</c>.
/// </summary>
public sealed class ATwinPassesTheStrictTscTests
{
    private static string Compile(string members) =>
        new ComponentCompiler().CompileSource($$"""
            #nullable enable
            using System;
            using System.Collections.Generic;
            using System.Diagnostics.CodeAnalysis;
            using System.Threading.Tasks;
            public class Node
            {
                public int Depth;
                public List<Node> Children = new();
                public int Heard;
                {{members}}
            }
            """).Single(result => result.ComponentName == "Node").TypeScript;

    [Fact]
    public void AMethodThatCallsItself_DeclaresItsReturn() =>
        Compile("""
            public int Landing(int target)
            {
                if (Depth == target) return Depth;
                foreach (var child in Children)
                {
                    var inChild = child.Landing(target);
                    if (inChild >= 0) return inChild;
                }
                return -1;
            }
            """).Should().Contain("landing(target: number): number {");

    [Fact]
    public void TwoMethodsThatCallEachOther_BothDeclareTheirReturn() =>
        Compile("""
            public static bool IsEven(int n) => n == 0 || IsOdd(n - 1);
            public static bool IsOdd(int n) => n != 0 && IsEven(n - 1);
            """).Should().Contain("static isEven(n: number): boolean {").And.Contain("static isOdd(n: number): boolean {");

    /// <summary>The app's own type is named, and where C# lets the return be null the declared one lets it too: written
    /// with <c>?</c>, or with nullable annotations off.</summary>
    [Theory]
    [InlineData("public Node Deepest() { Node deepest = this; foreach (var c in Children) { var u = c.Deepest(); if (u.Depth > deepest.Depth) deepest = u; } return deepest; }",
        "deepest(): Node {")]
    [InlineData("public Node? Find(int d) { if (Depth == d) return this; foreach (var c in Children) if (c.Find(d) is { } f) return f; return null; }",
        "find(d: number): Node | null {")]
    [InlineData("""
        #nullable disable
        public Node Find(int d) { if (Depth == d) return this; foreach (var c in Children) { var f = c.Find(d); if (f != null) return f; } return null; }
        #nullable restore
        """, "find(d: number): Node | null {")]
    public void ADeclaredReturn_IsTheTypeCSharpDeclares(string members, string head) =>
        Compile(members).Should().Contain(head);

    [Fact]
    public void AnAsyncMethodThatCallsItself_DeclaresThePromiseOfItsReturn() =>
        Compile("""
            public async Task<int> CountAsync(int n)
            {
                if (n <= 0) return 0;
                await Task.Yield();
                return 1 + await CountAsync(n - 1);
            }
            """).Should().Contain("async countAsync(n: number): Promise<number> {");

    /// <summary>A function that returns nothing from a block is inferred without asking itself, so nothing is said; one
    /// whose expression is of no value says <c>void</c>, where a declared <c>void</c> over a value would be refused.</summary>
    [Fact]
    public void AMethodThatReturnsNothing_SaysItOnlyFromAnExpression()
    {
        var twin = Compile("""
            public void Mark(int depth) { if (depth > 0) Mark(depth - 1); }
            public void Visit(Node node) => node.Children.ForEach(Visit);
            """);

        twin.Should().Contain("mark(depth: number) {").And.Contain("visit(node: Node): void {");
    }

    /// <summary>What the twin returns: a method with an <c>out</c> what its C# returns, since the <c>out</c> is a reference it
    /// is handed (#2653), and one that returns its task, unmarked, a promise.</summary>
    [Theory]
    [InlineData("public bool TryDepth(int n, out int depth) { if (n <= 0) { depth = 0; return true; } var ok = TryDepth(n - 1, out var d); depth = d + 1; return ok; }",
        "tryDepth(n: number, depth: { v: number }): boolean {")]
    [InlineData("public Task Walk(Node? n) => n is null ? Task.CompletedTask : Walk(null);", "): Promise<void> {")]
    // The task itself may be the null, which the promise of its argument does not say.
    [InlineData("public Task<int>? TryFetch(bool ok) => ok ? TryFetch(false) : null;", "tryFetch(ok: boolean): Promise<number> | null {")]
    [InlineData("public Task Run(int n) { Task Step(int k) => k <= 0 ? Task.CompletedTask : Step(k - 1); return Step(n); }",
        "const step = (k: number): Promise<void> =>")]
    public void AReturnTheTwinShapesItself_IsSaidAsTheTwinReturnsIt(string members, string head) =>
        Compile(members).Should().Contain(head);

    /// <summary>A constructor's <c>ref</c> and <c>out</c> is a reference to the caller's variable, whose one member is of the
    /// parameter's type, and one the call discards is of any (#2653).</summary>
    [Fact]
    public void AConstructorsReference_IsOfItsParametersType()
    {
        var twin = Compile("""
            public Node(ref int depth, out string name, out Node? next) { depth++; name = ""; next = null; }
            public static Node Make() { var at = 1; return new Node(ref at, out _, out var next); }
            """);

        twin.Should().Contain("constructor(depth: { v: number }, name: { v: string }, next: { v: Node | null }) {")
            .And.Contain("new Node({ get v() { return at; }, set v($v) { at = $v; } }, { v: undefined! as any }, { get v() { return next; }, set v($v) { next = $v; } })");
    }

    /// <summary>A variable a call is handed by reference is written through an accessor, which TypeScript does not see: one
    /// declared with no value says its type, and one it narrowed to its last value is that type again, where the member reads
    /// it (#2653).</summary>
    [Theory]
    [InlineData("Node made; Make(out made); return made.Depth;", "let made: Node = null!;")]
    [InlineData("Node? found = null; Swap(ref found); return found is null ? 0 : found.Depth;", "Node.swap((found = found! as Node | null, { get v() {")]
    [InlineData("Node? found = null; Swap(ref found); return 0;", "Node.swap({ get v() {")]
    // A null the parameter may leave is no value of a variable that admits none, and Array.Resize leaves none.
    [InlineData("Swap(ref _own!); return _own.Depth;", "Node.swap((this._own = this._own! as Node, (($r0) => ({ get v() {")]
    [InlineData("Array.Resize(ref _held, Depth * 2); return _held.Length;", "(this._held = this._held! as Node[], (($r0) => ({ get v() {")]
    [InlineData("Array.Resize(ref _maybe, Depth * 2); return _maybe.Length;", "(this._maybe = this._maybe! as Node[], (($r0) => ({ get v() {")]
    // An element of a rectangular array is reached through the elements and its place among them, in that order.
    [InlineData("var grid = new Node[1, 2]; Make(out grid[0, 1]); return 0;", "([grid.items, grid.at(0, 1)] as const)")]
    public void AVariableACallWrites_IsOfItsOwnTypeAfterIt(string statements, string written) =>
        Compile($$"""
            public static void Make(out Node next) => next = new Node();
            public static void Swap(ref Node? next) => next = next is null ? new Node() : null;
            private Node _own = new Node(); private Node[] _held = new Node[1]; private Node[]? _maybe;
            public int Find() { {{statements}} }
            """).Should().Contain(written);

    /// <summary>A local two sections of a <c>switch</c> share is declared once, with the zero that says its type (#2653).</summary>
    [Fact]
    public void ALocalTheSectionsOfASwitchShare_IsDeclaredOnceAheadOfIt() =>
        Compile("public int Pick(int n) { switch (n) { case 1: int c = 1; return c; case 2: c = 5; return c; default: return 0; } }")
            .Should().Contain("let c: any = 0;").And.NotContain("let c = 1").And.Contain("c = 1;");

    /// <summary>A null C# lets through only where it is returned, a cast of one included: one handed to a call is not, and a value type's
    /// default is never one.</summary>
    [Theory]
    [InlineData("static string Format(string? s) => s ?? \"\"; public string Name(int n) => n <= 0 ? Format(null!) : Name(n - 1);",
        "name(n: number): string {")]
    [InlineData("public int Zero(int n) => n <= 0 ? default! : Zero(n - 1);", "zero(n: number): number {")]
    // A cast of a forgiven null is one, as a condition often needs it for its type.
    [InlineData("public Node Pick(int n) => n <= 0 ? (Node)null! : Pick(n - 1);", "pick(n: number): Node | null {")]
    public void ANullIsWhatTheFunctionReturns(string members, string head) =>
        Compile(members).Should().Contain(head);

    /// <summary>A property's store is of the type C# gives the backing field: with a null where the getter answers for one, which
    /// the property's own code writes with no warning, and the property's own type everywhere else (#3028).</summary>
    [Theory]
    [InlineData("public string Text { get => field ?? \"\"; set => field = value.Length == 0 ? null : value; } = \"\";", "$text!: string | null;")]
    [InlineData("public string Text => field ??= \"a\";", "$text!: string | null;")]
    [InlineData("public string Text { get { if (field is null) return \"\"; return field; } set; } = \"\";", "$text!: string | null;")]
    [InlineData("public Func<int> Text { get => field ?? (() => 0); set => field = value() == 0 ? null : value; } = () => 1;", "$text!: (() => number) | null;")]
    [InlineData("[field: AllowNull, MaybeNull] public string Text { get => field!; set => field = null; }", "$text!: string | null;")]
    [InlineData("public string Text { get => field; set => field = value.Trim(); } = \"\";", "$text!: string;")]
    [InlineData("public string Text { get; set => field = value.Trim(); } = \"\";", "$text!: string;")]
    [InlineData("public string? Text { get => field; set => field = value?.Trim(); }", "$text!: string | null;")]
    // A function's own null is not the one it answers.
    [InlineData("public Func<string?> Text { get => field ?? (() => null); set => field = value() == \"\" ? null : value; } = () => null;", "$text!: (() => string | null) | null;")]
    [InlineData("public int Text { get => field; set => field = value + 1; }", "$text!: number;")]
    [InlineData("public int? Text { get => field ?? 1; set => field = value; }", "$text!: number | null;")]
    [InlineData("public static string Text { get => field ?? \"\"; set => field = value.Length == 0 ? null : value; } = \"a\";", "static get $text(): string | null {")]
    [InlineData("public static string Text { get => field; set => field = value.Trim(); } = \"a\";", "static get $text(): string {")]
    [InlineData("public static string Text { get => field ?? \"\"; set => field = value.Length == 0 ? null : value; }", "static get $text(): string | null {")]
    public void AStoreIsOfTheTypeCSharpGivesTheField(string property, string store) =>
        Compile(property).Should().Contain(store);

    /// <summary>What a getter answers of a store that may hold a null is of the property's type, where C#'s flow analysis says it
    /// is a value and where the getter answers it, eqc's own getter included: TypeScript reads neither the attribute on the
    /// field nor what a call or a lambda proved (#3028).</summary>
    [Theory]
    [InlineData("[field: AllowNull] public string Text { get; set => field = value; } = \"\";", "return this.$text!;")]
    [InlineData("[field: AllowNull] public string Text { get => field; set => field = value; } = \"\";", "return this.$text!;")]
    [InlineData("[MaybeNull] public string Text { get => field; set => field = value; }", "return this.$text!;")]
    [InlineData("[MaybeNull] public string Text { get => Depth > 0 ? field : \"\"; set => field = value; }", "? this.$text! : ''")]
    [InlineData("public string Text { get { ArgumentNullException.ThrowIfNull(field); return field; } set; } = \"\";", "return this.$text!;")]
    [InlineData("public string Text { get => field?.Length > 0 ? field : \"\"; set; } = \"\";", "? this.$text! : ''")]
    [InlineData("public string Text { get { if (field is null) return \"\"; Func<int> f = () => field.Length; return f().ToString(); } set; } = \"\";", "this.$text!.length")]
    [InlineData("[field: AllowNull] public static string Text { get; set => field = value; } = \"\";", "return this.$text!;")]
    // A nullable property's getter answers the null, and a store of the property's own type needs no word of it.
    [InlineData("public string? Text { get => field; set => field = value?.Trim(); }", "return this.$text;")]
    [InlineData("public string Text { get => field; set => field = value.Trim(); } = \"\";", "return this.$text;")]
    // A read C# says may be null is one here, and so is a write.
    [InlineData("public string Text { get => field ?? \"\"; set => field = value; } = \"\";", "return this.$text ?? '';")]
    public void AGetterAnswersThePropertysOwnType(string property, string written) =>
        Compile(property).Should().Contain(written);

    /// <summary>The same of a record's, whose twin writes its members' types itself, and of a component's.</summary>
    [Theory]
    [InlineData("public record Kept(int N) { PROPERTY }", "$text: string | null;")]
    [InlineData("public struct Kept { public int N; PROPERTY }", "$text: string | null;")]
    [InlineData("public class Kept : eQuantic.UI.Primitives.StatelessComponent { PROPERTY public override eQuantic.UI.Primitives.VisualNode Build(eQuantic.UI.Primitives.ComponentContext context) => null!; }", "$text: string | null;")]
    [InlineData("public record Kept(int N) { static PROPERTY }", "static get $text(): string | null {")]
    [InlineData("public sealed record Kept(int N) { static PROPERTY }", "static $text: string | null = 'a';")]
    [InlineData("public static class Kept { static PROPERTY }", "static $text: string | null = 'a';")]
    public void AStoreOfARecordOrAComponent_IsToo(string type, string store) =>
        new ComponentCompiler().CompileSource("#nullable enable\n" + type
                .Replace("static PROPERTY", "public static string Text { get => field ?? \"\"; set => field = value.Length == 0 ? null : value; } = \"a\";")
                .Replace("PROPERTY", "public string Text { get => field ?? \"\"; set => field = value.Length == 0 ? null : value; }"))
            .Single(result => result.ComponentName == "Kept").TypeScript.Should().Contain(store);

    /// <summary>The same of the getter eqc writes in a record's twin, a struct's, a component's and a static class's.</summary>
    [Theory]
    [InlineData("public record Kept(int N) { PROPERTY }")]
    [InlineData("public struct Kept { public int N; PROPERTY }")]
    [InlineData("public class Kept : eQuantic.UI.Primitives.StatelessComponent { PROPERTY public override eQuantic.UI.Primitives.VisualNode Build(eQuantic.UI.Primitives.ComponentContext context) => null!; }")]
    [InlineData("public record Kept(int N) { static PROPERTY }")]
    [InlineData("public static class Kept { static PROPERTY }")]
    public void AGetterEqcWrites_AnswersThePropertysOwnType(string type) =>
        new ComponentCompiler().CompileSource("#nullable enable\nusing System.Diagnostics.CodeAnalysis;\n" + type
                .Replace("static PROPERTY", "[field: AllowNull] public static string Text { get; set => field = value; } = \"a\";")
                .Replace("PROPERTY", "[field: AllowNull] public string Text { get; set => field = value; }"))
            .Single(result => result.ComponentName == "Kept").TypeScript.Should().Contain("return this.$text!;");

    [Fact]
    public void AMethodThatDoesNotReachItself_LeavesItsReturnToInference() =>
        Compile("public int Twice(int n) => n * 2;").Should().Contain("twice(n: number) {");

    [Fact]
    public void ALocalFunctionThatCallsItself_DeclaresItsReturn() =>
        Compile("""
            public int Sum(int n)
            {
                int Add(int k) => k <= 0 ? 0 : k + Add(k - 1);
                return Add(n);
            }
            """).Should().Contain("const add = (k: number): number =>");

    [Theory]
    [InlineData("public Action<bool> Hear() => hasFocus => Heard++;", "(_hasFocus: boolean) =>")]
    [InlineData("public Action<int, string> Hear() => (count, label) => { Heard++; };", "(_count: number, _label: string) =>")]
    [InlineData("public Action<bool> Hear() => delegate (bool hasFocus) { Heard++; };", "(_hasFocus: boolean) =>")]
    [InlineData("public int Count(int[] values) { int Step(int total, int value) => total + 1; var t = 0; foreach (var v in values) t = Step(t, v); return t; }",
        "const step = (total: number, _value: number) =>")]
    public void AParameterTheBodyNeverReads_TakesAnUnderscore(string members, string head) =>
        Compile(members).Should().Contain(head);

    /// <summary>A read is a name that binds to the parameter: a named argument and an initialized member of the same
    /// name are not one, and a <c>ref</c> parameter is read where the body names it, as any other (#2653).</summary>
    [Theory]
    [InlineData("static void Rewind(int count) { } public Action<int> Reset() => count => Rewind(count: 0);", "(_count: number) =>")]
    [InlineData("public Func<int, Node> Make() => Depth => new Node { Depth = 1 };", "(_Depth: number) =>")]
    [InlineData("public int Peek(ref int state) => 1;", "peek(_state: { v: number })")]
    [InlineData("public void Fill(out int state) { state = 1; }", "fill(state: { v: number })")]
    // A named argument's label is no read, even in a call the method makes to itself.
    [InlineData("public void Reset(int count, bool again) { if (again) Reset(count: 0, again: false); }", "reset(_count: number, again: boolean)")]
    public void AReadIsWhatBindsToTheParameter(string members, string head) =>
        Compile(members).Should().Contain(head);

    [Fact]
    public void AParameterTheBodyReads_KeepsItsName() =>
        Compile("public Func<int, int> Add() => amount => Heard + amount;").Should().Contain("(amount: number) =>");

    /// <summary>The underscore meets no name the function holds, and two discards take two names, where one name twice
    /// is a module no engine parses.</summary>
    [Theory]
    [InlineData("public Func<int, int> Pick() => y => { var _y = 1; return _y; };", "(__y: number) =>")]
    [InlineData("public Func<int, int, int> Zero() => (_, _) => 0;", "(_: number, __: number) =>")]
    public void AnUnderscore_MeetsNoNameTheFunctionHolds(string members, string head) =>
        Compile(members).Should().Contain(head);
}
