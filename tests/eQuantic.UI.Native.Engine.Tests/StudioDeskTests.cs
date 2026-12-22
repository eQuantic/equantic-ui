using System.Runtime.CompilerServices;
using eQuantic.Studio;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The desktop sample's desk (#1937), drawn from the artwork under its <c>Assets</c> (#1946): the SDK writes
/// the two SVGs into the app's <c>Vectors</c> catalog, as it does for the web dashboard, and the screen names
/// <c>Vectors.DeskTile</c> where it parsed the SVG's text by hand.
/// </summary>
public class StudioDeskTests
{
    private static string Asset(string name, [CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..", "samples", "PhotonDesktop", "Assets", name));

    [Fact]
    public void TheCatalogsDrawings_AreTheSvgsUnderTheSamplesAssets()
    {
        PhotonDesktop.Vectors.DeskTile.Should().BeEquivalentTo(SvgDocument.Parse(File.ReadAllText(Asset("desk-tile.svg"))),
            "the catalog is the SVG read at build time, the same drawing a parse of the file gives");
        PhotonDesktop.Vectors.DeskInk.Should().BeEquivalentTo(SvgDocument.Parse(File.ReadAllText(Asset("desk-ink.svg"))));
    }

    /// <summary>
    /// The desk's first box repeats the tile 330 dp wide, as tall as the artwork's 240 × 160 viewBox makes it:
    /// 220 dp, which is the catalog's drawing reaching the frame Photon paints.
    /// </summary>
    [Fact]
    public void TheDesk_TilesTheCatalogsDrawing_AtTheArtworksAspect()
    {
        var host = new PhotonHost(new DeskScreen(), PhotonTheme.Instance, TestSettings.Light, 1180, 820)
        {
            IconRasterizer = new PortableIconRasterizer(),
            SmoothScroll = false,
        };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var tiles = builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.TiledTexture).ToArray();

        tiles.Should().Contain(command => command.Tiling.Period.Width == 330 && command.Tiling.Period.Height == 220,
            "the desk's vector tile is Vectors.DeskTile, 240 × 160, repeated 330 dp wide");
    }
}
