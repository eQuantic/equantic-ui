using eQuantic.UI.Compiler;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>What a class that is <c>IEquatable</c> of several types writes to tell its values apart (#3065).</summary>
public class TypesAskedByNameTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        namespace App;
        public class Slot<T> { public T? Held; }
        public class Round { public int Radius; }
        public class Rounder : Round { }
        public class Plain { public int N; }
        public class Badge : IEquatable<Badge>, IEquatable<Round>, IEquatable<int>
        {
            public bool Equals(Badge? other) => ReferenceEquals(this, other);
            public bool Equals(Round? other) => other?.Radius == 1;
            public bool Equals(int other) => other == 2;
        }
        public class Shelf : IEquatable<Slot<int>>, IEquatable<Slot<string>>, IEquatable<int>
        {
            public bool Equals(Slot<int>? other) => true;
            public bool Equals(Slot<string>? other) => true;
            public bool Equals(int other) => other == 1;
        }
        public class Rows : IEquatable<int[]>, IEquatable<List<int>>, IEquatable<string>
        {
            public bool Equals(int[]? other) => true;
            public bool Equals(List<int>? other) => true;
            public bool Equals(string? other) => true;
        }
        public class Single : IEquatable<Slot<int>>, IEquatable<int>
        {
            public bool Equals(Slot<int>? other) => true;
            public bool Equals(int other) => other == 1;
        }
        """;

    private static string Module(string name) =>
        new ComponentCompiler().CompileSource(Source, "Probe.cs").Single(result => result.ComponentName == name).TypeScript;

    [Fact]
    public void AClassOfTheSameAssembly_IsAskedByTheNameItDeclares_WithNoImport()
    {
        Module("Badge").Should().Contain("$eq$types$implements($value, 'App.Round')").And.Contain("$value instanceof Badge")
            .And.NotContain("instanceof Round");
        Module("Round").Should().Contain("static $interfaces = ['App.Round']");
        Module("Plain").Should().NotContain("$interfaces", "nothing asks for it");
    }

    [Fact]
    public void TypesHeldAlike_AreLeftToEqualsOfObject()
    {
        // Both forms share one key of the map, which names one method for the two.
        Module("Shelf").Should().Contain("'System.IEquatable<T>|App.Slot<T>': ($value: any) => false").And.Contain("Number.isInteger($value)")
            .And.NotContain("App.Slot`1");
        Module("Rows").Should().Contain("typeof $value === 'string'").And.NotContain("Array.isArray($value)");
        Module("Single").Should().Contain("$eq$types$implements($value, 'App.Slot`1[T]')");
    }
}
