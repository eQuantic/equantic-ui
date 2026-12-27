using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A static is one, whichever class it is named through. Written through a derived class's name it was a property of
/// its own there, and the two answered apart from the first write on (#2885): a class that can be derived from writes
/// the statics C# can write as accessors, which a derived class inherits to write as well as to read.
/// </summary>
public class InheritedStaticConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;
        using Little = App.Room;
        public class Bag
        {
            public static string? Shared;
            public static int Count { get; set; }
            public const int Most = 9;
            public static event Action<int>? Rang;
            public static int Heard;
            public static void Ring(int n) => Rang?.Invoke(n);
            public static string Fill(string text) { Shared = text; return "filled " + Shared; }
            public static void Set(out string text) => text = "set";
            // One whose setter guards its store, and one whose getter fills it.
            public static int Twice { get; set => field = value * 2; }
            public static List<int> Lazy => field ??= new() { 1 };
        }
        // One only the class itself reaches, which it names through the derived one.
        public class Den { private static int _hidden; public static string Bump() { Cub._hidden += 2; ++_hidden; return _hidden + "," + Cub._hidden; } }
        public class Cub : Den { }
        // One with an initializer, whose statics initialize in order.
        public class Rack { public static readonly List<int> All = new() { 1 }; public static int Held = 2; }
        public class Shelf : Rack { }
        public class Kid : Bag { public string Own() { Kid.Count += 2; return Count + "," + Bag.Count; } }
        public class Grandkid : Kid { public new static int Count = 40; }
        public class Crate<T> : Bag { }
        public class Outer { public class Inner : Bag { } }
        // A generic base, whose closed types .NET keeps apart.
        public abstract class Store<T> where T : Store<T> { public static int Hits; public static T? Instance; }
        public class Users : Store<Users> { }
        public class Orders : Store<Orders> { }
        public class Keep<T> { public static T? Last; }
        public class Objs : Keep<object> { }
        public class Strs : Keep<string> { }
        // Bases whose own module reaches the derived one.
        public abstract record Shape(int N) { public static int Made = 2; public static Shape Default => new Circle(4); public static Shape Of(int n) => new Circle(n); }
        public record Circle(int N) : Shape(N);
        public record Square(int N) : Shape(N);
        public abstract class Stamp : StatelessComponent { public static int Pressed = 6; public static Stamp Empty() => new Ink(); }
        public class Ink : Stamp { public override VisualNode Build(ComponentContext context) => new Text("i", TypeRole.BodyM); }
        public class Tree { public static List<int> Seen = new() { 1 }; public static int Leaves; public virtual string Name() => "tree"; public static Tree Default() => new Leaf(); }
        public class Leaf : Tree { public override string Name() => "leaf"; }
        public class Reader { public int Read() => ++Leaf.Leaves + Leaf.Seen.Count; public static string Named() => Leaf.Default().Name(); }
        public record Row(int N) { public int Sum() => N + ++Circle.Made; }
        public record Mark { public static int Made; }
        public record Star : Mark;
        public class Card : StatelessComponent
        {
            public static int Drawn;
            public override VisualNode Build(ComponentContext context) => new Text("a", TypeRole.BodyM);
        }
        public class Wide : Card { }
        // A static of the derived class's own, which holds nothing until it is written: sealed, generic, and private.
        public class Tag
        {
            public static string Label => field ??= "tag";
            public static string? Title { get; set => field = value; }
            public static int Next => ++field;
            public static int Seen;
            private static string? Own => field ??= "tag";
            public static string? OfTag() => Own;
        }
        public sealed class Tab : Tag
        {
            public new static string Label => field ??= "tab";
            public new static string? Title { get; set => field = value; }
            public new static int Next => ++field;
            public new static int Seen = 40;
            private static string? Own => field ??= "tab";
            public static string? OfTab() => Own;
        }
        public class Pin<T> : Tag { public new static string Label => field ??= "pin"; }
        public abstract class Bell : StatelessComponent
        {
            public static event Action<int>? Rang;
            public static string Mark => field ??= "bell";
            public static bool Heard() => Rang is not null;
        }
        public sealed class Chime : Bell
        {
            public new static event Action<int>? Rang;
            public new static string Mark => field ??= "chime";
            public static bool Any() => Rang is not null;
            public override VisualNode Build(ComponentContext context) => new Text("c", TypeRole.BodyM);
        }
        // Two names every JavaScript class has of its own.
        public class Named { public static string Name = "b"; public static int Length(string text) => text.Length; }
        public class Nick : Named { }
        public class Pet : Nick { }
        public class Self : Named { public new static string Name = "s"; }
        public record Span { public static int Length { get; set; } = 4; public static event Action? Name; public static void Say() => Name?.Invoke(); }
        public record Reach : Span;
        public abstract class Titled : StatelessComponent { public static string Name { get; set; } = "t"; }
        public class Sub : Titled { public override VisualNode Build(ComponentContext context) => new Text("s", TypeRole.BodyM); }
        public class Kept<T> { public static readonly string Name = "k"; }
        public class Whole : Kept<int> { }
        // An element of the page.
        public class Box : eQuantic.UI.Web.HtmlElement
        {
            public static int Count { get; set; }
            public override eQuantic.UI.Web.HtmlNode Render() { return new eQuantic.UI.Web.HtmlNode { Tag = "i", TextContent = "b" }; }
        }
        public class Tall : Box { }
        namespace App { public class Room : Bag { } }
        """;

    [SkippableTheory]
    // The issue's case, then a write through each name, read through both.
    [InlineData("Bag.Shared = \"\"; Kid.Shared += \"a\"; return Bag.Shared + \"|\" + Kid.Shared;")]
    [InlineData("Kid.Shared = \"a\"; Bag.Shared += \"b\"; Kid.Shared += \"c\"; return Bag.Shared + \"|\" + Kid.Shared + \"|\" + Grandkid.Shared;")]
    [InlineData("Kid.Count++; Bag.Count += 3; --Kid.Count; return Bag.Count + \"|\" + Kid.Count;")]
    [InlineData("Kid.Shared ??= \"first\"; Bag.Shared ??= \"second\"; return Bag.Shared + \"|\" + Kid.Shared;")]
    // An out argument, a deconstruction, and a type whose statics have an initializer.
    [InlineData("Bag.Set(out Kid.Shared); (Kid.Count, var rest) = (5, 6); return Bag.Shared + Bag.Count + rest;")]
    [InlineData("Shelf.All.Add(2); Shelf.Held += 3; Rack.Held++; return Rack.All.Count + \"|\" + Rack.Held + \"|\" + Shelf.Held;")]
    // A method and its group, which write the static they were declared beside.
    [InlineData("var said = Kid.Fill(\"x\"); Func<string, string> f = Grandkid.Fill; return said + \"|\" + f(\"y\") + \"|\" + Bag.Shared + \"|\" + Kid.Shared;")]
    // An event.
    [InlineData("Kid.Rang += n => Bag.Heard += n; Kid.Ring(2); Bag.Ring(3); return Kid.Heard + \"|\" + Bag.Heard;")]
    // An accessor of the app's over a store of its own, and a private one, named inside its class.
    [InlineData("Kid.Twice = 3; var a = Bag.Twice; Bag.Twice++; return a + \"|\" + Kid.Twice + \"|\" + Bag.Twice;")]
    [InlineData("Kid.Lazy.Add(2); Bag.Lazy.Add(3); return Kid.Lazy.Count + \"|\" + Bag.Lazy.Count + \"|\" + ReferenceEquals(Kid.Lazy, Bag.Lazy);")]
    [InlineData("return Cub.Bump() + \"|\" + Den.Bump();")]
    // One a derived class hides is its own.
    [InlineData("Grandkid.Count++; Kid.Count++; return Grandkid.Count + \"|\" + Bag.Count;")]
    // Named in the derived class's own code, through a nested class, a namespace and an alias.
    [InlineData("return new Kid().Own();")]
    [InlineData("Outer.Inner.Shared = \"n\"; var a = Bag.Shared; App.Room.Shared += \"s\"; global::App.Room.Shared += \"g\"; Little.Shared += \"l\"; return a + \"|\" + Bag.Shared;")]
    // A base that is generic keeps a static for each closed type, whose derived ones must not share one.
    [InlineData("Users.Hits++; Users.Hits++; Orders.Hits++; return Users.Hits + \"|\" + Orders.Hits;")]
    [InlineData("Users.Instance ??= new Users(); Orders.Instance ??= new Orders(); return (Users.Instance is Users) + \"|\" + (Orders.Instance is Orders);")]
    [InlineData("Objs.Last = 1; Strs.Last = \"a\"; return Objs.Last + \"|\" + Strs.Last;")]
    // A generic class over a base that is not.
    [InlineData("Crate<int>.Count++; Crate<string>.Count += 2; return Bag.Count + \"|\" + Crate<int>.Count;")]
    // A base whose module reaches the derived class: a read, a write, a call and a property.
    [InlineData("return Circle.Made + \"|\" + Circle.Of(3).N + \"|\" + Circle.Default.N;")]
    [InlineData("var first = new Circle(1); return first.N + \"|\" + Square.Made;")]
    [InlineData("Square.Made++; return Circle.Made + \"|\" + new Square(3).N;")]
    [InlineData("Ink.Pressed += 1; return Ink.Pressed + \"|\" + Stamp.Pressed;")]
    [InlineData("Leaf.Leaves++; return Leaf.Default().Name() + Leaf.Seen.Count + Leaf.Leaves;")]
    [InlineData("return new Reader().Read() + \"|\" + Reader.Named();")]
    [InlineData("return new Row(1).Sum() + \"|\" + Circle.Made;")]
    // A local, a lambda's parameter and a loop's variable spelled as the base.
    [InlineData("int Bag = 5; Kid.Count = 2; return Kid.Count + Bag;")]
    [InlineData("Kid.Count = 1; Func<int, int> f = Bag => Kid.Count + Bag; return f(3);")]
    [InlineData("var t = 0; foreach (var Rack in new[] { 1, 2 }) t += Shelf.Held + Rack; return t;")]
    [InlineData("Kid.Shared = \"a\"; string? text = \"b\"; int Bag = 5; return text?.Insert(0, Kid.Shared) + Bag;")]
    [InlineData("void Write() { int Bag = 5; Kid.Count = 2 + Bag - 5; } Write(); return Kid.Count + \"|\" + Bag.Count;")]
    // A component's, a record's, and a constant.
    [InlineData("Wide.Drawn += 2; Card.Drawn++; return Wide.Drawn + \"|\" + Card.Drawn;")]
    [InlineData("Star.Made++; Mark.Made++; return Star.Made + \"|\" + Mark.Made + \"|\" + Kid.Most;")]
    [InlineData("Tall.Count++; Box.Count += 2; return Box.Count + \"|\" + Tall.Count;")]
    // One the derived class declares again, which its base's never takes: a store that starts at null, a count, a field, an event.
    [InlineData("var k = Tab.Label; return Tag.Label + \"|\" + k + \"|\" + Pin<int>.Label;")]
    [InlineData("var b = Tag.Label; return b + \"|\" + Tab.Label + \"|\" + Pin<int>.Label;")]
    [InlineData("Tab.Title = \"k\"; var a = Tag.Title; Tag.Title = \"b\"; return (a ?? \"none\") + \"|\" + Tab.Title + \"|\" + Tag.Title;")]
    [InlineData("var k = Tab.OfTab(); return k + \"|\" + Tag.OfTag() + \"|\" + Tab.Next + Tab.Next + Tag.Next;")]
    [InlineData("Tab.Seen++; Tag.Seen++; return Tab.Seen + \"|\" + Tag.Seen;")]
    [InlineData("Chime.Rang += n => { }; return Chime.Any() + \"|\" + Bell.Heard() + \"|\" + Chime.Mark + \"|\" + Bell.Mark;")]
    // One called as JavaScript calls a name and a length of its own.
    [InlineData("var a = Nick.Name; Nick.Name = \"x\"; Pet.Name += \"y\"; return a + \"|\" + Named.Name + \"|\" + Pet.Name + \"|\" + Pet.Length(\"abc\");")]
    [InlineData("Self.Name += \"w\"; return Self.Name + \"|\" + Named.Name + \"|\" + Self.Length(\"ab\");")]
    [InlineData("var said = 0; Reach.Length += 2; Reach.Name += () => said++; Span.Say(); return Span.Length + \"|\" + Reach.Length + \"|\" + said;")]
    [InlineData("Sub.Name += \"d\"; return Titled.Name + \"|\" + Sub.Name + \"|\" + Whole.Name;")]
    public void AStaticIsOne_WhicheverClassItIsNamedThrough(string statements)
    {
        ModuleGraph.AssertSameAsDotNet(Source, false, ("case", statements));
        ModuleGraph.AssertSameAsDotNet(Source, true, ("case", statements));
    }
}
