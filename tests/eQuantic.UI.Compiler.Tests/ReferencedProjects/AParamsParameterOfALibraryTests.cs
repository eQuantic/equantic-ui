using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A library's <c>params</c> parameter is the array it is on both sides of a reference: its twin is written from its
/// own source, where the symbol is in source, and the page calls it through metadata, where it is not. The two
/// disagreed on the convention had either side been decided by where the symbol's source is (#1159).
/// </summary>
public sealed class AParamsParameterOfALibraryTests
{
    private const string Page = """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text(Common.Counter.Count("a", "b").ToString(), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }
        """;

    private const string Library = """
        namespace Common;

        public static class Counter
        {
            public static int Count(params string[] names) => names.Length;
        }
        """;

    [Fact]
    public void BothSides_TakeTheArray()
    {
        using var solution = new Solution()
            .Library("Common", files: [("Counter.cs", Library)])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", Page)]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Counter$count").Should().Contain("Counter$count(names").And.NotContain("...names");
        built.Module("Home").Should().Contain("Counter$count(['a', 'b'])");
    }

    private const string Under = """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        public sealed class Under : Common.Tagged { }

        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text(new Under().N.ToString(), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }
        """;

    private const string Tagged = """
        namespace Common;

        public class Tagged
        {
            private readonly string[] _tags;
            internal Tagged() { _tags = ["the library's own"]; }
            public Tagged(params string[] tags) { _tags = tags; }
            public int N => _tags.Length;
        }
        """;

    /// <summary>The base's constructor C# calls for a type that says nothing is one that type may call: the library's
    /// internal one is not, and the one that takes the tags gets the empty array (#2852).</summary>
    [Fact]
    public void ATypeOverTheLibrarys_CallsTheConstructorItSees()
    {
        using var solution = new Solution()
            .Library("Common", files: [("Tagged.cs", Tagged)])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", Under)]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Under").Should().Contain("super([])");
    }
}
