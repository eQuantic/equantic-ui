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

    private static string Head(string page) => page[..page.IndexOf("</head>", StringComparison.Ordinal)];

    /// <summary>The style element of <paramref name="head"/> whose id is <paramref name="id"/>, or the empty string.</summary>
    private static string Element(string head, string id)
    {
        var start = head.IndexOf($"id=\"{id}\"", StringComparison.Ordinal);
        return start < 0 ? "" : head[start..head.IndexOf("</style>", start, StringComparison.Ordinal)];
    }

    private static async Task<WebApplication> Serve()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(System.Reflection.Assembly.GetExecutingAssembly()).UseTheme(PhotonTheme.Instance));
        var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        return app;
    }
}
