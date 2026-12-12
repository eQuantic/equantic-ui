using eQuantic.UI.Primitives;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A family only a section of the page names, through the theme the section wraps itself in (#2300), is
/// declared in the head of the page the server renders, as a family a text names is (#1056): the
/// section's text is set in it from the first paint, before the runtime is there to declare it.
/// </summary>
public class SubtreeThemeFacesTests
{
    /// <summary>A page whose only use of the shipped family is the section's theme.</summary>
    [Page("/subtree-faces-page")]
    public sealed class SectionPage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Theme(SubtreeFacesTheme.ShippingSection(context.Theme), new Text("Pricing", TypeRole.BodyM));
    }

    /// <summary>The same page with the section's theme taken away.</summary>
    [Page("/subtree-faces-bare-page")]
    public sealed class BarePage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("Pricing", TypeRole.BodyM);
    }

    [Fact]
    public async Task AFamilyOnlyASectionNames_IsDeclaredInThePagesHead_AndNotWithoutTheSection()
    {
        await using var app = await Serve();
        var client = app.GetTestClient();

        var section = Head(await client.GetStringAsync("/subtree-faces-page"));
        var bare = Head(await client.GetStringAsync("/subtree-faces-bare-page"));

        var faces = Element(section, "eq-faces");
        faces.Should().Contain("font-family: \"Fraunces\"", "the section's text face ships a file, and nothing else on the page names it");
        System.Text.RegularExpressions.Regex.Matches(faces, "@font-face").Should().HaveCount(1, "one file");
        Element(bare, "eq-faces").Should().NotContain("Fraunces");
        bare.Should().NotContain("\"Fraunces\"", "the same page without the section declares nothing extra");
    }

    /// <summary>An app whose theme names faces of its own: Atkinson for text and JetBrains Mono for code.</summary>
    private static readonly IAppTheme FacedApp = new SubtreeFacesTheme(PhotonTheme.Instance,
        new FontFamily("Atkinson Hyperlegible Next"), new FontFamily("JetBrains Mono"));

    /// <summary>An escape-hatch page holding a bridge drawn in a theme of its own, whose code face is "Victor Mono".</summary>
    public sealed class BrandedBridgePage : eQuantic.UI.Web.HtmlElement
    {
        public BrandedBridgePage() => AddChild(new eQuantic.UI.Web.VisualNodeComponent(new Text("let x = 1;", TypeRole.BodyM, mono: true),
            new SubtreeFacesTheme(PhotonTheme.Instance, new FontFamily("Atkinson Hyperlegible Next"), SubtreeFacesTheme.VictorMono)));

        public override eQuantic.UI.Web.HtmlNode Render() => new() { Tag = "div", Children = Children.Select(child => child.Render()).ToList() };
    }

    /// <summary>An escape-hatch page holding a bridge with no theme of its own.</summary>
    public sealed class PlainBridgePage : eQuantic.UI.Web.HtmlElement
    {
        public PlainBridgePage() => AddChild(new eQuantic.UI.Web.VisualNodeComponent(new Text("let x = 1;", TypeRole.BodyM, mono: true)));

        public override eQuantic.UI.Web.HtmlNode Render() => new() { Tag = "div", Children = Children.Select(child => child.Render()).ToList() };
    }

    /// <summary>
    /// A bridge drawn in a theme of its own is a themed subtree, through the path the server draws an escape-hatch page
    /// with (review of #2315): in an app whose theme names other faces, its root carries the scope of the bridge's
    /// faces, whose rule is in the page's atomic sheet. A bridge with no theme of its own is drawn in the app's and
    /// writes nothing.
    /// </summary>
    [Fact]
    public async Task ABridgeDrawnInAThemeOfItsOwn_IsScopedOnAnEscapeHatchPage_AndOneWithoutIsNot()
    {
        await using var app = await Serve(FacedApp, served => served
            .MapPage<BrandedBridgePage>("/subtree-faces-branded-bridge")
            .MapPage<PlainBridgePage>("/subtree-faces-plain-bridge"));
        var client = app.GetTestClient();

        var branded = await client.GetStringAsync("/subtree-faces-branded-bridge");
        var plain = await client.GetStringAsync("/subtree-faces-plain-bridge");

        const string victorMono = "--eq-font-mono:\"Victor Mono\", ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace";
        branded.Should().Contain("class=\"eq-face-scope ", "the bridge's root carries the scope of its theme's faces");
        Element(Head(branded), "eq-atomic").Should().Contain(victorMono, "the scope's code face is a rule of the page's atomic sheet");
        // Read in the markup: the theme's stylesheet, written in the document, names the class in its own rule.
        plain.Should().NotContain("class=\"eq-face-scope", "a bridge with no theme of its own is drawn in the app's faces");
    }

    private static string Head(string page) => page[..page.IndexOf("</head>", StringComparison.Ordinal)];

    /// <summary>The style element of <paramref name="head"/> whose id is <paramref name="id"/>, or the empty string.</summary>
    private static string Element(string head, string id)
    {
        var start = head.IndexOf($"id=\"{id}\"", StringComparison.Ordinal);
        return start < 0 ? "" : head[start..head.IndexOf("</style>", start, StringComparison.Ordinal)];
    }

    private static async Task<WebApplication> Serve(IAppTheme? theme = null, Action<WebApplication>? map = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(System.Reflection.Assembly.GetExecutingAssembly()).UseTheme(theme ?? PhotonTheme.Instance));
        var app = builder.Build();
        map?.Invoke(app);
        app.MapUI();
        await app.StartAsync();
        return app;
    }
}
