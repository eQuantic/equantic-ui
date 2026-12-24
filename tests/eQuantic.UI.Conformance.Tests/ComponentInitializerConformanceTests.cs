using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a component's fields and properties start as (#2772). C# gives a primary constructor's parameters their values
/// before any initializer runs, and runs the initializers in the order they are written, a derived type's before its
/// base's constructor. The twin wrote each field's initializer on the class, which JavaScript runs before the line of the
/// constructor that stores a parameter: <c>private string _name = name;</c> started undefined, and
/// <c>= person.Name</c> threw, on a page the server had drawn right.
/// </summary>
public class ComponentInitializerConformanceTests
{
    private const string Header = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;

        public sealed record Person(string Name);

        public static class Steps
        {
            public static string Log = "";
            public static int At(string name) { Log += name; return Log.Length; }
        }

        """;

    private const string Parameters = Header + """
        public sealed class Greeting(Person person, string word = "hello") : StatefulComponent
        {
            private string _name = person.Name;
            private string _word = word;
            private readonly List<string> _letters = person.Name.Select(letter => letter.ToString()).ToList();
            public string Says => _word + " " + _name + " " + _letters.Count;
            public string Again() => person.Name;
            public override VisualNode Build(ComponentContext context) => new Text(Says);
        }

        public sealed class Plain(string name) : StatelessComponent
        {
            private readonly string _name = name;
            public int Length { get; } = name.Length;
            public string Shown => "[" + _name + "] " + Length;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Titled(string title) : StatelessComponent
        {
            public string Title { get; init; } = title;
            private readonly int _length = title.Length;
            public string Shown => Title + _length;
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }

        public sealed class Counted(int count) : StatefulComponent
        {
            private int _first = count++;
            public int Second { get; } = count++;
            private int _third = count;
            public string Shown => _first + "|" + Second + "|" + _third + "|" + count;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Doubled(int value) : StatefulComponent
        {
            public int Value { get => field; set => field = value * 2; } = value + 1;
            public override VisualNode Build(ComponentContext context) => new Text("" + Value);
        }

