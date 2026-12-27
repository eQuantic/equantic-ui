using System.Runtime.CompilerServices;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;

namespace eQuantic.UI.Web.Tests.Coverage;

/// <summary>
/// Every style member reaches the web (#2527): the lowering the pages use, compared whole, the lowered tree together
/// with the rules its classes name. A class name alone can change with a hash while the rule stays the same, and a
/// rule can be written that no element names, so both are read. The twin is held to this lowering, probe by probe,
/// by the style coverage fixture, and the two share this baseline: a member only one side of the web
/// draws is a defect of the web, listed with its issue.
/// </summary>
public class StyleCoverageTests : StyleCoverageSuite
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    protected override string Realizer => "the web";

    internal override StageMedium Medium => StageMedium.Screen;

    protected override string BaselinePath => PathOf("style-coverage.web.baseline.txt");

    protected override string? Draw(VisualNode part) => Lowered(part);

    /// <summary>The twin draws nothing of a probe whose value does not reach the browser whole.</summary>
    internal override bool UndrawnElsewhere(StylePath path) => TwinLosses(path).Count > 0;

    /// <summary>What the value a probe of <paramref name="path"/> gives its member loses on the way to the browser.</summary>
    internal static IReadOnlyList<string> TwinLosses(StylePath path)
    {
        var (reference, sample) = FirstProbe(path);
        var probe = reference.With(path, sample);
        var first = path.Steps[0] with { Each = false, Kind = null };
        return TwinForm.Losses(probe.Get(path with { Steps = [first], Value = null }), Declared(path));
    }

    /// <summary>The type the first step of <paramref name="path"/> declares: the box style's member, or the node's
    /// parameter.</summary>
    internal static Type Declared(StylePath path) => path.Root == typeof(BoxStyle)
        ? typeof(BoxStyle).GetProperty(path.Steps[0].Member)!.PropertyType
        : StyleStage.Default.Recipe(path.Root).Parameters.Single(parameter => parameter.Name == path.Steps[0].Member).ParameterType;

    /// <summary>The markup and the rules the server writes for <paramref name="part"/>: what a page receives.</summary>
    internal static string Lowered(VisualNode part)
    {
        var sink = new StyleSink();
        var html = HtmlRenderer.RenderNode(WebRealizer.Lower(part, Theme, TypeScale.None, sink).Render());
        return html + "\n" + sink.Css;
    }

    private static string PathOf(string name, [CallerFilePath] string source = "") =>
        Path.Combine(Path.GetDirectoryName(source)!, name);
}
