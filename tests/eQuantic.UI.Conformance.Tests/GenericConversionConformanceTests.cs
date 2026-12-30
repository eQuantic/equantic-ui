using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A conversion a generic type declares is one member of its class, whatever type a call closes it over (#3332): the call
/// asked for the name of the closed type, and an explicit one to a text reached JavaScript's own <c>toString</c> of the class.
/// </summary>
public class GenericConversionConformanceTests
{
    private const string Types = """
        #nullable enable
        using System;
        using System.Collections.Generic;

        public sealed class Top<T>
        {
            public T Most { get; init; } = default!;
            public static implicit operator Top<T>(T value) => new() { Most = value };
            public static explicit operator T(Top<T> top) => top.Most;
            public static explicit operator Top<T>(List<T> all) => new() { Most = all[^1] };
        }
        public sealed record Named<T>(T Value) { public static implicit operator Named<T>(T value) => new(value); }
        public readonly record struct Maybe<T>(bool Has, T Value) { public static implicit operator Maybe<T>(T value) => new(true, value); }
        public struct Slot<T> { public T Held; public static implicit operator Slot<T>(T value) => new() { Held = value }; public static implicit operator T(Slot<T> slot) => slot.Held; }

        // Two type parameters, each with a conversion of its own.
        public sealed class Either<L, R>
        {
            public string Side { get; init; } = "";
            public static implicit operator Either<L, R>(L left) => new() { Side = $"left {left}" };
            public static implicit operator Either<L, R>(R right) => new() { Side = $"right {right}" };
        }

        // Its type takes the parameter of the one it is written in.
        public static class Outer<T> { public sealed class Inner { public T Kept { get; init; } = default!; public static implicit operator Inner(T value) => new() { Kept = value }; } }

        public static class Generic
        {
            public static T Back<T>(T value) { Top<T> top = value; return (T)top; }
            public static string Kept<T>(Maybe<T> maybe) => $"{maybe.Has} {maybe.Value}";
        }
        """;

    [SkippableFact]
    public void AGenericTypesConversion_AnswersAsDotNet()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types, typeAnnotations: false,
            ("from a number", "Top<int> top = 9; return $\"{top.Most}\";"),
            ("to a text", "Top<string> top = \"a\"; return (string)top;"),
            ("to a number", "Top<int> top = 9; return $\"{(int)top + 1}\";"),
            ("from a list of them", "var top = (Top<int>)new List<int> { 1, 2 }; return $\"{top.Most}\";"),
            ("a record", "Named<string> named = \"a\"; return named.Value + \"|\" + (named == new Named<string>(\"a\"));"),
            ("a record struct, at an argument", "return Generic.Kept<int>(3) + \"|\" + Generic.Kept<string>(\"a\");"),
            ("a struct, both ways", "Slot<int> slot = 4; int back = slot; return $\"{slot.Held}|{back + 1}\";"),
            ("into a nullable", "int? none = null; Maybe<int>? empty = none; Maybe<int>? full = (int?)5; return $\"{empty is null}|{full!.Value.Value}\";"),
            ("two type parameters", "Either<int, string> left = 1, right = \"b\"; return left.Side + \"|\" + right.Side;"),
            ("a type inside a generic one", "Outer<string>.Inner inner = \"a\"; return inner.Kept;"),
            ("in generic code", "return Generic.Back(7) + \"|\" + Generic.Back(\"a\");"));
    }
}
