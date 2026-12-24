using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A static is one, whichever class it is named through. Written through a derived class's name it was a property of
/// its own there, and the two answered apart from the first write on (#2885).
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
        }
        // One with an initializer, whose statics the twin writes as accessors, which a derived class inherits.
        public class Rack { public static readonly List<int> All = new() { 1 }; public static int Held = 2; }
        public class Shelf : Rack { }
        public class Kid : Bag { public string Own() { Kid.Count += 2; return Count + "," + Bag.Count; } }
        public class Grandkid : Kid { public new static int Count = 40; }
        public class Outer { public class Inner : Bag { } }
        public class Keep<T> { public static T? Last; }
        public class Ints : Keep<int> { }
        public record Mark { public static int Made; }
        public record Star : Mark;
        public class Card : StatelessComponent
        {
            public static int Drawn;
            public override VisualNode Build(ComponentContext context) => new Text("a", TypeRole.BodyM);
        }
        public class Wide : Card { }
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
    // One a derived class hides is its own.
    [InlineData("Grandkid.Count++; Kid.Count++; return Grandkid.Count + \"|\" + Bag.Count;")]
    // Named in the derived class's own code, through a nested class, a namespace and an alias.
    [InlineData("return new Kid().Own();")]
    [InlineData("Outer.Inner.Shared = \"n\"; var a = Bag.Shared; App.Room.Shared += \"s\"; global::App.Room.Shared += \"g\"; Little.Shared += \"l\"; return a + \"|\" + Bag.Shared;")]
    // A base that is generic, a component's, a record's, and a constant.
    [InlineData("Ints.Last = 7; Keep<int>.Last++; return Ints.Last + \"|\" + Keep<int>.Last;")]
    [InlineData("Wide.Drawn += 2; Card.Drawn++; return Wide.Drawn + \"|\" + Card.Drawn;")]
    [InlineData("Star.Made++; Mark.Made++; return Star.Made + \"|\" + Mark.Made + \"|\" + Kid.Most;")]
    public void AStaticIsOne_WhicheverClassItIsNamedThrough(string statements) =>
        ModuleGraph.AssertSameAsDotNet(Source, false, ("case", statements));
}
