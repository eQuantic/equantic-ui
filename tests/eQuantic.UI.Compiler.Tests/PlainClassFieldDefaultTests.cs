using eQuantic.UI.Compiler;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A PLAIN class's field declared with no initializer still has a value in C# — its type's default —
/// and its twin has to start with the same one.
/// <para>
/// The constructor of a plain class wrote only the fields that HAD an initializer and skipped the
/// rest, so a <c>bool</c> began life <c>undefined</c>: neither true nor false, read as true by
/// <c>!flag</c> and as false by <c>flag === false</c>, and refused by tsc outright (TS2564) as soon as
/// nothing in the constructor assigned it. Found when the code editor's engine — a plain class with a
/// <c>private bool _dragging;</c> — became transpiled code. The component path had answered this from
/// the type for a while (<see cref="FieldDefaultTests"/>); a plain class is the same C#.
/// </para>
/// </summary>
public class PlainClassFieldDefaultTests
{
    private const string Source = """
        public enum Mode { Idle, Busy }

        public sealed class Machine
        {
            private bool _dragging;
            private int _count;
            private float _scale;
            private long _ticks;
            private decimal _total;
            private char _last;
            private Mode _mode;
            private string? _name;
            private int? _maybe;
            private bool? _flagged;
            private int _seeded = 7;

            public bool Dragging => _dragging;
        }
        """;

    private static string Emit()
    {
        var results = new ComponentCompiler().CompileSource(Source, "Machine.cs").ToList();
        var machine = results.Single(r => r.ComponentName == "Machine");
        machine.Success.Should().BeTrue(string.Join("; ", machine.Errors.Select(e => e.Message)));
        return machine.TypeScript;
    }

    [Fact]
    public void AFieldWithNoInitializerStartsAtItsTypesDefault()
    {
        var ts = Emit();

        ts.Should().Contain("_dragging: boolean = false;");
        ts.Should().Contain("_count: number = 0;");
        ts.Should().Contain("_scale: number = 0;");
        ts.Should().Contain("this._ticks = $eq.num.long(0);");
        ts.Should().Contain("this._total = $eq.num.dec(0);");
        ts.Should().Contain("this._last = '\\u0000';");
        // An enum is its member NAME at runtime: the default is the zero member.
        ts.Should().Contain("this._mode = 'idle';");
    }

    [Fact]
    public void AnInitializerStillWins()
    {
        var ts = Emit();

        ts.Should().Contain("_seeded: number = 7;");
    }

    /// <summary>
    /// A NULLABLE starts null, whatever it wraps. This test once asserted the opposite for the
    /// reference, on the reasoning that an unassigned member already reads as null and tsc has
    /// nothing to ask: both were wrong. It reads as `undefined`, which `=== null` calls a value, and
    /// a strict tsc refuses the declaration (TS2564), which is how the code editor's controller
    /// found it. And `int?` and `bool?` began 0 and false, where C# begins them null.
    /// </summary>
    [Fact]
    public void ANullableStartsNull_WhateverItWraps()
    {
        var ts = Emit();

        ts.Should().MatchRegex(@"_name: [^;=]+ = null;");
        ts.Should().MatchRegex(@"_maybe: [^;=]+ = null;");
        ts.Should().MatchRegex(@"_flagged: [^;=]+ = null;");
    }

    /// <summary>A number, a boolean or a null is the field's own value, which leaves the constructor nothing to write for it:
    /// a field declared with none starts as undefined, and Chrome's engine then keeps every number it takes in an object made
    /// at each write (#3249). What the constructor computes stays there.</summary>
    [Fact]
    public void AConstantIsDeclaredOnTheField_AndWrittenNowhereElse()
    {
        var ts = Emit();

        ts.Should().NotContain("this._count =").And.NotContain("this._seeded =").And.NotContain("this._name =");
        ts.Should().MatchRegex(@"_ticks!: [^;=]+;").And.Contain("this._ticks = ");
    }

    [Fact]
    public void TheHelperItNamesIsImported()
    {
        var ts = Emit();

        // The long and decimal defaults are `$eq` calls, and a module that names `$eq` without
        // importing it throws at load.
        ts.Should().MatchRegex(@"import \{[^}]*\$eq[^}]*\} from");
    }
}
