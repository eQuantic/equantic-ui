using System.Runtime.CompilerServices;
using System.Text.Json;
using eQuantic.Console;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A <c>Flexible</c>'s share is a slot its child fills on both axes unless the child states a size (#2590), and the slot
/// is the same on the web and on Photon. The web gave the child the width alone: a pane in a column's share was as tall
/// as its content, with the rest of the share empty under it, where Photon stretched it.
/// <para>
/// The cases are the dashboard's own <see cref="SharesScreen"/>, compiled in, and what each measures is written ONCE, in
/// <c>tests/e2e/fixtures/flexible-shares.json</c>, which the browser is held to over the same page in
/// <c>tests/e2e/tests/flexible-shares.spec.ts</c>.
/// </para>
/// </summary>
public class AFlexiblesChildFillsItsShareTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static readonly JsonElement Table = Load();

    private static JsonElement Load([CallerFilePath] string sourcePath = "")
    {
        var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "e2e", "fixtures", "flexible-shares.json"));
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("cases").Clone();
    }

    public static TheoryData<string> Cases() => [.. SharesScreen.Cases];

    /// <summary>The painted boxes of a case, each as left, top, width and height from the frame's corner.</summary>
    private static string[] Painted(string name)
    {
        var host = new PhotonHost(new SharesScreen(), Theme, TestSettings.Light, 900, 4000);
        host.RenderFrame(new DisplayListBuilder());
        var root = host.RenderFrame(new DisplayListBuilder(), 16).Root;
        var frames = Descendants(root).Where(node => node.Source is Box box
            && box.Style.Width == (SizeValue)SharesScreen.FrameWidth && box.Style.Height == (SizeValue)SharesScreen.FrameHeight).ToList();
        frames.Should().HaveCount(SharesScreen.Cases.Length, "each case is one frame");

        var frame = frames[Array.IndexOf(SharesScreen.Cases, name)];
        return [.. Outermost(frame).Select(node => FormattableString.Invariant(
            $"{node.Bounds.X - frame.Bounds.X:0.#} {node.Bounds.Y - frame.Bounds.Y:0.#} {node.Bounds.Width:0.#} {node.Bounds.Height:0.#}"))];
    }

    private static bool IsPainted(LayoutNode node) => node.Source is Box box && box.Style.Background == Theme.TextPrimary;

    private static IEnumerable<LayoutNode> Outermost(LayoutNode node) =>
        node.Children.SelectMany(child => IsPainted(child) ? [child] : Outermost(child));

    private static IEnumerable<LayoutNode> Descendants(LayoutNode node) =>
        node.Children.SelectMany(child => Descendants(child).Prepend(child));

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheChild_IsWhereTheTableSaysItIs(string name)
    {
        var expected = Table.GetProperty(name).EnumerateArray().Select(box => box.GetString()!).ToArray();

        Painted(name).Should().Equal(expected, $"{name}: left, top, width and height in a frame of 240 by 160");
    }

    [Fact]
    public void TheTable_HoldsEachCaseOnce() =>
        Table.EnumerateObject().Select(entry => entry.Name).Should().Equal(SharesScreen.Cases);
}
