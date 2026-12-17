using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>One Metal device + compiled pipeline shared across the parity cases (created lazily so unsupported hosts skip, not fail).</summary>
public sealed class MetalFixture : IDisposable
{
    private readonly Lazy<MetalBackend> _backend = new(() => new MetalBackend());

    public bool IsSupported => MetalBackend.IsSupported;
    public MetalBackend Backend => _backend.Value;

    public void Dispose()
    {
        if (_backend.IsValueCreated) _backend.Value.Dispose();
    }
}

/// <summary>
/// The M0 exit gate for the GPU track: every <see cref="GoldenScenes"/> scene rendered by the Metal
/// backend must match the Reference backend within a fuzzy tolerance. The comparison is Metal-vs-
/// Reference (not stored goldens): the Reference is the normative pixel source, and the tolerance
/// absorbs only GPU-vs-CPU representation noise — the 8-bit sRGB intermediate quantization on
/// blended overlaps, fast-math <c>pow</c> in the shader's sRGB decode, and the hardware's sRGB
/// encode-on-store — never geometry. A transliteration bug (wrong corner select, wrong stroke band,
/// wrong blend factors) moves whole edge runs by dozens of values and fails both gates immediately.
/// Skips (never fails) on hosts without a Metal device.
/// </summary>
public class MetalParityTests : IClassFixture<MetalFixture>
{
    private readonly MetalFixture _metal;

    public MetalParityTests(MetalFixture metal) => _metal = metal;

    [SkippableTheory]
    [MemberData(nameof(Scenes))]
    public void MatchesReference(string name)
    {
        Skip.IfNot(_metal.IsSupported, "No Metal device on this host — GPU parity runs on Apple hardware only.");

        var displayList = GoldenScenes.Build(name);
        using var referenceBackend = new ReferenceBackend();
        var referencePixels = Render(referenceBackend, displayList, GoldenScenes.Width, GoldenScenes.Height);
        var metalPixels = Render(_metal.Backend, displayList, GoldenScenes.Width, GoldenScenes.Height);

        GpuParity.AssertFuzzyEqual(
            "Metal", name, GoldenScenes.Width, GoldenScenes.Height, referencePixels, metalPixels);
    }

    /// <summary>
    /// A section that names a face the app ships, drawn by Photon end to end (#2300): <c>new Theme(brand, …)</c> over
    /// a line of text, laid out and painted by a host whose text service is CoreText, which registers the face from the
    /// file this assembly embeds (the tests' own face, which no machine installs), and the frame rendered by Metal
    /// within the Reference's tolerance. The face must be the section's: every glyph of the test face is a box nine
    /// tenths of an em wide, so its line carries ink across nearly ten ems, where the platform's face, the host
    /// theme's, sets "Handgloves" in about half of that.
    /// </summary>
    [SkippableFact]
    public void ASectionsShippedFace_IsPaintedByMetal_AsTheReferencePaintsIt()
    {
        Skip.IfNot(_metal.IsSupported, "No Metal device on this host — GPU parity runs on Apple hardware only.");
        const int width = 240;
        const int height = 48;
        var text = new CoreTextService();
        var section = SubtreeFacesTheme.ShippingSection(PhotonTheme.Instance);
        var host = new PhotonHost(new Theme(section, new Text("Handgloves", TypeRole.BodyM)), PhotonTheme.Instance,
            TestSettings.Light, width, height, text) { TextRasterizer = text };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var displayList = builder.Build();

        using var referenceBackend = new ReferenceBackend();
        var referencePixels = Render(referenceBackend, displayList, width, height);
        var metalPixels = Render(_metal.Backend, displayList, width, height);

        GpuParity.AssertFuzzyEqual("Metal", "section-shipped-face", width, height, referencePixels, metalPixels);
        var em = PhotonTheme.Instance.Type(TypeRole.BodyM).Size;
        InkColumns(metalPixels, width, height).Should().BeGreaterThan((int)(10 * em * 0.8f),
            "the line is set in the section's shipped face, ten glyphs nine tenths of an em wide each");
    }

    /// <summary>How many columns of a frame carry ink: a pixel far from the frame's corner, its background.</summary>
    private static int InkColumns(byte[] pixels, int width, int height)
    {
        var columns = 0;
        for (var x = 0; x < width; x++)
        {
            for (var y = 0; y < height; y++)
            {
                var at = (y * width + x) * 4;
                if (Math.Abs(pixels[at] - pixels[0]) + Math.Abs(pixels[at + 1] - pixels[1]) + Math.Abs(pixels[at + 2] - pixels[2]) <= 96)
                    continue;
                columns++;
                break;
            }
        }
        return columns;
    }

    [SkippableFact]
    public void Backend_ReportsMetalKind_AndSurfaceDimensions()
    {
        Skip.IfNot(_metal.IsSupported, "No Metal device on this host.");

        Assert.Equal(RenderBackendKind.Metal, _metal.Backend.Kind);
        using var surface = _metal.Backend.CreateSurface(64, 32);
        Assert.Equal(64, surface.Width);
        Assert.Equal(32, surface.Height);
    }

    public static TheoryData<string> Scenes => GoldenScenes.Names;

    private static byte[] Render(IRenderBackend backend, DisplayList displayList, int width, int height)
    {
        using var surface = backend.CreateSurface(width, height);
        backend.Render(displayList, surface);
        var pixels = new byte[width * height * 4];
        surface.ReadPixelsSrgb(pixels);
        return pixels;
    }

}
