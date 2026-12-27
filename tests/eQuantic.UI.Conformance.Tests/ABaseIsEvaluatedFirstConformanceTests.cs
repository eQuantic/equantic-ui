using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A class is evaluated after the one it extends, whichever of them a page names first (#2915). A base whose own code makes a
/// class derived from it imports that class's module, which imports the base's, and a page that named the base alone did not
/// load: the browser met <c>class Circle extends Shape</c> before there was a <c>Shape</c>. Each case is a graph of its own with
/// ONE read in it, so the module that read imports is the one the graph is entered by.
/// </summary>
public class ABaseIsEvaluatedFirstConformanceTests
{
    private const string Record = """
        public abstract record Shape(int N) { public static int Made = 2; public static Shape Default => new Circle(4); }
        public record Circle(int N) : Shape(N);
        """;

    private const string Component = """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;
        public abstract class CardBase : StatelessComponent { public static int Drawn = 6; public static CardBase Empty() => new Note(); public string Said = "card"; }
        public class Note : CardBase { public override VisualNode Build(ComponentContext context) => new Text(Said, TypeRole.BodyM); }
        """;

    private const string Plain = """
        public class Tree { public virtual string Name() => "tree"; public static Tree Default() => new Leaf(); }
        public class Leaf : Tree { public override string Name() => "leaf"; }
        """;

    // A base that makes two classes derived from it fails whichever of the two the graph is entered by, too.
    private const string Fan = """
        public abstract class Shape { public abstract string Name(); public static string All() => new Square().Name() + new Circle().Name(); }
        public class Circle : Shape { public override string Name() => "circle"; }
        public class Square : Shape { public override string Name() => "square"; }
        """;

    // The base reaches the last of its line, through a class that extends nothing.
    private const string Line = """
        public class Root { public virtual string Name() => "root"; public string Grown() => new Gardener().Grow().Name(); }
        public class Branch : Root { public override string Name() => "branch"; }
        public class Twig : Branch { public override string Name() => "twig of " + base.Name(); }
        public class Gardener { public Root Grow() => new Twig(); }
        """;

    // A static class that holds nothing crosses as functions, each a module of its own.
    private const string Functions = """
        public abstract class Shape { public abstract string Name(); public string Beside() => Shapes.Round().Name(); }
        public class Circle : Shape { public override string Name() => "circle"; }
        public static class Shapes { public static Shape Round() => new Circle(); }
        """;

    private const string Generic = """
        public abstract class Node<T> { public T? Value; public static Node<int> Of(int value) => new Number { Value = value }; public string Said() => this is Number ? "number " + Value : "node"; }
        public class Number : Node<int> { }
        """;

    private const string Fault = """
        using System;
        public class AppFault : Exception { public AppFault(string message) : base(message) { } public static AppFault Missing(string what) => new NotThere(what); }
        public class NotThere : AppFault { public NotThere(string what) : base(what + " is not there") { } }
        """;

    // Two groups, one over the other: the first one's base extends a class of the second.
    private const string Two = """
        public class Low { public virtual int Height() => 1; public static Low Lowest() => new Lower(); }
        public class Lower : Low { public override int Height() => 0; }
        public class High : Lower { public static High Highest() => new Higher(); public override int Height() => 8; }
        public class Higher : High { public override int Height() => 9; }
        """;

    // .NET runs a static's initializer when the class is first used, and by then both classes are there.
    private const string Static = """
        public class Shape { public static readonly Shape Unit = new Circle(1); public int N; public Shape(int n) => N = n; }
        public class Circle : Shape { public Circle(int n) : base(n) { } }
        """;

    // A cycle the compiler leaves as it is: neither class extends the other.
    private const string Pair = """
        public class Order { public string Says() => "order of " + new Buyer().Name(); public string Id() => "7"; }
        public class Buyer { public string Name() => "buyer"; public string Last() => "bought " + new Order().Id(); }
        """;

    // A cast names the heir's class as it is asked (#3050), so the base imports it as a value.
    private const string Cast = """
        public class Animal { public string Kind = "animal"; public string Worn() => ((Dog)this).Collar; }
        public class Dog : Animal { public string Collar = "blue"; }
        """;

    public static TheoryData<string, string, string> EveryWayIn => new()
    {
        { "a record's base", Record, "return Shape.Made;" },
        { "a record's base, which makes the derived one", Record, "return Shape.Default.N;" },
        { "a derived record", Record, "return new Circle(3).N;" },
        { "a component's base", Component, "return CardBase.Drawn;" },
        { "a component's base, which makes the derived one", Component, "return CardBase.Empty().Said;" },
        { "a derived component", Component, "return new Note().Said;" },
        { "a class's base", Plain, "return Tree.Default().Name();" },
        { "a derived class", Plain, "return new Leaf().Name();" },
        { "a base of two", Fan, "return Shape.All();" },
        { "the first of the two", Fan, "return new Circle().Name();" },
        { "the second of the two", Fan, "return new Square().Name();" },
        { "the root of a line", Line, "return new Root().Grown();" },
        { "the middle of a line", Line, "return new Branch().Name();" },
        { "the end of a line", Line, "return new Twig().Name();" },
        { "what makes the end of a line", Line, "return new Gardener().Grow().Name();" },
        { "a function that makes a derived class", Functions, "return Shapes.Round().Name();" },
        { "a derived class whose base calls a function", Functions, "return new Circle().Beside();" },
        { "a generic base", Generic, "return Node<string>.Of(4).Said();" },
        { "an exception's base", Fault, "return AppFault.Missing(\"it\").Message;" },
        { "a derived exception", Fault, "try { throw new NotThere(\"it\"); } catch (AppFault e) { return e.Message; }" },
        { "the lower of two groups", Two, "return Low.Lowest().Height();" },
        { "the higher of two groups", Two, "return High.Highest().Height();" },
        { "a static that makes the derived class", Static, "return Shape.Unit.N;" },
        { "a static of the base, by the derived class", Static, "return new Circle(2).N + Circle.Unit.N;" },
        { "a base that casts to its heir", Cast, "return new Animal().Kind;" },
        { "the heir a base casts to", Cast, "return new Dog().Worn();" },
        { "two classes that name each other", Pair, "return new Order().Says();" },
        { "the other of the two", Pair, "return new Buyer().Last();" },
    };

    [Theory]
    [MemberData(nameof(EveryWayIn))]
    public void AGraphLoads_WhicheverModuleIsMetFirst_InTheBundle(string wayIn, string source, string read) =>
        ModuleGraph.AssertSameAsDotNet(source, typeAnnotations: true, (wayIn, read));

    [Theory]
    [MemberData(nameof(EveryWayIn))]
    public void AGraphLoads_WhicheverModuleIsMetFirst_AsWritten(string wayIn, string source, string read) =>
        ModuleGraph.AssertSameAsDotNet(source, typeAnnotations: false, (wayIn, read));
}