        public sealed class Trimmed(string? href, int count) : StatelessComponent
        {
            public string? Href { get; init; } = href?.Trim();
            public long Count { get; init; } = count;
            public string Shown => "[" + Href + "] " + Count * 4_000_000_000L;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Named(string caption, string item) : StatelessComponent
        {
            private readonly string _both = caption + item;
            public string Caption() => "[" + _both + "]";
            public int this[int i] => i * 2;
            public override VisualNode Build(ComponentContext context) => new Text(Caption());
        }
        """;

    private static readonly (string Name, string Statements)[] ParameterCases =
    [
        ("a member of a parameter", "return new Greeting(new Person(\"Ana\")).Says;"),
        ("a parameter a method reads too", "var g = new Greeting(new Person(\"Ana\"), \"hi\"); return g.Says + g.Again();"),
        ("a parameter itself", "return new Plain(\"Ana\").Shown;"),
        ("a property of the parameter's own name", "return new Titled(\"Ana\").Shown + new Titled(\"Ana\") { Title = \"Bia\" }.Shown;"),
        ("a parameter each initializer steps", "return new Counted(4).Shown;"),
        ("a property of the parameter's name, through a conversion", "return new Trimmed(\" /p \", 3).Shown + new Trimmed(null, 0) { Href = \"/q\" }.Shown;"),
        ("a parameter a method and an indexer have the name of", "var n = new Named(\"a\", \"b\"); return n.Caption() + n[4];"),
        ("a guarded store", "var d = new Doubled(3); var before = d.Value; d.Value = 5; return before + \"|\" + d.Value;"),
    ];

    private const string Order = Header + """
        public sealed class Ordered : StatefulComponent
        {
            public int First { get; } = Steps.At("a");
            private int _second = Steps.At("b");
            public int Third { get; set; } = Steps.At("c");
            private int _fourth = Steps.At("d");
            public int Fifth { get => field; set => field = value; } = Steps.At("e");
            private int _sixth = Steps.At("f");
            public string Shown => First + "|" + _second + "|" + Third + "|" + _fourth + "|" + Fifth + "|" + _sixth;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Written : StatefulComponent
        {
            private readonly List<int> _items = new() { 1, 2 };
            private int _total;
            public Written(int more) { _items.Add(more); _total = _items.Sum(); }
            public string Shown => _items.Count + "|" + _total;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        """;

    private static readonly (string Name, string Statements)[] OrderCases =
    [
        ("fields and properties in the order written", "Steps.Log = \"\"; var o = new Ordered(); return o.Shown + Steps.Log;"),
        ("an object initializer after them", "Steps.Log = \"\"; var o = new Ordered { Third = 9 }; return o.Shown + Steps.Log;"),
        ("before a constructor's body", "return new Written(3).Shown;"),
        ("each instance its own", "var a = new Written(3); var b = new Written(4); return a.Shown + b.Shown;"),
    ];

    private const string Bases = Header + """
        public abstract class Framed : StatelessComponent
        {
            private readonly int _frame = Steps.At("f");
            protected Framed(int width) { Steps.At("w" + width); }
            public int Frame => _frame;
        }

        public sealed class Card(int width) : Framed(width + Steps.At("x"))
        {
            private readonly int _card = Steps.At("c" + width);
            public int Order { get; init; } = Steps.At("o");
            public string Shown => _card + "|" + Order + "|" + Frame;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Cased(int Width) : Framed(Width)
        {
            private int _wide = Width++;
            public string Shown => _wide + "|" + Width;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Explicit : Framed
        {
            private readonly int _own = Steps.At("e");
            public Explicit() : base(Steps.At("y")) { Steps.At("z"); }
            public override VisualNode Build(ComponentContext context) => new Text("" + _own);
        }

        public abstract class Kinded : StatelessComponent
        {
            public virtual string Kind { get; } = "base";
            public virtual int Rank { get; } = 1;
        }

        public sealed class Special : Kinded
        {
            public override string Kind { get; } = "special";
            public override int Rank { get; }
            public override VisualNode Build(ComponentContext context) => new Text(Kind);
        }
        """;

    private static readonly (string Name, string Statements)[] BaseCases =
    [
        ("before the base's constructor", "Steps.Log = \"\"; var c = new Card(7); return c.Shown + Steps.Log;"),
        ("before the base's constructor, and an object initializer", "Steps.Log = \"\"; var c = new Card(7) { Order = 40 }; return c.Shown + Steps.Log;"),
        ("a parameter written with a capital", "Steps.Log = \"\"; return new Cased(3).Shown + Steps.Log;"),
        ("a constructor that calls its base's", "Steps.Log = \"\"; new Explicit(); return Steps.Log;"),
        ("a property that overrides its base's", "var s = new Special(); return s.Kind + s.Rank;"),
    ];

    private const string Lambdas = Header + """
        public sealed class Reads(int count) : StatefulComponent
        {
            private readonly Func<int> _read = () => count;
            public string Bumped() { var before = _read(); count++; return before + "|" + _read(); }
            public override VisualNode Build(ComponentContext context) => new Text("" + count);
        }

        public abstract class Based : StatefulComponent
        {
            protected Based(int start) { Start = start; }
            public int Start { get; }
        }

        public sealed class ReadsOverABase(int count) : Based(count)
        {
            private readonly Func<int> _read = () => count;
            public string Bumped() { var before = _read(); count++; return before + "|" + _read() + "|" + Start; }
            public override VisualNode Build(ComponentContext context) => new Text("" + count);
        }

        public class PlainBase { }

        public sealed class PlainReads(int count) : PlainBase
        {
            private readonly Func<int> _read = () => count;
            public string Bumped() { var before = _read(); count++; return before + "|" + _read(); }
        }

        public sealed class PlainCounted(int count)
        {
            private int _first = count++;
            public string Shown => _first + "|" + count;
        }
        """;

    private static readonly (string Name, string Statements)[] LambdaCases =
    [
        ("a lambda reads what a method wrote", "return new Reads(4).Bumped();"),
        ("a lambda over a base of its own", "return new ReadsOverABase(4).Bumped();"),
        ("a plain class's lambda", "return new PlainReads(4).Bumped();"),
        ("a plain class's stepped parameter", "return new PlainCounted(4).Shown;"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnInitializer_ReadsTheConstructorsParameters(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Parameters, typeAnnotations, ParameterCases);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Initializers_RunInTheOrderTheyAreWritten(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Order, typeAnnotations, OrderCases);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Initializers_RunBeforeABasesConstructor(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Bases, typeAnnotations, BaseCases);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALambdaAnInitializerMakes_ReadsTheParameterTheInstanceHolds(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Lambdas, typeAnnotations, LambdaCases);
}
