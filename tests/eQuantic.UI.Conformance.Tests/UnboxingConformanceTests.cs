using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An unboxing conversion refuses a value that is not of its target type, with .NET's InvalidCastException, at the
/// point C# runs it (#2488), both sides executed, typed and untyped. The twin handed the value on as it was, so
/// <c>(int)o</c> over a string carried the string into code C# had promised an int, and an argument written after
/// the cast ran before anything threw.
/// <para>
/// Cases for every kind of target: the integers, wide and narrow, the reals, <c>decimal</c>, <c>char</c>,
/// <c>bool</c>, an enum, a struct and a record struct of the app's, and each of them nullable. What the browser cannot
/// tell apart still passes, as the wiki states: an int and a double held as <c>object</c> are one number, so
/// <c>(double)o</c> over a boxed int is not refused. Every case here is one .NET refuses for a reason the value itself
/// shows: a fraction where an int was asked for, a BigInt where a number was, a number past the target's range, a
/// string where a char was.
/// </para>
/// </summary>
public class UnboxingConformanceTests
{
    private const string Source = """
        using System;

        public struct Point { public int X; public Point(int x) { X = x; } }
        public record struct Duo(int A);
        public enum Tone { Warm, Cool }
        public enum Wide : long { One = 1 }

        public static class Seq
        {
            public static string Seen = "";
            public static int Int(int value) { Seen += value; return value; }
        }

        public static class Calls
        {
            public static string Pair(int a, int b) => a + "," + b;
        }

        public static class Steps
        {
            public static readonly object Boxed = "text";
            public static object Generic<T>(T value) => value;
        }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        // The cast throws where C# runs it, before an argument written after it.
        ("an unboxing named before an argument written after it",
            """Seq.Seen = ""; try { return Calls.Pair(b: (int)Steps.Boxed, a: Seq.Int(1)); } catch (InvalidCastException) { return "caught|" + Seq.Seen; }"""),
        ("an unboxing before the next argument",
            """Seq.Seen = ""; try { return Calls.Pair((int)Steps.Boxed, Seq.Int(1)); } catch (InvalidCastException) { return "caught|" + Seq.Seen; }"""),
        ("a string to an int",
            """object o = "text"; try { var n = (int)o; return "unboxed " + n; } catch (InvalidCastException) { return "refused"; }"""),
        // An int: a fraction is a double, and a BigInt a long, neither of which unboxes to it.
        ("a double with a fraction to an int",
            """object o = 1.5; try { return "unboxed " + (int)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a long to an int",
            """object o = 5L; try { return "unboxed " + (int)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("an int to an int and an int?",
            """object o = 7; return (int)o + 1 + "|" + (int?)o;"""),
        // The narrower integers: a number past the target's range was boxed as something else.
        ("300 to a byte",
            """object o = 300; try { return "unboxed " + (byte)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("200 to an sbyte",
            """object o = 200; try { return "unboxed " + (sbyte)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("70000 to a short",
            """object o = 70000; try { return "unboxed " + (short)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("-1 to a ushort",
            """object o = -1; try { return "unboxed " + (ushort)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("-1 to a uint",
            """object o = -1; try { return "unboxed " + (uint)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a string to a uint",
            """object o = "1"; try { return "unboxed " + (uint)o; } catch (InvalidCastException) { return "refused"; }"""),
        // A long and a ulong: a number is an int, and a negative BigInt no ulong.
        ("an int to a long",
            """object o = 5; try { return "unboxed " + (long)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a negative long to a ulong",
            """object o = -1L; try { return "unboxed " + (ulong)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a long and a ulong to themselves",
            """object o = 5L; object u = 5UL; return ((long)o + 1) + "|" + ((ulong)u + 1);"""),
        // A double and a float: anything that is not a number.
        ("a string to a double",
            """object o = "1.5"; try { return "unboxed " + (double)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a bool to a double",
            """object o = true; try { return "unboxed " + (double)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a string to a float",
            """object o = "1.5"; try { return "unboxed " + (float)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a double to a double",
            """object o = 1.5; return ((double)o * 2).ToString();"""),
        // A float boxed through a type parameter is the plain number underneath, which a float takes.
        ("a float boxed in generic code to a float",
            """object o = Steps.Generic(0.5f); return ((float)o * 2).ToString();"""),
        // A decimal: a number is no decimal.
        ("a double to a decimal",
            """object o = 1.5; try { return "unboxed " + (decimal)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a decimal to a decimal",
            """object o = 1.5m; return ((decimal)o + 1m).ToString();"""),
        // A char: a longer string, or a number.
        ("a string of two to a char",
            """object o = "ab"; try { return "unboxed " + (char)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("an int to a char",
            """object o = 65; try { return "unboxed " + (char)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a char to a char",
            """object o = 'x'; return ((char)o).ToString();"""),
        // A bool: a number or a string.
        ("an int to a bool",
            """object o = 1; try { return "unboxed " + (bool)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a string to a bool",
            """object o = "true"; try { return "unboxed " + (bool)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a bool to a bool",
            """object o = true; return (!(bool)o).ToString();"""),
        // An enum: its underlying type unboxes to it, a fraction or another width does not.
        ("a double with a fraction to an enum",
            """object o = 1.5; try { return "unboxed " + (Tone)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a long to an int-backed enum",
            """object o = 1L; try { return "unboxed " + (Tone)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("an int to a long-backed enum",
            """object o = 1; try { return "unboxed " + (Wide)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("each enum's underlying value to it",
            """object o = 1; object w = 1L; return ((Tone)o).ToString() + "|" + (Wide)w;"""),
        // A struct and a record struct of the app's: only their own.
        ("a string to a struct",
            """object o = "p"; try { return "unboxed " + ((Point)o).X; } catch (InvalidCastException) { return "refused"; }"""),
        ("a record struct to another struct",
            """object o = new Duo(1); try { return "unboxed " + ((Point)o).X; } catch (InvalidCastException) { return "refused"; }"""),
        ("a struct to a record struct",
            """object o = new Point(3); try { return "unboxed " + ((Duo)o).A; } catch (InvalidCastException) { return "refused"; }"""),
        ("each struct to itself",
            """object o = new Point(3); object d = new Duo(2); return ((Point)o).X + "|" + ((Duo)d).A;"""),
        // Held as an interface, the same.
        ("a double behind an interface to an int",
            """IFormattable f = 1.5; try { return "unboxed " + (int)f; } catch (InvalidCastException) { return "refused"; }"""),
        // Nullable: null unboxes to null, and anything else is checked as the value type is.
        ("null to a nullable int, struct and enum",
            """object o = null; return ((int?)o).HasValue + "|" + ((Point?)o).HasValue + "|" + ((Tone?)o).HasValue;"""),
        ("a string to an int?",
            """object o = "x"; try { return "unboxed " + (int?)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a double with a fraction to an int?",
            """object o = 1.5; try { return "unboxed " + (int?)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("a string to a struct?",
            """object o = "x"; try { return "unboxed " + ((Point?)o)?.X; } catch (InvalidCastException) { return "refused"; }"""),
        ("a struct to a struct?, and an int to an int?",
            """object o = new Point(4); return ((Point?)o)?.X + "|" + (int?)(object)9;"""),
        ("null to an int",
            """object o = null; try { return "unboxed " + (int)o; } catch (NullReferenceException) { return "null"; }"""),
        ("null to a struct",
            """object o = null; try { return "unboxed " + ((Point)o).X; } catch (NullReferenceException) { return "null"; }"""),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnUnboxing_RefusesAValueOfAnotherType(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
