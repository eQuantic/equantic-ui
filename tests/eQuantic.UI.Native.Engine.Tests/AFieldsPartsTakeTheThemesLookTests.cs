using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;
using FieldComponent = eQuantic.UI.Components.Field;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// EVERY PART OF A FIELD TAKES ITS LOOK FROM THE THEME (#815), a set of parts laid over the rest set for an error and for a
/// read-only field, and a search field and a picker's closed field from the records laid over the theme's for them. Read
/// from a Photon frame, by an ink no theme of the SDK draws.
/// </summary>
public class AFieldsPartsTakeTheThemesLookTests
{
    private static readonly ColorToken Ink = new(Color.FromRgb(0x0A, 0xB0, 0x77));

    private static PartStyle Painted() => new() { Foreground = Ink };

    private static readonly Dictionary<string, FieldParts> Parts = new()
    {
        ["container"] = new() { Container = new PartStyle { Background = Ink } },
        ["indicator"] = new() { Indicator = new PartStyle { Background = Ink, Height = 2 } },
        ["label"] = new() { Label = Painted() },
        ["input"] = new() { Input = Painted() },
        ["placeholder"] = new() { Placeholder = Painted() },
        ["prefix"] = new() { Prefix = Painted() },
        ["suffix"] = new() { Suffix = Painted() },
        ["leading"] = new() { Leading = Painted() },
        ["trailing"] = new() { Trailing = Painted() },
        ["supporting"] = new() { Supporting = Painted() },
        ["counter"] = new() { Counter = Painted() },
    };

    private static FieldComponent Full(string part, InputTheme style, bool readOnly = false, bool error = false) => new(
        new TextEntry(part == "placeholder" ? "" : "Ada", _ => { }, drawsPlaceholder: false), title: "Name",
        helper: "Help", error: error ? new Text("Wrong") : null, leading: new Icon(Icons.Search),
        trailing: new Icon(Icons.Close), prefix: new Text("@"), suffix: new Text("kg"),
        placeholder: new Text("Ada Lovelace"), counter: new Text("3/10"), readOnly: readOnly, style: style);

    private static bool Draws(VisualNode tree)
    {
        var builder = new DisplayListBuilder();
        new PhotonHost(tree, PhotonTheme.Instance, TestSettings.Light, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        }.RenderFrame(builder);
        var ink = Ink.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        // Headless, an icon is its placeholder disc: its ink at 0.3.
        return builder.Build().Commands.ToArray()
            .Any(command => command.Paint.Color == ink || command.Paint.Color == ink.WithOpacity(0.30f));
    }

    public static TheoryData<string> EveryPart => [.. Parts.Keys];

    [Theory]
    [MemberData(nameof(EveryPart))]
    public void APartTakesTheRestSetsLook(string part)
    {
        Draws(Full(part, new InputTheme())).Should().BeFalse("no theme of the SDK draws this ink");

        Draws(Full(part, new InputTheme { Rest = Parts[part] })).Should().BeTrue();
    }

    [Fact]
    public void TheErrorAndReadOnlySetsAreLaidOverTheRest_WhileTheyApply()
    {
        var style = new InputTheme { Error = Parts["label"], ReadOnly = Parts["container"] };

        Draws(Full("label", style)).Should().BeFalse();
        Draws(Full("label", style, error: true)).Should().BeTrue();
        Draws(Full("label", style, readOnly: true)).Should().BeTrue();
    }

    [Fact]
    public void ASearchFieldAndAPickerTakeTheRecordsLaidOverTheThemes()
    {
        var search = new InputTheme { Search = new InputTheme { Rest = Parts["container"] } };
        var picker = new InputTheme { Picker = new InputTheme { Rest = Parts["container"] } };

        Draws(new SearchField("", style: search)).Should().BeTrue();
        Draws(new TextInput("", style: search)).Should().BeFalse("a text field takes no search look");
        Draws(new Select(["A"], style: picker)).Should().BeTrue();
        Draws(new TimePicker(style: picker)).Should().BeTrue();
        Draws(new SearchField("", style: picker)).Should().BeFalse("a search field takes no picker look");

        var themed = PhotonTheme.Instance.With(input: search);
        var builder = new DisplayListBuilder();
        new PhotonHost(new SearchField(""), themed, TestSettings.Light, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        }.RenderFrame(builder);
        builder.Build().Commands.ToArray()
            .Any(command => command.Paint.Color == Ink.Resolve(ThemeMode.Light, ContrastLevel.Standard))
            .Should().BeTrue("the theme's search record reaches it");
    }
}
