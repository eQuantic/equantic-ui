using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// A project of one page on disk, with the reference list a build would have written, for the tests that drive the
/// engine through its door rather than through a session: the request that initializes it, and the origin of a
/// fragment of its page.
/// </summary>
internal sealed class ProbeProject : IDisposable
{
    public const string Source = """
        using eQuantic.UI.Primitives;
        using StatefulComponent = eQuantic.UI.Primitives.StatefulComponent;

        [Page("/probe")]
        public sealed class Probe : StatefulComponent
        {
            public override VisualNode Build(ComponentContext context)
            {
                var title = "Photon";
                var page = new Column(gap: Space.S3) { Width = SizeValue.Fill };
                page.Add(new Text("Photon", TypeRole.Heading, context.Theme.TextPrimary));
                return new Box(new BoxStyle
                {
                    Padding = EdgeInsets.All(Space.S4),
                    Background = context.Theme.Background,
                }, page);
            }
        }
        """;

    public ProbeProject()
    {
        Directory = Path.Combine(Path.GetTempPath(), "eq-engine-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(Path.Combine(Directory, "Screens"));
        Page = Path.Combine(Directory, "Screens", "Probe.cs");
        File.WriteAllText(Page, Source);
        File.WriteAllText(Path.Combine(Directory, "Probe.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");

        var references = new[]
            {
                typeof(eQuantic.UI.Primitives.VisualNode).Assembly,
                typeof(eQuantic.UI.Primitives.PageAttribute).Assembly,
                typeof(object).Assembly,
            }
            .Concat(AppDomain.CurrentDomain.GetAssemblies())
            .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
            .Select(assembly => assembly.Location)
            .Distinct(StringComparer.OrdinalIgnoreCase);
        RefsFile = Path.Combine(Directory, "equantic.refs.txt");
        File.WriteAllLines(RefsFile, references);
    }

    public string Directory { get; }

    public string Page { get; }

    public string RefsFile { get; }

    public DesignRequest Initialize(int id) =>
        new(id, "initialize", new DesignParams { ProjectDir = Directory, RefsFile = RefsFile });

    public DesignRequest About(int id, string method, string? origin = null) =>
        new(id, method, new DesignParams { Path = Page, Text = Source, Origin = origin });

    /// <summary>The origin of <paramref name="fragment"/> in the page: zero-based, like the stamp and the editor.</summary>
    public string OriginOf(string fragment)
    {
        var lines = Source.Replace("\r\n", "\n").Split('\n');
        var line = Array.FindIndex(lines, l => l.Contains(fragment, StringComparison.Ordinal));
        line.Should().BeGreaterThanOrEqualTo(0, $"the probe should contain '{fragment}'");
        var column = lines[line].IndexOf(fragment, StringComparison.Ordinal);
        return $"{Page}|{line}:{column}|{line}:{column + fragment.Length}";
    }

    public void Dispose()
    {
        if (System.IO.Directory.Exists(Directory)) System.IO.Directory.Delete(Directory, recursive: true);
    }
}
