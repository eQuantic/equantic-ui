using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A tuple or a pair that goes into an <c>object</c> with a member, a float or a char in it is an array of its own there, whose items
/// are in their boxes (#3169), and it writes the text its type says all the same (#2883): the text is told of that array, and an
/// item its type writes is taken out of its box to be written.
/// </summary>
public class ABoxedTupleIsItsTextConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Text;
        public enum Tone { Warm, Cool }
        public record Holds(object What);
        public static class Shows
        {
            public static T Get<T>(object held) => (T)held;
            public static string Read<T>(object held) => "" + Get<T>(held) + $"{Get<T>(held)}";
            public static string Boxed<T>(T value) { object? held = value; return "" + held; }
            public static string All(IEnumerable values) { var text = ""; foreach (object? value in values) text += value + ";"; return text; }
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatIsInABoxIsWrittenByItsType(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a char, a member and a list", "object o = ('a', Tone.Cool, new List<int> { 1 }); return o + \"\";"),
            ("a pair", "object o = new KeyValuePair<Tone, char>(Tone.Cool, 'a'); return \"\" + o + o.ToString();"),
            ("a tuple in a tuple", "object o = ((Tone.Cool, 0.1f), 'c'); return \"\" + o;"),
            ("a pair in a tuple", "object o = (new KeyValuePair<Tone, float>(Tone.Cool, 0.1f), 1); return \"\" + o;"),
            ("one that may be none", "(Tone, int)? some = (Tone.Cool, 1); (Tone, int)? none = null; object? a = some; object? b = none; return a + \"|\" + b;"),
            ("a dynamic", "dynamic d = ('a', Tone.Cool, new List<int> { 1 }); return $\"{d}\";"),
            ("an interface", "IComparable c = (Tone.Cool, 'a'); return \"\" + c;"),
            ("a member of a record", "return new Holds((Tone.Cool, 0.1f)).ToString();"),
            ("a cast", "var t = (Tone.Cool, 'a'); return (object)t + \"\" + ((object)t).ToString();"),
            ("formatted, joined and appended", "var t = (Tone.Cool, 'a'); object o = t; return string.Format(\"{0}{1}\", t, o) + string.Join(\"|\", new object[] { t, o }) + new StringBuilder().Append(o);"),
            ("matched as an object", "var t = (Tone.Cool, 1); return t is object o ? \"\" + o : \"\";"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnItemHeldAsAnObjectWritesItself(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a member", "(object, int) t = (Tone.Cool, 1); object o = t; return o + \"\" + t;"),
            ("a float, beside a member of its own", "(object, Tone) t = (0.1f, Tone.Cool); object o = t; return o + \"\" + t;"),
            ("a tuple", "(object, Tone) t = ((Tone.Warm, 'b'), Tone.Cool); object o = t; return o + \"\" + t;"),
            ("a member held as an Enum", "(Enum, char) t = (Tone.Cool, 'a'); object o = t; return o + \"\" + t;"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatComesOutOfItsBoxKeepsItsText(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a float", "return Shows.Read<(int, float)>((1, 0.1f));"),
            ("a member and a char", "return Shows.Read<(Tone, char)>((Tone.Cool, 'a'));"),
            ("a pair", "return Shows.Read<KeyValuePair<Tone, float>>(new KeyValuePair<Tone, float>(Tone.Cool, 0.1f));"),
            ("a list beside a member", "return Shows.Read<(Tone, List<int>)>((Tone.Cool, new List<int> { 1 }));"),
            ("one a T boxes again", "object o = (Tone.Cool, 0.1f); return Shows.Boxed(((Tone, float))o) + Shows.Boxed(Shows.Get<(Tone, float)>(o));"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnElementHandedOverAsAnObjectHasItsText(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("of an array", "return Shows.All(new (int, Tone)[] { (1, Tone.Cool), (2, Tone.Warm) });"),
            ("of a list", "return Shows.All(new List<(char, float)> { ('a', 0.1f) });"),
            ("of a dictionary", "return Shows.All(new Dictionary<Tone, char> { [Tone.Cool] = 'a' });"),
            ("of a list of members", "return Shows.All(new List<Tone> { Tone.Cool });"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ItIsStillABoxOfItsOwn(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("written to after it", "var t = (Tone.Cool, 1); object o = t; t.Item1 = Tone.Warm; return \"\" + o + t;"),
            ("two of them", "var t = (Tone.Cool, 1); object a = t, b = t; return \"\" + ReferenceEquals(a, b) + a.Equals(b) + a + b;"),
            ("two of one with nothing in a box", "var t = (1, \"b\"); object a = t, b = t; t.Item1 = 2; return \"\" + ReferenceEquals(a, b) + a.Equals(b) + a + b + t;"));
}
