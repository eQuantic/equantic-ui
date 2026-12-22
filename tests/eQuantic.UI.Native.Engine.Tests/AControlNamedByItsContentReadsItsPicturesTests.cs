using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A control named by what it holds takes, from a part its author named, that name and nothing the part holds (#2096), as
/// the browser's accessible-name computation takes a child's <c>aria-label</c> or an image's <c>alt</c>: a labelled
/// <see cref="Icon"/>, <see cref="Image"/>, <see cref="Vector"/> or <see cref="Drawing"/> gives its label, and a
/// <see cref="Semantics"/> with a label gives that label and hides its text. What a reader passes over stays out. The same
/// reading names a dialog by the words of its <see cref="LabelPart"/> and describes it by its <see cref="DescriptionPart"/>.
/// Each case is asserted on each target on its own, the web as <see cref="ComponentTester"/> reads the markup the server
/// writes and Photon as <see cref="PhotonHost.Semantics"/> hands its bridges, so a name both read wrong fails here where a
/// parity case would pass.
/// </summary>
public class AControlNamedByItsContentReadsItsPicturesTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static IReadOnlyList<(string? Name, string? Description)> Web(VisualNode tree, SemanticRole role)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(tree);
        return [.. tester.Semantics.Where(stop => stop.Role == role)
            .Select(stop => (NullIfEmpty(stop.Name), NullIfEmpty(stop.Description)))];
    }

    private static IReadOnlyList<(string? Name, string? Description)> Photon(VisualNode tree, SemanticRole role)
    {
        var host = new PhotonHost(tree, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return [.. host.Semantics().Where(stop => stop.Role == role)
            .Select(stop => (NullIfEmpty(stop.Label), NullIfEmpty(stop.Description)))];
    }

    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    private static readonly VectorDrawing Art = new(0, 0, 24, 16, []);

    /// <summary>A button with no label of its own, holding <paramref name="content"/>.</summary>
    private static Pressable Button(VisualNode content) => new(content, () => { });

    private static Row Beside(params VisualNode[] children)
    {
        var row = new Row(gap: 4);
        foreach (var child in children) row.Add(child);
        return row;
    }

    public static TheoryData<string, string> Controls() => new()
    {
        { "a labelled icon", "Close" },
        { "a named part over its text", "Close" },
        { "a labelled icon beside words", "Mail Send" },
        { "a labelled image", "Avatar" },
        { "a labelled drawing", "Logo" },
        { "a labelled vector", "Star" },
        { "words beside a part a reader passes over", "Save" },
        { "a decorative icon beside words", "Save" },
        { "a labelled group beside words", "4 stars Rate" },
    };

    private static VisualNode Control(string holding) => holding switch
    {
        "a labelled icon" => Button(new Icon(Icons.Close, label: "Close")),
        "a named part over its text" => Button(new Semantics(new Text("x")) { Label = "Close" }),
        "a labelled icon beside words" => Button(Beside(new Icon(Icons.Mail, label: "Mail"), new Text("Send"))),
        "a labelled image" => Button(new Image("img/ana.png", 24, 24, label: "Avatar")),
        "a labelled drawing" => Button(new Drawing(Art, 24, label: "Logo")),
        "a labelled vector" => Button(new Vector(Icons.Heart, 24, label: "Star")),
        "words beside a part a reader passes over" => Button(Beside(new Text("Save"), new ExcludeSemantics(new Text("hidden")))),
        "a labelled group beside words" => Button(Beside(new Group(new Text("***")) { Label = "4 stars" }, new Text("Rate"))),
        _ => Button(Beside(new Icon(Icons.Mail), new Text("Save"))),
    };

    [Theory]
    [MemberData(nameof(Controls))]
    public void AControlNamedByItsContent_TakesTheNameItsAuthorGaveAPart(string holding, string name)
    {
        Web(Control(holding), SemanticRole.Button).Should().Equal([(name, null)], $"the web reads {holding}");
        Photon(Control(holding), SemanticRole.Button).Should().Equal([(name, null)], $"Photon reads {holding}");
    }

    public static TheoryData<string> Titles() => ["a labelled icon", "a named part over its text"];

    private static VisualNode Dialog(string title)
    {
        VisualNode words = title == "a labelled icon"
            ? new Icon(Icons.Search, label: "Rename")
            : new Semantics(new Text("x")) { Label = "Rename" };
        VisualNode description = title == "a labelled icon"
            ? new Icon(Icons.Info, label: "Letters only")
            : new Semantics(new Text("y")) { Label = "Letters only" };
        var column = new Column(gap: 8);
        column.Add(new LabelPart(words));
        column.Add(new DescriptionPart(description));
        column.Add(new Pressable(new Text("Done"), () => { }));
        return new Overlay(column, modal: true, open: true);
    }

    [Theory]
    [MemberData(nameof(Titles))]
    public void ADialog_IsNamedAndDescribedByTheNamesItsPartsHold(string title)
    {
        Web(Dialog(title), SemanticRole.Dialog).Should().Equal([("Rename", "Letters only")], $"the web reads {title}");
        Photon(Dialog(title), SemanticRole.Dialog).Should().Equal([("Rename", "Letters only")], $"Photon reads {title}");
    }
}
