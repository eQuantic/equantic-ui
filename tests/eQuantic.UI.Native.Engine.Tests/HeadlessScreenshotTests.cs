using System.Globalization;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The picture <c>--Eq:Photon:ScreenshotPath</c> draws with no window shows the layout the window has (#2733). Both desktop
/// shells' own headless path runs here, with their own text service, and the PNG it wrote is what is read: the host the
/// runner builds is nobody else's to look at, and a test that built one of its own would pass while the runner said nothing.
/// </summary>
public class HeadlessScreenshotTests
{
    private const int Width = 600;
    private const int Height = 200;

    private static readonly ColorToken Toolbar = new(Color.FromRgb(200, 30, 60));

    /// <summary>Where the toolbar's pixels are in a picture: its first and last column, its first row, and how many
    /// rows it fills.</summary>
    private readonly record struct Reach(int Start, int End, int Top, int Rows);

    [MacTheory]
    [SupportedOSPlatform("macos")]
    [InlineData(WindowChrome.Unified, 74)]
    [InlineData(WindowChrome.Standard, 0)]
    public void OnAMac_ATitleBarToolbarStartsAfterTheTrafficLights(WindowChrome chrome, int start) =>
        Drawn(chrome, SafeEdges.WindowControls, MacOSPhotonRunner.RenderScreenshot)
            .Should().Be(new Reach(start, Width - 1, 0, 40), "the lights sit at the start, over a unified window alone");

    [WindowsTheory]
    [SupportedOSPlatform("windows")]
    [InlineData(WindowChrome.Unified, 138)]
    [InlineData(WindowChrome.Standard, 0)]
    public void OnWindows_ATitleBarToolbarEndsBeforeTheCaptionButtons(WindowChrome chrome, int buttons) =>
        Drawn(chrome, SafeEdges.WindowControls, WindowsPhotonRunner.RenderScreenshot)
            .Should().Be(new Reach(0, Width - 1 - buttons, 0, 40), "the three buttons sit at the end, over a unified window alone");

    [MacTheory]
    [SupportedOSPlatform("macos")]
    [InlineData(WindowChrome.Unified, 28)]
    [InlineData(WindowChrome.Standard, 0)]
    public void OnAMac_AScreenStartsBelowTheTitleBarsStrip(WindowChrome chrome, int top) =>
        Drawn(chrome, SafeEdges.All, MacOSPhotonRunner.RenderScreenshot).Should().Be(new Reach(0, Width - 1, top, 40));

    [WindowsTheory]
    [SupportedOSPlatform("windows")]
    [InlineData(WindowChrome.Unified, 32)]
    [InlineData(WindowChrome.Standard, 0)]
    public void OnWindows_AScreenStartsBelowTheTitleBarsStrip(WindowChrome chrome, int top) =>
        Drawn(chrome, SafeEdges.All, WindowsPhotonRunner.RenderScreenshot).Should().Be(new Reach(0, Width - 1, top, 40));

    /// <summary>A culture the app applies as it starts is in the picture, as it is in the window: the window hands the
    /// culture's controller the repaint, and the headless path handed it none.</summary>
    [MacFact]
    [SupportedOSPlatform("macos")]
    public void OnAMac_ACultureAppliedAsTheAppStartsIsDrawn() => DrawsTheCultureApplied(MacOSPhotonRunner.RenderScreenshot);

    /// <summary>The Windows shell's half of <see cref="OnAMac_ACultureAppliedAsTheAppStartsIsDrawn"/>.</summary>
    [WindowsFact]
    [SupportedOSPlatform("windows")]
    public void OnWindows_ACultureAppliedAsTheAppStartsIsDrawn() =>
        DrawsTheCultureApplied(WindowsPhotonRunner.RenderScreenshot);

    private static Reach Drawn(WindowChrome chrome, SafeEdges edges, Action<PhotonApplication, string> render) =>
        Render(chrome, _ => new SafeArea(Bar(SizeValue.Fill), edges), render);

    private static void DrawsTheCultureApplied(Action<PhotonApplication, string> render)
    {
        var (ui, format) = (CultureInfo.DefaultThreadCurrentUICulture, CultureInfo.DefaultThreadCurrentCulture);
        var (thisUi, thisFormat) = (CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture);
        try
        {
            PhotonCultureController.ApplyToProcess(CultureInfo.GetCultureInfo("en"), CultureInfo.GetCultureInfo("en"));

            Render(WindowChrome.Standard, app => new WideInPortuguese(
                    (PhotonCultureController)app.Services.GetService(typeof(PhotonCultureController))!), render)
                .Should().Be(new Reach(0, 299, 0, 40), "the later frames are built in the culture the app applied");
        }
        finally
        {
            (CultureInfo.DefaultThreadCurrentUICulture, CultureInfo.DefaultThreadCurrentCulture) = (ui, format);
            (CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture) = (thisUi, thisFormat);
        }
    }

    private static Box Bar(SizeValue width) => new(new BoxStyle { Width = width, Height = 40, Background = Toolbar });

    /// <summary>Runs a shell's headless path over <paramref name="root"/> and reads the toolbar out of the file it wrote.</summary>
    private static Reach Render(WindowChrome chrome, Func<PhotonApplication, VisualNode> root,
        Action<PhotonApplication, string> render)
    {
        var builder = PhotonApplication.CreateBuilder();
        builder.Configure(options =>
        {
            options.Width = Width;
            options.Height = Height;
            options.Chrome = chrome;
            options.Mode = ThemeMode.Light;
        });
        var app = builder.Build();
        app.UseRoot(() => root(app));

        var path = Path.Combine(Path.GetTempPath(), $"eq-headless-{Guid.NewGuid():N}.png");
        try
        {
            render(app, path);
            var (width, height, rgba) = PngCodec.Decode(File.ReadAllBytes(path));
            (width, height).Should().Be((Width, Height));

            var pixels = from y in Enumerable.Range(0, height)
                         from x in Enumerable.Range(0, width)
                         let at = (y * width + x) * 4
                         where rgba[at] == Toolbar.Light.R && rgba[at + 1] == Toolbar.Light.G && rgba[at + 2] == Toolbar.Light.B
                         select (X: x, Y: y);
            var found = pixels.ToList();
            found.Should().NotBeEmpty("the toolbar is in the picture");
            return new Reach(found.Min(at => at.X), found.Max(at => at.X), found.Min(at => at.Y),
                found.Select(at => at.Y).Distinct().Count());
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Asks for Portuguese as it enters the tree, and is 300 wide in Portuguese and 100 in anything else.</summary>
    private sealed class WideInPortuguese(PhotonCultureController culture) : StatefulComponent
    {
        protected override void OnMount() => culture.Apply(CultureInfo.GetCultureInfo("pt-BR"));

        public override VisualNode Build(ComponentContext context)
        {
            var screen = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
            screen.Add(Bar(CultureInfo.CurrentUICulture.Name == "pt-BR" ? 300 : 100));
            return screen;
        }
    }
}
