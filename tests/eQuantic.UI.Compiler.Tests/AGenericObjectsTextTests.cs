using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// The name of a generic type's object (#3313) is written where the arguments are known, and a text asked where they are not is
/// refused with what to write: the browser answered <c>[object Object]</c>.
/// </summary>
public class AGenericObjectsTextTests
{
    private const string Box = "public class Box<T> { public T? Value; } ";

    [Theory]
    [InlineData("public class Held<T> { private readonly Box<T> _box = new(); public string Text() => $\"{_box}\"; }", "Box<T>")]
    [InlineData("public class Held<T> { public string Text() => $\"{this}\" + this; }", "Held<T>")]
    [InlineData("public static class Held { public static string Text<T>(Box<T> box) => box.ToString() ?? \"\"; }", "Box<T>")]
    [InlineData("public static class Held { public static string Text<T>(System.Collections.Generic.List<Box<T>> all) => string.Join(\",\", all); }", "Box<T>")]
    [InlineData("public static class Held { public static string Text<T>(Box<T> box) => string.Format(\"{0}\", box); }", "Box<T>")]
    [InlineData("public static class Held { public static string Text<T>(Box<T> box) => (box, 1).ToString(); }", "Box<T>")]
    public void AskedWhereTheArgumentsAreNotKnown_IsRefusedWithWhatToWrite(string declared, string named) =>
        ProjectProbe.Compile(Box + declared).SelectMany(module => module.Errors)
            .Should().NotBeEmpty().And.OnlyContain(error => error.Code == "EQ1004" && error.Message.Contains($"'{named}'") && error.Message.Contains("Write a ToString in"));

    /// <summary>The text C# writes for a record is there whether anything asks it, and an abstract type is never what an object is.</summary>
    [Theory]
    [InlineData("public record Row<T>(Box<T> Held, int At);")]
    [InlineData("public abstract class Shape<T> { public string Text() => $\"{this}\"; } public class Round : Shape<int> { public override string ToString() => \"round\"; }")]
    [InlineData("public class Said<T> { public override string ToString() => \"said\"; } public class Over<T> : Said<T> { public string Text() => $\"{this}\"; }")]
    [InlineData("public class Kept<T> { private readonly Box<T> _box = new(); public object Held() => _box; }")]
    public void WhatAsksNoSuchText_IsWritten(string declared) =>
        ProjectProbe.Compile(Box + declared).SelectMany(module => module.Errors).Should().BeEmpty();

    /// <summary>What only walks a sequence of the app's own, compares an object or tests it for null prints nothing, so it gives no name.</summary>
    [Fact]
    public void WhatPrintsNothing_GivesNoName()
    {
        const string Asked = """
            using System.Collections.Generic;
            using System.Linq;
            public class Page<T> : IEnumerable<T>
            {
                public IEnumerator<T> GetEnumerator() { yield break; }
                System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
            }
            public static class Probe
            {
                public static bool Run(Page<int>? page, Page<int> other) =>
                    page != null && page == other && new List<int>(page).Count == page.Count(i => i > 1) && page.Any();
            }
            """;
        var probe = ProjectProbe.Compile(Asked).Single(module => module.ComponentName == "Probe$run");

        probe.Errors.Should().BeEmpty();
        probe.TypeScript.Should().NotContain("$eq.named").And.NotContain("Page`1");
    }
}
