using eQuantic.UI.Design;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The preview is one script, so a class in it has to stand after the one it extends (#2915). The page's neighbours were put in
/// the order they were reached, each after what it imports, and a base whose own code makes a class derived from it was reached
/// first and stood after that class: the preview mounted nothing.
/// </summary>
public sealed class ThePreviewDefinesABaseFirstTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eq-order-" + Guid.NewGuid().ToString("N"));
    private readonly DesignSession _session = Sessions.AnyPath();

    private const string Page = """
        using eQuantic.UI.Primitives;

        [Page("/probe")]
        public sealed class Probe : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(Shape.Default().Name(), TypeRole.BodyM);
        }
        """;

    public ThePreviewDefinesABaseFirstTests()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "Probe.cs"), Page);
        File.WriteAllText(Path.Combine(_directory, "Shape.cs"),
            "public abstract class Shape { public abstract string Name(); public static Shape Default() => new Circle(); }\n");
        File.WriteAllText(Path.Combine(_directory, "Circle.cs"),
            "public class Circle : Shape { public override string Name() => \"circle\"; }\n");
        File.WriteAllText(Path.Combine(_directory, "Probe.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        _session.Initialize(_directory, AppReferences.WriteTo(_directory), generatedDir: null);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void ABaseThatMakesAClassDerivedFromIt_StandsBeforeIt()
    {
        var compiled = _session.Compile(Path.Combine(_directory, "Probe.cs"), Page);

        compiled.Success.Should().BeTrue();
        var at = new[] { "class Shape", "class Circle extends Shape", "class Probe" }
            .Select(declared => compiled.Js.IndexOf(declared, StringComparison.Ordinal)).ToList();
        at.Should().NotContain(-1, $"the preview holds the page and both classes:\n{compiled.Js}");
        at.Should().BeInAscendingOrder("a class is defined after the one it extends, and the page is mounted last");
    }
}
