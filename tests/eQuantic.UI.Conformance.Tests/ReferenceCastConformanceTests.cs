using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A cast to a reference type refuses a value of another one, with .NET's InvalidCastException and its words, at the point C#
/// runs it (#3050), both sides executed, typed and untyped. The twin handed the value on as it was: <c>(string)o</c> over a
/// decimal was the decimal, and <c>(Dog)animal</c> over a cat a cat C# had promised was a dog.
/// <para>
/// Each refusal has the case that passes beside it, because a check that refuses a value .NET takes is worse than none. What
/// the browser cannot tell apart passes, as the wiki states: a char is a string of one, a list and an array are one, and an
/// interface of .NET's is declared by no value.
/// </para>
/// </summary>
public class ReferenceCastConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading;

        public interface IBark { string Bark(); }
        public class Animal
        {
            public string Name { get; set; } = "someone";
            public string AsDog() { try { return "a dog " + ((Dog)this).Bark(); } catch (InvalidCastException e) { return e.Message; } }
        }
        public class Dog : Animal, IBark { public string Tag { get; set; } = "none"; public string Bark() => Name + " barks"; }
        public class Puppy : Dog { }
        public class Cat : Animal { }
        public record Note(string Text);
        public record Memo(string Text) : Note(Text);
        public class Box<T> { public T Held { get; } public Box(T held) { Held = held; } }
        public class Lost : ArgumentException { public Lost(string message) : base(message) { } }
        public class Kennel { public class Bed { public int Size { get; set; } = 3; } }
        public enum Tone { Warm, Cool }
        public struct Point { public int X; public Point(int x) { X = x; } }

        public static class Steps
        {
            public static string Seen = "";
            public static Animal Next(Animal animal) { Seen += animal.Name + ";"; return animal; }
            public static T As<T>(object value) where T : class => (T)value;
            public static List<Animal> Pack() => new() { new Dog { Name = "Rex" }, new Puppy { Name = "Bob" }, new Cat { Name = "Tom" } };
        }
        """;

    /// <summary>What <paramref name="cast"/> answers over <paramref name="held"/>, or the exception's words.</summary>
    private static string Tried(string held, string cast) =>
        $$"""object o = {{held}}; try { return "" + {{cast}}; } catch (InvalidCastException e) { return e.Message; }""";

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("a string", Tried("\"text\"", "((string)o).Length")),
        ("a null to a string", """object o = null; return ((string)o == null) + "|" + ((string)o ?? "none");"""),
        ("a decimal to a string", Tried("2.50m", "(string)o")),
        ("an int to a string", Tried("2", "(string)o")),
        ("a double to a string", Tried("2.5", "(string)o")),
        ("a long to a string", Tried("2L", "(string)o")),
        ("a bool to a string", Tried("true", "(string)o")),
        ("a date and a time to a string", Tried("new DateTime(2026, 12, 27)", "(string)o")),
        ("a date to a string", Tried("new DateOnly(2026, 12, 27)", "(string)o")),
        ("a time to a string", Tried("new TimeOnly(10, 30)", "(string)o")),
        ("a duration to a string", Tried("TimeSpan.FromMinutes(5)", "(string)o")),
        ("an instant to a string", Tried("new DateTimeOffset(2026, 12, 27, 0, 0, 0, TimeSpan.Zero)", "(string)o")),
        ("an enum's member to a string", Tried("Tone.Cool", "(string)o")),
        ("a float to a string", Tried("0.5f", "(string)o")),
        ("a class to a string", Tried("new Cat()", "(string)o")),
        ("a struct to a string", Tried("new Point(1)", "(string)o")),

        ("a dog to a dog", Tried("new Dog { Name = \"Rex\" }", "((Dog)o).Bark()")),
        ("a puppy to a dog", Tried("new Puppy { Name = \"Bob\" }", "((Dog)o).Bark()")),
        ("a cat to a dog", Tried("new Cat()", "((Dog)o).Name")),
        ("a string to a dog", Tried("\"Rex\"", "((Dog)o).Name")),
        ("an int to a dog", Tried("2", "((Dog)o).Name")),
        ("an enum's member to a dog", Tried("Tone.Cool", "((Dog)o).Name")),
        ("a null to a dog", """object o = null; return ((Dog)o == null) + "|" + ((Dog)o)?.Name;"""),
        ("an animal that is one to a puppy", """Animal a = new Dog(); try { return ((Puppy)a).Name; } catch (InvalidCastException e) { return e.Message; }"""),
        ("a nested type", Tried("new Kennel.Bed()", "((Kennel.Bed)o).Size")),
        ("a base that casts to its heir", """return new Dog { Name = "Rex" }.AsDog() + "|" + new Cat().AsDog();"""),
        ("a member written through a cast", """Animal a = new Dog(); ((Dog)a).Tag = "blue"; ((Dog)a).Name += "!"; return ((Dog)a).Tag + ((Dog)a).Name;"""),
        ("a member written through a cast that fails", """Animal a = new Cat(); try { ((Dog)a).Tag = "blue"; return "written"; } catch (InvalidCastException) { return "refused"; }"""),
        ("the operand is read once, and before the check", """Steps.Seen = ""; try { return ((Dog)Steps.Next(new Cat { Name = "Tom" })).Tag; } catch (InvalidCastException) { return Steps.Seen; }"""),

        ("an interface", Tried("new Dog { Name = \"Rex\" }", "((IBark)o).Bark()")),
        ("a class without it to an interface", Tried("new Cat()", "((IBark)o).Bark()")),
        ("an int to an interface", Tried("2", "((IBark)o).Bark()")),
        // The list goes into an interface, which also tells it the text .NET writes for it: neither takes the other's place.
        ("a list to an interface it has not", """var list = new List<int> { 1 }; try { return ((IBark)list).Bark(); } catch (InvalidCastException) { return "refused"; }"""),
        ("a source of cancellation to IDisposable", """
            var source = new CancellationTokenSource();
            object o = source;
            ((IDisposable)o).Dispose();
            try { source.Cancel(); return "cancelled"; } catch (ObjectDisposedException) { return "disposed"; }
            """),
        ("a registration to IDisposable", """
            var source = new CancellationTokenSource();
            var runs = 0;
            object o = source.Token.Register(() => runs++);
            ((IDisposable)o).Dispose();
            source.Cancel();
            return runs.ToString();
            """),
        ("a class without it to IDisposable", """object o = new Cat(); try { ((IDisposable)o).Dispose(); return "disposed"; } catch (InvalidCastException) { return "refused"; }"""),
        ("a record", Tried("new Memo(\"m\")", "((Note)o).Text")),
        ("a record to its heir", Tried("new Note(\"n\")", "((Memo)o).Text")),
        ("a generic class", Tried("new Box<int>(4)", "((Box<int>)o).Held")),
        ("a class to a generic one", Tried("new Cat()", "((Box<int>)o).Held")),
        ("an exception", Tried("new Lost(\"gone\")", "((ArgumentException)o).Message")),
        ("an exception to another", """Exception e = new Lost("gone"); try { return ((FormatException)e).Message; } catch (InvalidCastException) { return "refused"; }"""),
        ("a list", Tried("new List<int> { 1, 2 }", "((List<int>)o).Count")),
        ("a string to a list", Tried("\"12\"", "((List<int>)o).Count")),
        ("an array", Tried("new[] { 1, 2, 3 }", "((int[])o).Length")),
        ("a class to an array", Tried("new Cat()", "((int[])o).Length")),
        ("bytes", Tried("new byte[] { 1, 2 }", "((byte[])o).Length")),
        ("an interface of .NET's", Tried("new List<int> { 1, 2 }", "((IEnumerable<int>)o).Count()")),
        ("a delegate", """object o = (Func<int>)(() => 7); return ((Func<int>)o)().ToString();"""),
        ("a type parameter", """return Steps.As<Dog>(new Dog { Name = "Rex" }).Name + Steps.As<string>("s");"""),

        ("a loop that names its items' type", """
            var text = "";
            try { foreach (Dog dog in Steps.Pack()) text += dog.Bark() + ";"; } catch (InvalidCastException e) { text += e.Message; }
            return text;
            """),
        ("a sequence cast to its items' type", """
            var text = "";
            try { foreach (var dog in Steps.Pack().Cast<Dog>()) text += dog.Bark() + ";"; } catch (InvalidCastException e) { text += e.Message; }
            return text;
            """),
        ("a sequence of objects cast to strings", """
            object[] items = { "a", null, 2 };
            var text = "";
            try { foreach (var item in items.Cast<string>()) text += (item ?? "null") + ";"; } catch (InvalidCastException e) { text += e.Message; }
            return text;
            """),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACastToAReferenceType_RefusesAValueOfAnotherType(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
